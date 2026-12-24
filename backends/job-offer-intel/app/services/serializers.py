"""ORM -> API model helpers (stored pillar JSON is parsed back into PillarInsight)."""
from app.models import CompanyPillarAnalysis, JobOffer
from app.schemas.api import (
    CompanyRef,
    EcosystemOut,
    NlpEntityOut,
    OfferDetail,
    OfferSummary,
    PillarsOut,
)
from app.schemas.llm import PILLAR_COLUMNS, PillarInsight
from app.services.ingest import load_frontmatter


def parse_pillar(analysis: CompanyPillarAnalysis | None, key: str) -> PillarInsight | None:
    if analysis is None:
        return None
    raw = getattr(analysis, PILLAR_COLUMNS[key])
    if not raw:
        return None
    try:
        return PillarInsight.model_validate_json(raw)
    except ValueError:
        return None


def pillar_scores(analysis: CompanyPillarAnalysis | None) -> dict[str, int]:
    scores: dict[str, int] = {}
    for key in PILLAR_COLUMNS:
        p = parse_pillar(analysis, key)
        if p is not None:
            scores[key] = p.strength_score
    return scores


def avg_score(analysis: CompanyPillarAnalysis | None) -> float | None:
    scores = pillar_scores(analysis)
    return round(sum(scores.values()) / len(scores), 2) if scores else None


def offer_summary(offer: JobOffer) -> OfferSummary:
    return OfferSummary(
        id=offer.id,
        title=offer.title,
        status=offer.status,
        company=CompanyRef.model_validate(offer.company) if offer.company else None,
        created_at=offer.created_at,
        avg_strength_score=avg_score(offer.analysis),
    )


def offer_detail(offer: JobOffer, include_markdown: bool = False) -> OfferDetail:
    analysis = offer.analysis
    pillars = None
    if analysis is not None:
        pillars = PillarsOut(**{key: parse_pillar(analysis, key) for key in PILLAR_COLUMNS})
    return OfferDetail(
        id=offer.id,
        title=offer.title,
        status=offer.status,
        error_message=offer.error_message,
        company=CompanyRef.model_validate(offer.company) if offer.company else None,
        source_filename=offer.source_filename,
        content_hash=offer.content_hash,
        frontmatter=load_frontmatter(offer),
        created_at=offer.created_at,
        pillars=pillars,
        model_used=analysis.model_used if analysis else None,
        has_dossier=bool(analysis and analysis.long_form_dossier_md),
        ecosystem=[EcosystemOut.model_validate(e) for e in offer.ecosystem],
        nlp_entities=[NlpEntityOut.model_validate(e) for e in offer.entities],
        raw_markdown=offer.raw_markdown if include_markdown else None,
    )
