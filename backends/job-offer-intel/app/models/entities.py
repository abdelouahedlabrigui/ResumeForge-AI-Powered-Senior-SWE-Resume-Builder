"""ORM models. UnicodeText maps to NVARCHAR(MAX) on SQL Server."""
from datetime import datetime, timezone

from sqlalchemy import DateTime, Float, ForeignKey, Integer, String, UnicodeText
from sqlalchemy.orm import DeclarativeBase, Mapped, mapped_column, relationship


def utcnow() -> datetime:
    return datetime.now(timezone.utc).replace(tzinfo=None)


class Base(DeclarativeBase):
    pass


class JobStatus:
    PENDING = "PENDING"
    NLP_DONE = "NLP_DONE"
    COMPLETED = "COMPLETED"
    FAILED = "FAILED"


class Company(Base):
    __tablename__ = "companies"

    id: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    name: Mapped[str] = mapped_column(String(255), unique=True, nullable=False)
    industry: Mapped[str | None] = mapped_column(String(255))
    headquarters: Mapped[str | None] = mapped_column(String(255))
    created_at: Mapped[datetime] = mapped_column(DateTime, default=utcnow, nullable=False)

    job_offers: Mapped[list["JobOffer"]] = relationship(back_populates="company")


class JobOffer(Base):
    __tablename__ = "job_offers"

    id: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    company_id: Mapped[int | None] = mapped_column(ForeignKey("companies.id"), index=True)
    title: Mapped[str] = mapped_column(String(500), nullable=False)
    source_filename: Mapped[str | None] = mapped_column(String(500))
    content_hash: Mapped[str] = mapped_column(String(64), unique=True, nullable=False)
    raw_markdown: Mapped[str] = mapped_column(UnicodeText, nullable=False)
    frontmatter_json: Mapped[str | None] = mapped_column(UnicodeText)
    status: Mapped[str] = mapped_column(String(20), default=JobStatus.PENDING, index=True, nullable=False)
    error_message: Mapped[str | None] = mapped_column(UnicodeText)
    created_at: Mapped[datetime] = mapped_column(DateTime, default=utcnow, nullable=False)

    company: Mapped[Company | None] = relationship(back_populates="job_offers")
    analysis: Mapped["CompanyPillarAnalysis | None"] = relationship(
        back_populates="job_offer", uselist=False, cascade="all, delete-orphan"
    )
    ecosystem: Mapped[list["CompanyEcosystem"]] = relationship(
        back_populates="job_offer", cascade="all, delete-orphan"
    )
    entities: Mapped[list["NlpEntity"]] = relationship(
        back_populates="job_offer", cascade="all, delete-orphan"
    )


class CompanyPillarAnalysis(Base):
    __tablename__ = "company_pillar_analyses"

    id: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    job_offer_id: Mapped[int] = mapped_column(ForeignKey("job_offers.id"), unique=True, nullable=False)
    culture_values_json: Mapped[str | None] = mapped_column(UnicodeText)
    work_environment_json: Mapped[str | None] = mapped_column(UnicodeText)
    training_dev_json: Mapped[str | None] = mapped_column(UnicodeText)
    client_experience_json: Mapped[str | None] = mapped_column(UnicodeText)
    innovation_growth_json: Mapped[str | None] = mapped_column(UnicodeText)
    long_form_dossier_md: Mapped[str | None] = mapped_column(UnicodeText)
    model_used: Mapped[str | None] = mapped_column(String(100))
    created_at: Mapped[datetime] = mapped_column(DateTime, default=utcnow, nullable=False)

    job_offer: Mapped[JobOffer] = relationship(back_populates="analysis")


class CompanyEcosystem(Base):
    __tablename__ = "company_ecosystems"

    id: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    company_id: Mapped[int | None] = mapped_column(ForeignKey("companies.id"), index=True)
    job_offer_id: Mapped[int] = mapped_column(ForeignKey("job_offers.id"), index=True, nullable=False)
    entity_name: Mapped[str] = mapped_column(String(255), index=True, nullable=False)
    # PARTNER / COMPETITOR / VENDOR / CLIENT_DOMAIN
    relation_type: Mapped[str] = mapped_column(String(20), nullable=False)
    # EXPLICIT_NLP / EXPLICIT_LLM / INFERRED_LLM
    source_type: Mapped[str] = mapped_column(String(20), nullable=False)
    confidence: Mapped[float | None] = mapped_column(Float)
    context_notes: Mapped[str | None] = mapped_column(UnicodeText)

    job_offer: Mapped[JobOffer] = relationship(back_populates="ecosystem")


class NlpEntity(Base):
    __tablename__ = "nlp_entities"

    id: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    job_offer_id: Mapped[int] = mapped_column(ForeignKey("job_offers.id"), index=True, nullable=False)
    text: Mapped[str] = mapped_column(String(500), nullable=False)
    # ORG / MISC / LOC from the NER model, TECH / METHOD / SOFT_SKILL from keyphrase tagging
    label: Mapped[str] = mapped_column(String(32), nullable=False)
    score: Mapped[float | None] = mapped_column(Float)

    job_offer: Mapped[JobOffer] = relationship(back_populates="entities")
