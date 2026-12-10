from fastapi import APIRouter, Depends, HTTPException
from sqlalchemy import select
from sqlalchemy.ext.asyncio import AsyncSession
from sqlalchemy.orm import selectinload

from ..db.database import get_db

from ..db.models import (
    Project,
    Experience,
    Skill,
    ProjectSkill,
    MarkdownFile,
)

from ..schemas.project import ProjectResponse


router = APIRouter(
    prefix="/api/projects",
    tags=["Projects"],
)


# =========================================================================
# GET ALL PROJECTS
# =========================================================================

@router.get(
    "",
    response_model=list[ProjectResponse],
)
async def get_projects(
    db: AsyncSession = Depends(get_db),
):
    """
    Get all projects with their related data.

    Includes:
        - Project
        - MarkdownFile
        - Experiences
        - Skills
    """

    stmt = (
        select(Project)
        .options(
            # Project -> MarkdownFile
            selectinload(Project.markdown_file),

            # Project -> Experiences
            selectinload(Project.experiences),

            # Project -> Skills
            selectinload(Project.skills),
        )
        .order_by(Project.project_id)
    )

    result = db.execute(stmt)

    projects = result.scalars().unique().all()

    return projects


# =========================================================================
# GET PROJECT BY ID
# =========================================================================

@router.get(
    "/{project_id}",
    response_model=ProjectResponse,
)
async def get_project(
    project_id: int,
    db: AsyncSession = Depends(get_db),
):
    """
    Get one project with all related data.

    Includes:
        - Project
        - MarkdownFile
        - Experiences
        - Skills
    """

    stmt = (
        select(Project)
        .where(Project.project_id == project_id)
        .options(
            selectinload(Project.markdown_file),

            selectinload(Project.experiences),

            selectinload(Project.project_skills)
                .selectinload(ProjectSkill.skill),

            selectinload(Project.skills),
        )
    )

    result = db.execute(stmt)

    project = result.scalar_one_or_none()

    if project is None:
        raise HTTPException(
            status_code=404,
            detail=f"Project with id {project_id} was not found",
        )

    return project