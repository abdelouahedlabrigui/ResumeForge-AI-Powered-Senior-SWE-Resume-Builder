"""Stage 1: normalise, hash, deduplicate and store a job offer as PENDING."""
import json

from fastapi import HTTPException, status
from sqlalchemy import select
from sqlalchemy.exc import IntegrityError
from sqlalchemy.orm import Session

from app.models import JobOffer, JobStatus
from app.services.markdown_parser import parse_markdown
from app.services.pipeline import get_or_create_company


def create_offer(
    db: Session,
    text: str,
    *,
    title: str | None = None,
    filename: str | None = None,
    company_hint: str | None = None,
) -> JobOffer:
    parsed = parse_markdown(text)
    if not parsed.body:
        raise HTTPException(status.HTTP_422_UNPROCESSABLE_ENTITY, "Markdown is empty after normalisation")

    existing_id = db.scalar(select(JobOffer.id).where(JobOffer.content_hash == parsed.content_hash))
    if existing_id is not None:
        raise HTTPException(
            status.HTTP_409_CONFLICT,
            detail={"message": "This job offer was already ingested", "existing_offer_id": existing_id},
        )

    fm = parsed.frontmatter
    hint = (company_hint or "").strip() or None
    if hint is None:
        fm_company = fm.get("company")
        if isinstance(fm_company, str) and fm_company.strip():
            hint = fm_company.strip()

    final_title = (title or "").strip() or parsed.title or (filename or "Untitled job offer")
    company = get_or_create_company(db, hint) if hint else None

    offer = JobOffer(
        company_id=company.id if company else None,
        title=final_title[:500],
        source_filename=filename[:500] if filename else None,
        content_hash=parsed.content_hash,
        raw_markdown=parsed.normalized,
        frontmatter_json=parsed.frontmatter_json,
        status=JobStatus.PENDING,
    )
    db.add(offer)
    try:
        db.commit()
    except IntegrityError:  # lost a race with a concurrent identical upload
        db.rollback()
        existing_id = db.scalar(select(JobOffer.id).where(JobOffer.content_hash == parsed.content_hash))
        raise HTTPException(
            status.HTTP_409_CONFLICT,
            detail={"message": "This job offer was already ingested", "existing_offer_id": existing_id},
        )
    db.refresh(offer)
    return offer


def load_frontmatter(offer: JobOffer) -> dict:
    if not offer.frontmatter_json:
        return {}
    try:
        data = json.loads(offer.frontmatter_json)
        return data if isinstance(data, dict) else {}
    except json.JSONDecodeError:
        return {}
