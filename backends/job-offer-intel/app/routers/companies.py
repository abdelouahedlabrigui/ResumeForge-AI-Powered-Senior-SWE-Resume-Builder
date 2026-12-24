"""/api/v1/companies endpoints (aggregation across postings)."""
from collections import defaultdict

from fastapi import APIRouter, Depends, HTTPException, status
from sqlalchemy import func, select
from sqlalchemy.orm import Session, joinedload

from app.core.database import get_db
from app.models import Company, CompanyEcosystem, JobOffer, JobStatus
from app.schemas.api import (
    CompanyListItem,
    CompanyProfile,
    CompanyRef,
    EcosystemAggregate,
    PillarAggregate,
    RelatedCompany,
    SharedEntity,
)
from app.schemas.llm import PILLAR_COLUMNS
from app.services.serializers import offer_summary, parse_pillar

router = APIRouter(prefix="/api/v1/companies", tags=["companies"])


def _get_company(db: Session, company_id: int) -> Company:
    company = db.get(Company, company_id)
    if company is None:
        raise HTTPException(status.HTTP_404_NOT_FOUND, f"Company {company_id} not found")
    return company


def _dedupe(items: list[str], cap: int) -> list[str]:
    seen, out = set(), []
    for item in items:
        key = item.strip().lower()
        if key and key not in seen:
            seen.add(key)
            out.append(item.strip())
        if len(out) >= cap:
            break
    return out


@router.get("", response_model=list[CompanyListItem])
def list_companies(db: Session = Depends(get_db)):
    rows = db.execute(
        select(Company, func.count(JobOffer.id))
        .outerjoin(JobOffer, JobOffer.company_id == Company.id)
        # SQL Server requires every selected non-aggregate company column in GROUP BY.
        .group_by(
            Company.id,
            Company.name,
            Company.industry,
            Company.headquarters,
            Company.created_at,
        )
        .order_by(Company.name)
    ).all()
    return [CompanyListItem(**CompanyRef.model_validate(c).model_dump(), offer_count=n) for c, n in rows]


@router.get("/{company_id}/profile", response_model=CompanyProfile)
def company_profile(company_id: int, db: Session = Depends(get_db)):
    company = _get_company(db, company_id)
    offers = db.scalars(
        select(JobOffer)
        .where(JobOffer.company_id == company_id)
        .options(joinedload(JobOffer.company), joinedload(JobOffer.analysis), joinedload(JobOffer.ecosystem))
        .order_by(JobOffer.created_at.desc())
    ).unique().all()
    completed = [o for o in offers if o.status == JobStatus.COMPLETED and o.analysis is not None]

    pillars: list[PillarAggregate] = []
    for key in PILLAR_COLUMNS:
        parsed = [(o, parse_pillar(o.analysis, key)) for o in completed]
        parsed = [(o, p) for o, p in parsed if p is not None]
        scores = [p.strength_score for _, p in parsed]
        pillars.append(
            PillarAggregate(
                pillar=key,
                offers_scored=len(parsed),
                avg_strength_score=round(sum(scores) / len(scores), 2) if scores else None,
                latest_summary=parsed[0][1].summary if parsed else None,
                top_signals=_dedupe([s for _, p in parsed for s in p.signals], 15),
                red_flags_or_gaps=_dedupe([s for _, p in parsed for s in p.red_flags_or_gaps], 15),
            )
        )

    groups: dict[tuple[str, str], dict] = {}
    for o in offers:
        for e in o.ecosystem:
            g = groups.setdefault(
                (e.entity_name.lower(), e.relation_type),
                {"name": e.entity_name, "offers": set(), "sources": set(), "notes": []},
            )
            g["offers"].add(o.id)
            g["sources"].add(e.source_type)
            if e.context_notes:
                g["notes"].append(e.context_notes)
    ecosystem = [
        EcosystemAggregate(
            entity_name=g["name"],
            relation_type=rel,
            mentions=len(g["offers"]),
            source_types=sorted(g["sources"]),
            sample_notes=_dedupe(g["notes"], 3),
        )
        for (_, rel), g in groups.items()
    ]
    ecosystem.sort(key=lambda a: (-a.mentions, a.relation_type, a.entity_name.lower()))

    return CompanyProfile(
        company=CompanyRef.model_validate(company),
        offers_total=len(offers),
        offers_completed=len(completed),
        offers=[offer_summary(o) for o in offers],
        pillars=pillars,
        ecosystem=ecosystem,
    )


@router.get("/{company_id}/related", response_model=list[RelatedCompany])
def related_companies(company_id: int, db: Session = Depends(get_db)):
    """Other companies that share partners / vendors / competitors with this one."""
    _get_company(db, company_id)
    mine = db.scalars(select(CompanyEcosystem).where(CompanyEcosystem.company_id == company_id)).all()
    names = {e.entity_name.lower() for e in mine}
    if not names:
        return []
    others = db.scalars(
        select(CompanyEcosystem).where(
            CompanyEcosystem.company_id.is_not(None),
            CompanyEcosystem.company_id != company_id,
            func.lower(CompanyEcosystem.entity_name).in_(names),
        )
    ).all()

    shared: dict[int, dict[str, tuple[str, set[str]]]] = defaultdict(dict)
    for e in others:
        display, rels = shared[e.company_id].setdefault(e.entity_name.lower(), (e.entity_name, set()))
        rels.add(e.relation_type)

    results = []
    for cid, ents in shared.items():
        company = db.get(Company, cid)
        results.append(
            RelatedCompany(
                company=CompanyRef.model_validate(company),
                shared_count=len(ents),
                shared_entities=[
                    SharedEntity(entity_name=name, relation_types=sorted(rels)) for name, rels in sorted(ents.values())
                ],
            )
        )
    results.sort(key=lambda r: (-r.shared_count, r.company.name.lower()))
    return results
