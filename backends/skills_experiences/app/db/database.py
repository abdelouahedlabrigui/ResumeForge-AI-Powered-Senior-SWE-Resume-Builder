# app/db/database.py
import os
from datetime import datetime

from sqlalchemy import Column, DateTime, Integer, String, create_engine
from sqlalchemy.ext.declarative import declarative_base
from sqlalchemy.orm import sessionmaker
from dotenv import load_dotenv
load_dotenv("../.env")

# ----------------------------------------------------------------------
# Engine & Session
# ----------------------------------------------------------------------
# Expect a SQL Server connection string in the environment, e.g.:
#   DATABASE_URL="mssql+pyodbc://username:password@host:1433/database?driver=ODBC+Driver+17+for+SQL+Server"
DATABASE_URL = os.getenv("DATABASE_URL", "mssql+pyodbc://sa:rootROOT10.!@10.42.0.243:1433/resume_db?driver=ODBC+Driver+17+for+SQL+Server")
if not DATABASE_URL:
    raise RuntimeError("Environment variable DATABASE_URL must be set for SQL Server connection")

engine = create_engine(DATABASE_URL, pool_pre_ping=True, future=True)

SessionLocal = sessionmaker(autocommit=False, autoflush=False, bind=engine, future=True)

# ----------------------------------------------------------------------
# Declarative Base
# ----------------------------------------------------------------------
Base = declarative_base()


# ----------------------------------------------------------------------
# Demo table: resume metadata
# ----------------------------------------------------------------------
class ResumeMetadata(Base):
    """
    Simple table to track uploaded README files.
    """
    __tablename__ = "resume_metadata"

    id = Column(Integer, primary_key=True, index=True)
    filename = Column(String(255), nullable=False, unique=True, index=True)
    uploaded_at = Column(DateTime, default=datetime.utcnow, nullable=False)


# ----------------------------------------------------------------------
# Dependency helper for FastAPI routes
# ----------------------------------------------------------------------
def get_db():
    """
    FastAPI dependency that provides a thread‑local DB session
    and ensures it is closed after the request.
    """
    db = SessionLocal()
    try:
        yield db
    finally:
        db.close()

from .models import ProjectSkill, MarkdownFile, Project, Skill, Experience

# ----------------------------------------------------------------------
# Create tables (run on import – safe for demo, production may use Alembic)
# ----------------------------------------------------------------------
Base.metadata.create_all(bind=engine)