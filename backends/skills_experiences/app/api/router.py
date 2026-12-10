# app/api/router.py
from typing import List, Optional, Iterator

from fastapi import APIRouter, Depends, File, HTTPException, UploadFile, Query, status
from sqlalchemy.orm import Session
from sqlalchemy import func

# Project local imports
from ..db.database import SessionLocal
from ..db import models
from ..services.ingestion_service import IngestionService

router = APIRouter()


# -------------------------------------------------------------------------
# Dependency: DB session
# -------------------------------------------------------------------------
def get_db() -> Iterator[Session]:
    """Yield a SQLAlchemy session and ensure it is closed after the request."""
    db = SessionLocal()
    try:
        yield db
    finally:
        db.close()


# -------------------------------------------------------------------------
# Response models
# -------------------------------------------------------------------------
from pydantic import BaseModel


class IngestResponse(BaseModel):
    processed_files: int
    message: str = "Ingestion completed successfully"


class ExperienceResponse(BaseModel):
    id: int
    content: str
    project_id: int
    source_filename: str
    impact_score: Optional[float] = None


class SkillAggregationItem(BaseModel):
    skill_name: str
    usage_count: int


class SkillAggregationResponse(BaseModel):
    total_skills: int
    items: List[SkillAggregationItem]


# -------------------------------------------------------------------------
# Routes
# -------------------------------------------------------------------------

@router.post(
    "/ingest",
    response_model=IngestResponse,
    status_code=status.HTTP_202_ACCEPTED,
    summary="Upload one README for automatic extraction",
)
async def ingest_projects(
    file: UploadFile = File(..., description="A single README.md file"),
    db: Session = Depends(get_db),
):
    """
    Accept one README file, forward it to the `IngestionService`,
    and persist the extracted `Project`, `Skill`, `ProjectSkill`, and
    `Experience` entities.
    """
    if not file.filename:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="A README file must be provided",
        )

    service = IngestionService()
    try:
        processed = await service.ingest_files(files=[file], db=db)
    except Exception as exc:  # pragma: no cover
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail=str(exc),
        )
    return IngestResponse(processed_files=len(processed))


@router.get(
    "/search/experiences",
    response_model=List[ExperienceResponse],
    summary="Search experiences by keyword and/or skill",
)
def search_experiences(
    keyword: Optional[str] = Query(
        None, description="Free‑text search within experience bullet points"
    ),
    skill: Optional[str] = Query(
        None, description="Filter experiences that reference a particular skill"
    ),
    db: Session = Depends(get_db),
):
    """
    Returns a list of `Experience` rows that match the supplied filters.
    If both parameters are supplied they are combined with AND logic.
    """
    query = db.query(models.Experience)

    if keyword:
        query = query.filter(
            models.Experience.description_text.ilike(f"%{keyword}%")
        )

    if skill:
        # Join through the association table to filter by skill name
        query = (
            query.join(models.Project, models.Experience.project_id == models.Project.project_id)
            .join(
                models.ProjectSkill,
                models.ProjectSkill.project_id == models.Project.project_id,
            )
            .join(models.Skill, models.Skill.skill_id == models.ProjectSkill.skill_id)
            .filter(models.Skill.skill_name.ilike(f"%{skill}%"))
        )

    results = query.all()
    return [
        ExperienceResponse(
            id=exp.experience_id,
            content=exp.description_text,
            project_id=exp.project_id,
            source_filename=exp.project.source_file_name,
            impact_score=exp.impact_score,
        )
        for exp in results
    ]


@router.get(
    "/metrics/skills",
    response_model=SkillAggregationResponse,
    summary="Aggregate skill usage frequency across all projects",
)
def aggregate_skills(db: Session = Depends(get_db)):
    """
    Returns each skill name together with the number of projects it appears in.
    """
    # Count distinct project‑skill pairs per skill
    agg_query = (
        db.query(models.Skill.skill_name.label("skill_name"), func.count(models.ProjectSkill.project_id).label("usage_count"))
        .join(models.ProjectSkill, models.Skill.skill_id == models.ProjectSkill.skill_id)
        .group_by(models.Skill.skill_id, models.Skill.skill_name)
        .order_by(func.count(models.ProjectSkill.project_id).desc())
    )

    items = [
        SkillAggregationItem(skill_name=row.skill_name, usage_count=row.usage_count)
        for row in agg_query.all()
    ]

    return SkillAggregationResponse(total_skills=len(items), items=items)