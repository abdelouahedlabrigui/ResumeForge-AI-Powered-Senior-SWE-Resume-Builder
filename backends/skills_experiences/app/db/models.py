# app/db/models.py
from datetime import datetime

from sqlalchemy import Column, DateTime, Float, ForeignKey, Integer, String, Text, Table
from sqlalchemy.orm import relationship, validates

from .database import Base


# -------------------------------------------------------------------------
# Association table for many‑to‑many relation between Project and Skill
# -------------------------------------------------------------------------
class ProjectSkill(Base):
    __tablename__ = "project_skill"

    project_id = Column(
        Integer,
        ForeignKey("project.project_id", ondelete="CASCADE"),
        primary_key=True,
    )
    skill_id = Column(
        Integer,
        ForeignKey("skill.skill_id", ondelete="CASCADE"),
        primary_key=True,
    )
    # optional: timestamp for when the link was created
    created_at = Column(
        DateTime, nullable=False, default=datetime.utcnow, server_default="GETUTCDATE()"
    )

    # relationships back to parent tables (read‑only, no cascade)
    project = relationship("Project", back_populates="project_skills")
    skill = relationship("Skill", back_populates="project_skills")


# -------------------------------------------------------------------------
# Core domain models
# -------------------------------------------------------------------------
class MarkdownFile(Base):
    """
    Represents the raw markdown file that was uploaded.
    Keeping a separate table makes traceability easier and allows
    future extensions (e.g., file size, hash, processing status).
    """

    __tablename__ = "markdown_file"

    file_id = Column(Integer, primary_key=True, autoincrement=True)
    filename = Column(String(255), nullable=False, unique=True, index=True)
    raw_content = Column(Text, nullable=False)

    created_at = Column(
        DateTime, nullable=False, default=datetime.utcnow, server_default="GETUTCDATE()"
    )
    updated_at = Column(
        DateTime,
        nullable=False,
        default=datetime.utcnow,
        onupdate=datetime.utcnow,
        server_default="GETUTCDATE()",
    )

    # One markdown file can generate many projects (e.g., when a repo contains several sub‑projects)
    projects = relationship(
        "Project",
        back_populates="markdown_file",
        cascade="all, delete-orphan",
        lazy="selectin",
    )

    @validates("filename")
    def validate_filename(self, key, value):
        if not value or not value.strip():
            raise ValueError("filename must be a non‑empty string")
        return value.strip()


class Project(Base):
    __tablename__ = "project"

    project_id = Column(Integer, primary_key=True, autoincrement=True)
    project_name = Column(String(200), nullable=False, index=True)
    description = Column(Text, nullable=True)
    repository_url = Column(String(2048), nullable=True)
    source_file_name = Column(String(255), nullable=False, index=True)
    raw_content = Column(Text, nullable=False)

    created_at = Column(
        DateTime, nullable=False, default=datetime.utcnow, server_default="GETUTCDATE()"
    )

    # foreign key to the originating markdown file (optional but helpful)
    markdown_file_id = Column(
        Integer,
        ForeignKey("markdown_file.file_id", ondelete="SET NULL"),
        nullable=True,
        index=True,
    )
    markdown_file = relationship("MarkdownFile", back_populates="projects")

    # one‑to‑many: Project -> Experience
    experiences = relationship(
        "Experience",
        back_populates="project",
        cascade="all, delete-orphan",
        lazy="selectin",
    )
    outcomes = relationship(
        "ProjectOutcome",
        back_populates="project",
        cascade="all, delete-orphan",
        lazy="selectin",
    )

    # many‑to‑many via association object ProjectSkill
    project_skills = relationship(
        "ProjectSkill", back_populates="project", cascade="all, delete-orphan", lazy="selectin"
    )
    skills = relationship(
        "Skill",
        secondary="project_skill",
        back_populates="projects",
        lazy="selectin",
    )

    @validates("project_name", "source_file_name")
    def validate_non_empty_strings(self, key, value):
        if not value or not value.strip():
            raise ValueError(f"{key} must be a non‑empty string")
        return value.strip()


class ProjectOutcome(Base):
    __tablename__ = "project_outcome"

    outcome_id = Column(Integer, primary_key=True, autoincrement=True)
    project_id = Column(
        Integer,
        ForeignKey("project.project_id", ondelete="CASCADE"),
        nullable=False,
        index=True,
    )
    content = Column(Text, nullable=False)
    created_at = Column(
        DateTime, nullable=False, default=datetime.utcnow, server_default="GETUTCDATE()"
    )

    project = relationship("Project", back_populates="outcomes")

    @validates("content")
    def validate_content(self, key, value):
        if not value or not value.strip():
            raise ValueError("content must be a non‑empty string")
        return value.strip()


class Skill(Base):
    __tablename__ = "skill"

    skill_id = Column(Integer, primary_key=True, autoincrement=True)
    skill_name = Column(String(150), nullable=False, unique=True, index=True)
    category = Column(String(100), nullable=True)

    # many‑to‑many via association object ProjectSkill
    project_skills = relationship(
        "ProjectSkill", back_populates="skill", cascade="all, delete-orphan", lazy="selectin"
    )
    projects = relationship(
        "Project",
        secondary="project_skill",
        back_populates="skills",
        lazy="selectin",
    )

    @validates("skill_name")
    def validate_skill_name(self, key, value):
        if not value or not value.strip():
            raise ValueError("skill_name must be a non‑empty string")
        return value.strip()


class Experience(Base):
    __tablename__ = "experience"

    experience_id = Column(Integer, primary_key=True, autoincrement=True)
    project_id = Column(
        Integer,
        ForeignKey("project.project_id", ondelete="CASCADE"),
        nullable=False,
        index=True,
    )
    description_text = Column(Text, nullable=False)
    impact_score = Column(Float, nullable=True)  # optional numeric score

    created_at = Column(
        DateTime, nullable=False, default=datetime.utcnow, server_default="GETUTCDATE()"
    )

    project = relationship("Project", back_populates="experiences")

    @validates("description_text")
    def validate_description(self, key, value):
        if not value or not value.strip():
            raise ValueError("description_text must be a non‑empty string")
        return value.strip()