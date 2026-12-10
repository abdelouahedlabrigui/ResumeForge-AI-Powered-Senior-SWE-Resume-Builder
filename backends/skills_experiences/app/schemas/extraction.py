

from typing import List, Optional

from pydantic import BaseModel, Field


class ExtractedSkill(BaseModel):
    skill_name: str
    category: Optional[str] = None


class ExtractedExperience(BaseModel):
    description_text: str
    impact_score: Optional[float] = Field(default=None, ge=0, le=10)


class Extraction(BaseModel):
    project_name: str
    description: str
    skills: List[ExtractedSkill]
    experiences: List[ExtractedExperience]
    repository_url: Optional[str] = None
    outcomes: List[str] = Field(default_factory=list)