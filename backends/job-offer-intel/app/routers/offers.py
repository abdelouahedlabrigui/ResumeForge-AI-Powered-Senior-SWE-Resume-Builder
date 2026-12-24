"""/api/v1/offers endpoints."""
import re
from datetime import datetime
from typing import Literal

from fastapi import APIRouter, BackgroundTasks, Depends, File, Form, HTTPException, Query, UploadFile, status
from fastapi.responses import PlainTextResponse
from sqlalchemy import func, select
from sqlalchemy.orm import Session, joinedload

from app.core.config import get_settings
from app.core.database import get_db
from app.models import Company, CompanyEcosystem, JobOffer, JobStatus
from app.schemas.api import EcosystemOut, IngestRawRequest, IngestResponse, OfferDetail, OfferList
from app.schemas.llm import PILLAR_COLUMNS
from app.services.ingest import create_offer
from app.services.pipeline import run_pipeline
from app.services.serializers import avg_score, offer_detail, offer_summary, pillar_scores

router = APIRouter(prefix="/api/v1/offers", tags=["offers"])

PillarName = Literal[
    "culture_and_values",
    "work_environment",
    "training_and_development",
    "client_experience",
    "innovation_and_growth",
]


def _get_offer(db: Session, offer_id: int) -> JobOffer:
    offer = db.scalar(
        select(JobOffer)
        .where(JobOffer.id == offer_id)
        .options(
            joinedload(JobOffer.company),
            joinedload(JobOffer.analysis),
            joinedload(JobOffer.ecosystem),
            joinedload(JobOffer.entities),
        )
    )
    if offer is None:
        raise HTTPException(status.HTTP_404_NOT_FOUND, f"Job offer {offer_id} not found")
    return offer


@router.post("/ingest", response_model=IngestResponse, status_code=status.HTTP_202_ACCEPTED)
def ingest_file(
    background_tasks: BackgroundTasks,
    file: UploadFile = File(..., description="A .md job posting"),
    company_hint: str | None = Form(None),
    db: Session = Depends(get_db),
):
    filename = file.filename or "upload.md"
    if not filename.lower().endswith((".md", ".markdown", ".txt")):
        raise HTTPException(status.HTTP_415_UNSUPPORTED_MEDIA_TYPE, "Upload a .md / .markdown file")
    limit = get_settings().max_upload_bytes
    data = file.file.read(limit + 1)
    if len(data) > limit:
        raise HTTPException(status.HTTP_413_REQUEST_ENTITY_TOO_LARGE, f"File exceeds {limit} bytes")
    try:
        text = data.decode("utf-8-sig")
    except UnicodeDecodeError:
        raise HTTPException(status.HTTP_422_UNPROCESSABLE_ENTITY, "File must be UTF-8 encoded")

    offer = create_offer(db, text, filename=filename, company_hint=company_hint)
    background_tasks.add_task(run_pipeline, offer.id)
    return IngestResponse(job_offer_id=offer.id, status=offer.status, title=offer.title)


@router.post("/ingest-raw", response_model=IngestResponse, status_code=status.HTTP_202_ACCEPTED)
def ingest_raw(body: IngestRawRequest, background_tasks: BackgroundTasks, db: Session = Depends(get_db)):
    if len(body.markdown.encode("utf-8")) > get_settings().max_upload_bytes:
        raise HTTPException(status.HTTP_413_REQUEST_ENTITY_TOO_LARGE, "Markdown too large")
    offer = create_offer(db, body.markdown, title=body.title, company_hint=body.company_hint)
    background_tasks.add_task(run_pipeline, offer.id)
    return IngestResponse(job_offer_id=offer.id, status=offer.status, title=offer.title)


@router.get("", response_model=OfferList)
def list_offers(
    company_id: int | None = None,
    company: str | None = Query(None, description="Case-insensitive company name contains"),
    status_filter: str | None = Query(None, alias="status"),
    date_from: datetime | None = None,
    date_to: datetime | None = None,
    pillar: PillarName | None = Query(None, description="Pillar used by min_score (default: average of all)"),
    min_score: float | None = Query(None, ge=1, le=5),
    limit: int = Query(25, ge=1, le=200),
    offset: int = Query(0, ge=0),
    db: Session = Depends(get_db),
):
    q = select(JobOffer).outerjoin(Company, JobOffer.company_id == Company.id)
    if company_id is not None:
        q = q.where(JobOffer.company_id == company_id)
    if company:
        q = q.where(func.lower(Company.name).contains(company.lower()))
    if status_filter:
        q = q.where(JobOffer.status == status_filter.upper())
    if date_from:
        q = q.where(JobOffer.created_at >= date_from.replace(tzinfo=None))
    if date_to:
        q = q.where(JobOffer.created_at <= date_to.replace(tzinfo=None))
    q = q.options(joinedload(JobOffer.company), joinedload(JobOffer.analysis)).order_by(JobOffer.created_at.desc())

    if min_score is None:
        total = db.scalar(select(func.count()).select_from(q.order_by(None).with_only_columns(JobOffer.id).subquery()))
        offers = db.scalars(q.limit(limit).offset(offset)).unique().all()
    else:  # pillar scores live in JSON text columns, so filter after parsing
        candidates = db.scalars(q).unique().all()

        def keep(o: JobOffer) -> bool:
            scores = pillar_scores(o.analysis)
            if not scores:
                return False
            value = scores.get(pillar) if pillar else sum(scores.values()) / len(scores)
            return value is not None and value >= min_score

        matched = [o for o in candidates if keep(o)]
        total = len(matched)
        offers = matched[offset : offset + limit]

    return OfferList(total=total or 0, limit=limit, offset=offset, items=[offer_summary(o) for o in offers])


@router.get("/{offer_id}", response_model=OfferDetail)
def get_offer(offer_id: int, include_markdown: bool = False, db: Session = Depends(get_db)):
    return offer_detail(_get_offer(db, offer_id), include_markdown=include_markdown)


@router.get("/{offer_id}/dossier")
def get_dossier(
    offer_id: int,
    format: Literal["markdown", "json"] = "markdown",
    download: bool = False,
    db: Session = Depends(get_db),
):
    offer = _get_offer(db, offer_id)
    if offer.analysis is None or not offer.analysis.long_form_dossier_md:
        raise HTTPException(
            status.HTTP_409_CONFLICT,
            detail={"message": "Dossier not available yet", "status": offer.status, "error": offer.error_message},
        )
    md = offer.analysis.long_form_dossier_md
    if format == "json":
        return {"job_offer_id": offer.id, "title": offer.title, "model_used": offer.analysis.model_used, "dossier_md": md}
    headers = {}
    if download:
        slug = re.sub(r"[^A-Za-z0-9]+", "-", offer.title).strip("-").lower()[:80] or f"offer-{offer.id}"
        headers["Content-Disposition"] = f'attachment; filename="dossier-{offer.id}-{slug}.md"'
    return PlainTextResponse(md, media_type="text/markdown; charset=utf-8", headers=headers)


@router.get("/{offer_id}/ecosystem", response_model=list[EcosystemOut])
def get_ecosystem(
    offer_id: int,
    relation_type: Literal["PARTNER", "COMPETITOR", "VENDOR", "CLIENT_DOMAIN"] | None = None,
    source_type: Literal["EXPLICIT_NLP", "EXPLICIT_LLM", "INFERRED_LLM"] | None = None,
    db: Session = Depends(get_db),
):
    if db.get(JobOffer, offer_id) is None:
        raise HTTPException(status.HTTP_404_NOT_FOUND, f"Job offer {offer_id} not found")
    q = select(CompanyEcosystem).where(CompanyEcosystem.job_offer_id == offer_id)
    if relation_type:
        q = q.where(CompanyEcosystem.relation_type == relation_type)
    if source_type:
        q = q.where(CompanyEcosystem.source_type == source_type)
    return db.scalars(q.order_by(CompanyEcosystem.relation_type, CompanyEcosystem.entity_name)).all()


@router.post("/{offer_id}/reprocess", response_model=IngestResponse, status_code=status.HTTP_202_ACCEPTED)
def reprocess(offer_id: int, background_tasks: BackgroundTasks, db: Session = Depends(get_db)):
    """Re-run only the Ollama stages (Pass A + B); stored NLP entities are reused."""
    offer = db.get(JobOffer, offer_id)
    if offer is None:
        raise HTTPException(status.HTTP_404_NOT_FOUND, f"Job offer {offer_id} not found")
    if offer.status not in (JobStatus.COMPLETED, JobStatus.FAILED):
        raise HTTPException(
            status.HTTP_409_CONFLICT, detail={"message": "Offer is still being processed", "status": offer.status}
        )
    offer.status = JobStatus.PENDING
    offer.error_message = None
    db.commit()
    background_tasks.add_task(run_pipeline, offer.id, True)
    return IngestResponse(job_offer_id=offer.id, status=offer.status, title=offer.title)
