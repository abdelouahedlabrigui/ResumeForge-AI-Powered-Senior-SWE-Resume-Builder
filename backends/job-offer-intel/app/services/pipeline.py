"""Orchestrates Stages 2-5: NLP -> Pass A -> Pass B -> persist (single transaction)."""
import asyncio
import logging
from dataclasses import dataclass

from sqlalchemy import delete, func, select

from app.core.config import get_settings
from app.core.database import SessionLocal
from app.models import (
    Company,
    CompanyEcosystem,
    CompanyPillarAnalysis,
    JobOffer,
    JobStatus,
    NlpEntity,
)
from app.schemas.llm import PILLAR_COLUMNS, CompanyAwarenessOutput
from app.services import nlp_service
from app.services.ollama_service import get_ollama_client

logger = logging.getLogger(__name__)

_UNKNOWN_COMPANY = {"", "unknown", "n/a", "not specified", "none"}


@dataclass
class _Context:
    markdown: str
    seed_orgs: list[str]
    org_scores: dict[str, float]
    company_hint: str | None


def get_or_create_company(db, name: str) -> Company:
    name = name.strip()[:255]
    company = db.scalar(select(Company).where(func.lower(Company.name) == name.lower()))
    if company is None:
        company = Company(name=name)
        db.add(company)
        db.flush()
    return company


def _prepare(offer_id: int, llm_only: bool) -> _Context:
    """Stage 2 (local NLP). With llm_only, reuse stored entities when they exist."""
    with SessionLocal() as db:
        offer = db.get(JobOffer, offer_id)
        if offer is None:
            raise LookupError(f"job offer {offer_id} not found")
        company_name = offer.company.name if offer.company else None

        existing = list(db.scalars(select(NlpEntity).where(NlpEntity.job_offer_id == offer_id)))
        if llm_only and existing:
            orgs = [e for e in existing if e.label == "ORG"]
        else:
            db.execute(delete(NlpEntity).where(NlpEntity.job_offer_id == offer_id))
            result = nlp_service.analyze(offer.raw_markdown, exclude_company=company_name)
            db.add_all(
                NlpEntity(job_offer_id=offer_id, text=e.text[:500], label=e.label, score=e.score)
                for e in result.entities
            )
            orgs = [e for e in result.org_seeds(company_name)]

        # drop the hiring company from seeds when reusing stored entities too
        ex = (company_name or "").lower()
        orgs = [e for e in orgs if not ex or not (e.text.lower() == ex or e.text.lower() in ex or ex in e.text.lower())]
        offer.status = JobStatus.NLP_DONE
        offer.error_message = None
        db.commit()
        return _Context(
            markdown=offer.raw_markdown,
            seed_orgs=[e.text for e in orgs],
            org_scores={e.text.lower(): float(e.score or 0.0) for e in orgs},
            company_hint=company_name,
        )


def _persist(offer_id: int, awareness: CompanyAwarenessOutput, dossier: str, ctx: _Context) -> None:
    """Stage 5: replace analysis + ecosystem rows and mark COMPLETED in one transaction."""
    with SessionLocal() as db:
        offer = db.get(JobOffer, offer_id)
        if offer is None:
            return

        company = offer.company
        detected = awareness.company_name.strip()
        if company is None and detected.lower() not in _UNKNOWN_COMPANY:
            company = get_or_create_company(db, detected)
            offer.company_id = company.id
        if company is not None and not company.industry and awareness.industry.strip():
            company.industry = awareness.industry.strip()[:255]

        db.execute(delete(CompanyPillarAnalysis).where(CompanyPillarAnalysis.job_offer_id == offer_id))
        db.execute(delete(CompanyEcosystem).where(CompanyEcosystem.job_offer_id == offer_id))
        db.flush()

        analysis = CompanyPillarAnalysis(
            job_offer_id=offer_id,
            long_form_dossier_md=dossier,
            model_used=get_settings().ollama_model,
        )
        for key, column in PILLAR_COLUMNS.items():
            setattr(analysis, column, getattr(awareness, key).model_dump_json())
        db.add(analysis)

        seen: set[tuple[str, str]] = set()
        for ent in awareness.ecosystem:
            name = ent.name.strip()
            if not name or (name.lower(), ent.relation_type) in seen:
                continue
            seen.add((name.lower(), ent.relation_type))
            ner_score = ctx.org_scores.get(name.lower())
            if ent.source_type == "INFERRED_LLM":
                confidence = 0.5
            else:
                confidence = round(max(ner_score or 0.0, 0.8), 4) if ner_score else 0.8
            db.add(
                CompanyEcosystem(
                    company_id=offer.company_id,
                    job_offer_id=offer_id,
                    entity_name=name[:255],
                    relation_type=ent.relation_type,
                    source_type=ent.source_type,
                    confidence=confidence,
                    context_notes=ent.context_notes,
                )
            )

        offer.status = JobStatus.COMPLETED
        offer.error_message = None
        db.commit()


def _mark_failed(offer_id: int, message: str) -> None:
    with SessionLocal() as db:
        offer = db.get(JobOffer, offer_id)
        if offer is not None:
            offer.status = JobStatus.FAILED
            offer.error_message = message[:4000]
            db.commit()


async def run_pipeline(offer_id: int, llm_only: bool = False) -> None:
    """Background entry point. Never raises: failures are recorded on the offer."""
    try:
        ctx = await asyncio.to_thread(_prepare, offer_id, llm_only)
        client = get_ollama_client()
        awareness = await client.extract_awareness(ctx.markdown, ctx.seed_orgs, ctx.company_hint)
        dossier = await client.generate_dossier(ctx.markdown, awareness, ctx.seed_orgs)
        await asyncio.to_thread(_persist, offer_id, awareness, dossier, ctx)
        logger.info("Offer %s completed with %d ecosystem entries", offer_id, len(awareness.ecosystem))
    except Exception as exc:  # noqa: BLE001
        logger.exception("Pipeline failed for offer %s", offer_id)
        try:
            await asyncio.to_thread(_mark_failed, offer_id, f"{type(exc).__name__}: {exc}")
        except Exception:  # noqa: BLE001
            logger.exception("Could not record failure for offer %s", offer_id)
