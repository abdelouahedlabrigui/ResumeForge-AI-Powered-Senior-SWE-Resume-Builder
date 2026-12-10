from datetime import datetime
from typing import Optional

from pydantic import BaseModel, ConfigDict


# -------------------------------------------------------------------------
# MarkdownFile
# -------------------------------------------------------------------------

class MarkdownFileResponse(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    file_id: int
    filename: str
    raw_content: str
    created_at: datetime
    updated_at: datetime


# -------------------------------------------------------------------------
# Experience
# -------------------------------------------------------------------------

class ExperienceResponse(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    experience_id: int
    project_id: int
    description_text: str
    impact_score: Optional[float] = None
    created_at: datetime


class ProjectOutcomeResponse(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    outcome_id: int
    project_id: int
    content: str
    created_at: datetime


# -------------------------------------------------------------------------
# Skill
# -------------------------------------------------------------------------

class SkillResponse(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    skill_id: int
    skill_name: str
    category: Optional[str] = None


# -------------------------------------------------------------------------
# Project
# -------------------------------------------------------------------------

# class ProjectResponse(BaseModel):
#     model_config = ConfigDict(from_attributes=True)

#     project_id: int
#     project_name: str
#     source_file_name: str
#     raw_content: str
#     created_at: datetime

#     markdown_file: Optional[MarkdownFileResponse] = None

#     experiences: list[ExperienceResponse] = []

#     skills: list[SkillResponse] = []

class ProjectSkillResponse(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    project_id: int
    skill_id: int
    created_at: datetime

    skill: Optional[SkillResponse] = None

class ProjectResponse(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    project_id: int
    project_name: str
    description: Optional[str] = None
    repository_url: Optional[str] = None
    source_file_name: str
    raw_content: str
    created_at: datetime

    markdown_file: Optional[MarkdownFileResponse] = None

    experiences: list[ExperienceResponse] = []

    outcomes: list[ProjectOutcomeResponse] = []
    project_skills: list[ProjectSkillResponse] = []

    skills: list[SkillResponse] = []