"""Request / response models for the HTTP API."""
from datetime import datetime

from pydantic import BaseModel, ConfigDict, Field

from app.schemas.llm import PillarInsight


class IngestRawRequest(BaseModel):
    title: str | None = None
    markdown: str = Field(min_length=1)
    company_hint: str | None = None


class IngestResponse(BaseModel):
    job_offer_id: int
    status: str
    title: str


class CompanyRef(BaseModel):
    model_config = ConfigDict(from_attributes=True)
    id: int
    name: str
    industry: str | None = None
    headquarters: str | None = None


class EcosystemOut(BaseModel):
    model_config = ConfigDict(from_attributes=True)
    id: int
    entity_name: str
    relation_type: str
    source_type: str
    confidence: float | None = None
    context_notes: str | None = None


class NlpEntityOut(BaseModel):
    model_config = ConfigDict(from_attributes=True)
    id: int
    text: str
    label: str
    score: float | None = None


class PillarsOut(BaseModel):
    culture_and_values: PillarInsight | None = None
    work_environment: PillarInsight | None = None
    training_and_development: PillarInsight | None = None
    client_experience: PillarInsight | None = None
    innovation_and_growth: PillarInsight | None = None


class OfferDetail(BaseModel):
    id: int
    title: str
    status: str
    error_message: str | None = None
    company: CompanyRef | None = None
    source_filename: str | None = None
    content_hash: str
    frontmatter: dict = Field(default_factory=dict)
    created_at: datetime
    pillars: PillarsOut | None = None
    model_used: str | None = None
    has_dossier: bool = False
    ecosystem: list[EcosystemOut] = Field(default_factory=list)
    nlp_entities: list[NlpEntityOut] = Field(default_factory=list)
    raw_markdown: str | None = None


class OfferSummary(BaseModel):
    id: int
    title: str
    status: str
    company: CompanyRef | None = None
    created_at: datetime
    avg_strength_score: float | None = None


class OfferList(BaseModel):
    total: int
    limit: int
    offset: int
    items: list[OfferSummary]


class CompanyListItem(CompanyRef):
    offer_count: int = 0


class PillarAggregate(BaseModel):
    pillar: str
    offers_scored: int
    avg_strength_score: float | None = None
    latest_summary: str | None = None
    top_signals: list[str] = Field(default_factory=list)
    red_flags_or_gaps: list[str] = Field(default_factory=list)


class EcosystemAggregate(BaseModel):
    entity_name: str
    relation_type: str
    mentions: int
    source_types: list[str]
    sample_notes: list[str] = Field(default_factory=list)


class CompanyProfile(BaseModel):
    company: CompanyRef
    offers_total: int
    offers_completed: int
    offers: list[OfferSummary]
    pillars: list[PillarAggregate]
    ecosystem: list[EcosystemAggregate]


class SharedEntity(BaseModel):
    entity_name: str
    relation_types: list[str]


class RelatedCompany(BaseModel):
    company: CompanyRef
    shared_count: int
    shared_entities: list[SharedEntity]
