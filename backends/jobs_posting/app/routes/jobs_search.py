import os
from typing import Optional
import uuid
from fastapi import APIRouter, Depends, HTTPException, Query
from pydantic import BaseModel
from sqlalchemy.orm import Session

from ..database.db import (
    ApplyOptionModel,
    EnglishApplyOptionModel,
    EnglishJobModel,
    JobModel,
    get_db,
)
from ..services.jobs import Jobs
from ..schemas.models import JobSearchRequest


router = APIRouter(prefix="/jobs", tags=["Jobs"])

from enum import Enum

@router.get("/all")
def get_all_jobs(db: Session = Depends(get_db)):
    """
    Get all records from `jobs` table.    
    - Requires no argument(s).
    """
    try:
        query = db.query(JobModel)
        jobs = query.all()
        return jobs
    except Exception as e:
            raise HTTPException(status_code=500, detail=str(e))

@router.get("/search-jobs")
def search_jobs(
    title: Optional[str] = Query(None, description="Filter by job title (partial match)"),
    company_name: Optional[str] = Query(None, description="Filter by company name (partial match)"),
    location: Optional[str] = Query(None, description="Filter by location (partial match)"),
    db: Session = Depends(get_db)
):
    """
    Search saved jobs dynamically by title, company_name, and/or location.
    All parameters are optional and can be combined.
    """
    try:
        query = db.query(JobModel)

        # Apply filters dynamically if parameters are provided
        if title:
            query = query.filter(JobModel.title.ilike(f"%{title}%"))
        
        if company_name:
            query = query.filter(JobModel.company_name.ilike(f"%{company_name}%"))
        
        if location:
            query = query.filter(JobModel.location.ilike(f"%{location}%"))

        jobs = query.all()

        # Serialize results including related apply options
        results = []
        for job in jobs:
            job_dict = {
                "id": job.id,
                "job_id": job.job_id,
                "title": job.title,
                "company_name": job.company_name,
                "location": job.location,
                "via": job.via,
                "share_link": job.share_link,
                "thumbnail": job.thumbnail,
                "schedule_type": job.schedule_type,
                "source_link": job.source_link,
                "description": job.description,
                "apply_options": [
                    {"title": opt.title, "link": opt.link} 
                    for opt in job.apply_options
                ]
            }
            results.append(job_dict)

        return {
            "status": "success",
            "total_results": len(results),
            "jobs": results
        }

    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get("/search-english-jobs")
def search_english_jobs(
    title: Optional[str] = Query(None, description="Filter by job title (partial match)"),
    company_name: Optional[str] = Query(None, description="Filter by company name (partial match)"),
    location: Optional[str] = Query(None, description="Filter by location (partial match)"),
    description: Optional[str] = Query(None, description="Filter by job description (partial match)"),
    db: Session = Depends(get_db),
):
    """
    Search saved English jobs dynamically by title, company_name, location,
    and/or description.
    """
    try:
        query = db.query(EnglishJobModel)

        if title:
            query = query.filter(EnglishJobModel.title.ilike(f"%{title}%"))

        if company_name:
            query = query.filter(
                EnglishJobModel.company_name.ilike(f"%{company_name}%")
            )

        if location:
            query = query.filter(EnglishJobModel.location.ilike(f"%{location}%"))

        if description:
            query = query.filter(
                EnglishJobModel.description.ilike(f"%{description}%")
            )

        jobs = query.all()
        results = []
        for job in jobs:
            results.append(
                {
                    "id": job.id,
                    "job_id": job.job_id,
                    "title": job.title,
                    "company_name": job.company_name,
                    "location": job.location,
                    "via": job.via,
                    "share_link": job.share_link,
                    "thumbnail": job.thumbnail,
                    "schedule_type": job.schedule_type,
                    "source_link": job.source_link,
                    "description": job.description,
                    "apply_options": [
                        {"title": opt.title, "link": opt.link}
                        for opt in job.apply_options
                    ],
                }
            )

        return {
            "status": "success",
            "total_results": len(results),
            "jobs": results,
        }

    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


class JobColumnEnum(str, Enum):
    title = "title"
    company_name = "company_name"
    location = "location"

@router.get("/filters/distinct-by-column")
def get_distinct_by_column(column_name: JobColumnEnum, db: Session = Depends(get_db)):
    """
    Fetches distinct values for a specific column (title, company_name, or location).
    """
    try:
        column_attr = getattr(JobModel, column_name)
        results = [row[0] for row in db.query(column_attr).distinct().all() if row[0]]
        
        return {
            "column": column_name,
            "values": results
        }
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))

@router.get("/filters/distinct")
def get_distinct_job_filters(db: Session = Depends(get_db)):
    """
    Retrieves distinct lists of titles, company names, and locations 
    from the jobs table.
    """
    try:
        # Query distinct values and clean out any None/empty values
        titles = [row[0] for row in db.query(JobModel.title).distinct().all() if row[0]]
        companies = [row[0] for row in db.query(JobModel.company_name).distinct().all() if row[0]]
        locations = [row[0] for row in db.query(JobModel.location).distinct().all() if row[0]]

        return {
            "titles": titles,
            "companies": companies,
            "locations": locations
        }

    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))

@router.post("/search-and-save")
def search_and_save_jobs(payload: JobSearchRequest, db: Session = Depends(get_db)):
    try:
        # Initialize your Jobs class
        job_fetcher = Jobs(
            engine=payload.engine_name,
            q=payload.q,
            location=payload.location,
            language=payload.language,
            country=payload.country
        )
        
        jobs_results = job_fetcher.search()
        saved_count = 0

        for item in jobs_results:
            job_id = item.get("job_id")
            
            # Check if job already exists using the unique job_id text
            existing_job = db.query(JobModel).filter(JobModel.job_id == job_id).first()
            if existing_job:
                continue

            # Extract safe fields
            detected_ext = item.get("detected_extensions", {})
            
            new_job = JobModel(
                job_id=job_id,
                title=item.get("title"),
                company_name=item.get("company_name"),
                location=item.get("location"),
                via=item.get("via"),
                share_link=item.get("share_link"),
                thumbnail=item.get("thumbnail"),
                schedule_type=detected_ext.get("schedule_type"),
                source_link=item.get("source_link"),
                description=item.get("description")
            )

            # Handle relational apply options
            apply_options = item.get("apply_options", [])
            for opt in apply_options:
                new_option = ApplyOptionModel(
                    job_table_id=new_job.id, # Uses the new integer foreign key
                    title=opt.get("title"),
                    link=opt.get("link")
                )
                new_job.apply_options.append(new_option)

            db.add(new_job)
            db.flush() # Flushes to generate new_job.id before processing children
            saved_count += 1

        db.commit()
        return {"status": "success", "fetched": len(jobs_results), "new_saved": saved_count}

    except Exception as e:
        db.rollback()
        raise HTTPException(status_code=500, detail=str(e))


@router.post("/search-and-save-english")
def search_and_save_english_jobs(payload: JobSearchRequest, db: Session = Depends(get_db)):
    try:
        job_fetcher = Jobs(
            engine=payload.engine_name,
            q=payload.q,
            location=payload.location,
            language="en",
            country=payload.country,
        )

        jobs_results = job_fetcher.search()
        saved_count = 0

        for item in jobs_results:
            job_id = item.get("job_id")
            existing_job = (
                db.query(EnglishJobModel)
                .filter(EnglishJobModel.job_id == job_id)
                .first()
            )
            if existing_job:
                continue

            detected_ext = item.get("detected_extensions", {})
            new_job = EnglishJobModel(
                job_id=job_id,
                title=item.get("title"),
                company_name=item.get("company_name"),
                location=item.get("location"),
                via=item.get("via"),
                share_link=item.get("share_link"),
                thumbnail=item.get("thumbnail"),
                schedule_type=detected_ext.get("schedule_type"),
                source_link=item.get("source_link"),
                description=item.get("description"),
            )

            for opt in item.get("apply_options", []):
                new_job.apply_options.append(
                    EnglishApplyOptionModel(
                        title=opt.get("title"),
                        link=opt.get("link"),
                    )
                )

            db.add(new_job)
            saved_count += 1

        db.commit()
        return {
            "status": "success",
            "fetched": len(jobs_results),
            "new_saved": saved_count,
        }

    except Exception as e:
        db.rollback()
        raise HTTPException(status_code=500, detail=str(e))