"""Pass A structured-output contract (validated against the LLM's JSON)."""
from typing import Literal

from pydantic import BaseModel, Field


class PillarInsight(BaseModel):
    summary: str
    signals: list[str] = Field(description="Direct quotes or concrete clues from the posting")
    strength_score: int = Field(ge=1, le=5)
    red_flags_or_gaps: list[str]


class EcosystemEntity(BaseModel):
    name: str
    relation_type: Literal["PARTNER", "COMPETITOR", "VENDOR", "CLIENT_DOMAIN"]
    source_type: Literal["EXPLICIT_LLM", "INFERRED_LLM"]
    context_notes: str


class CompanyAwarenessOutput(BaseModel):
    company_name: str
    industry: str
    culture_and_values: PillarInsight
    work_environment: PillarInsight
    training_and_development: PillarInsight
    client_experience: PillarInsight
    innovation_and_growth: PillarInsight
    ecosystem: list[EcosystemEntity] = Field(
        min_length=1,
        description="At least one relevant partner, vendor, client domain, or inferred competitor",
    )


# pillar key -> JobOffer analysis column
PILLAR_COLUMNS: dict[str, str] = {
    "culture_and_values": "culture_values_json",
    "work_environment": "work_environment_json",
    "training_and_development": "training_dev_json",
    "client_experience": "client_experience_json",
    "innovation_and_growth": "innovation_growth_json",
}
