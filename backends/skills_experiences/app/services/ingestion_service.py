# app/services/ingestion_service.py
import logging
from pathlib import Path
from typing import List

from fastapi import UploadFile
from sqlalchemy.orm import Session
from sqlalchemy.exc import SQLAlchemyError

from ..db import models
from ..db.models import Project, Skill, ProjectSkill, Experience, MarkdownFile
from ..schemas.extraction import Extraction
from ..services.ollama_service import OllamaService

logger = logging.getLogger(__name__)


class IngestionService:
    """
    Service responsible for taking raw markdown files, extracting structured data
    via the Ollama model and persisting the resulting entities.
    """

    @staticmethod
    def _get_or_create_skill(
        db: Session, skill_name: str, category: str | None
    ) -> Skill:
        """Retrieve a Skill by name or create it if it does not exist."""
        skill = (
            db.query(Skill)
            .filter(Skill.skill_name == skill_name)
            .one_or_none()
        )
        if not skill:
            skill = Skill(skill_name=skill_name, category=category)
            db.add(skill)
            db.flush()  # populates skill.id for later use
        elif not skill.category and category:
            skill.category = category
        return skill

    @staticmethod
    def _persist_project(
        db: Session,
        filename: str,
        extraction: Extraction,
        raw_content: str,
    ) -> Project:
        """
        Create a Project record (and its related MarkdownFile) from the extraction
        information and raw markdown content.
        """
        project_name = (
            extraction.project_name.strip() or Path(filename).stem
        )
        markdown_file = (
            db.query(MarkdownFile)
            .filter(MarkdownFile.filename == filename)
            .one_or_none()
        )
        if markdown_file:
            markdown_file.raw_content = raw_content
        else:
            markdown_file = MarkdownFile(
                filename=filename,
                raw_content=raw_content,
            )

        project = (
            db.query(Project)
            .filter(Project.source_file_name == filename)
            .order_by(Project.project_id)
            .first()
        )
        if project:
            project.project_name = project_name
            project.description = extraction.description
            project.repository_url = extraction.repository_url
            project.raw_content = raw_content
            project.markdown_file = markdown_file
            project.experiences.clear()
            project.outcomes.clear()
            project.project_skills.clear()
        else:
            project = Project(
                project_name=project_name,
                description=extraction.description,
                repository_url=extraction.repository_url,
                source_file_name=filename,
                raw_content=raw_content,
                markdown_file=markdown_file,
            )
            db.add(project)
        db.flush()  # obtain project.id

        # Persist experiences linked to the project
        for experience in extraction.experiences:
            exp = Experience(
                project_id=project.project_id,
                description_text=experience.description_text,
                impact_score=experience.impact_score,
            )
            db.add(exp)

        for outcome_text in extraction.outcomes:
            outcome = models.ProjectOutcome(
                project_id=project.project_id,
                content=outcome_text,
            )
            db.add(outcome)

        # Persist skills and linking entries
        for extracted_skill in extraction.skills:
            skill = IngestionService._get_or_create_skill(
                db, extracted_skill.skill_name, extracted_skill.category
            )
            link = ProjectSkill(project_id=project.project_id, skill_id=skill.skill_id)
            db.add(link)

        return project

    @staticmethod
    async def ingest_files(
        files: List[UploadFile],
        db: Session,
    ) -> List[int]:
        """
        Process a batch of uploaded markdown files.

        Args:
            files: List of FastAPI UploadFile objects representing README.md files.
            db: An active SQLAlchemy Session (provided via Depends).

        Returns:
            A list of newly created Project IDs.

        Raises:
            RuntimeError: If any file cannot be processed; the whole transaction
                will be rolled back to keep the database consistent.
        """
        created_project_ids: List[int] = []

        try:
            async with OllamaService() as ollama:
                with db.begin():  # atomic transaction for the whole batch
                    for upload in files:
                        logger.info("Ingesting file %s", upload.filename)

                        # -------------------------------------------------
                        # 1️⃣ Read raw markdown content
                        # -------------------------------------------------
                        raw_bytes = upload.file.read()
                        raw_content = raw_bytes.decode(encoding="utf-8")

                        # -------------------------------------------------
                        # 2️⃣ Extract structured data via Ollama
                        # -------------------------------------------------
                        try:
                            extraction: Extraction = await ollama.extract(
                                raw_content
                            )
                        except Exception as exc:  # pragma: no cover
                            logger.error(
                                "Ollama extraction failed for %s: %s",
                                upload.filename,
                                exc,
                            )
                            raise RuntimeError(
                                f"Failed to extract data from {upload.filename}"
                            ) from exc

                        # -------------------------------------------------
                        # 3️⃣ Persist Project + related entities
                        # -------------------------------------------------
                        project = IngestionService._persist_project(
                            db=db,
                            filename=upload.filename,
                            extraction=extraction,
                            raw_content=raw_content,
                        )
                        created_project_ids.append(project.project_id)

        except (SQLAlchemyError, RuntimeError) as exc:  # pragma: no cover
            logger.exception("Batch ingestion failed, rolling back")
            db.rollback()
            raise RuntimeError("Ingestion aborted due to an internal error") from exc

        return created_project_ids