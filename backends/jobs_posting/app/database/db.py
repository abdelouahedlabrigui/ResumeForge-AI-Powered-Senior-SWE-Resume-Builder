import os
from sqlalchemy import Column, Integer, String, Text, ForeignKey, create_engine
from sqlalchemy.orm import declarative_base, relationship, sessionmaker


Base = declarative_base()

class JobModel(Base):
    __tablename__ = "jobs"

    # Internal surrogate key (safe for indexing)
    id = Column(Integer, primary_key=True, autoincrement=True)
    
    # Removed unique=True and index=True so SQL Server doesn't try to index it
    job_id = Column(Text) 
    
    title = Column(Text)
    company_name = Column(String(500))
    location = Column(String(255))
    via = Column(String(255))
    share_link = Column(Text)
    thumbnail = Column(Text)
    schedule_type = Column(String(100))
    source_link = Column(Text)
    description = Column(Text)

    apply_options = relationship("ApplyOptionModel", back_populates="job", cascade="all, delete-orphan")

class ApplyOptionModel(Base):
    __tablename__ = "apply_options"

    id = Column(Integer, primary_key=True, autoincrement=True)
    
    # Links to the integer surrogate primary key of the jobs table
    job_table_id = Column(Integer, ForeignKey("jobs.id")) 
    
    title = Column(String(255))
    link = Column(Text)

    job = relationship("JobModel", back_populates="apply_options")


class EnglishJobModel(Base):
    __tablename__ = "english_jobs"

    id = Column(Integer, primary_key=True, autoincrement=True)
    job_id = Column(Text)
    title = Column(Text)
    company_name = Column(String(500))
    location = Column(String(255))
    via = Column(String(255))
    share_link = Column(Text)
    thumbnail = Column(Text)
    schedule_type = Column(String(100))
    source_link = Column(Text)
    description = Column(Text)

    apply_options = relationship(
        "EnglishApplyOptionModel",
        back_populates="job",
        cascade="all, delete-orphan",
    )


class EnglishApplyOptionModel(Base):
    __tablename__ = "english_apply_options"

    id = Column(Integer, primary_key=True, autoincrement=True)
    job_table_id = Column(Integer, ForeignKey("english_jobs.id"))
    title = Column(String(255))
    link = Column(Text)

    job = relationship("EnglishJobModel", back_populates="apply_options")
    

# 1. Setup your SQL Server connection engine
DATABASE_URL = os.getenv("DATABASE_URL", "mssql+pyodbc://sa:rootROOT10.!@10.42.0.243:1433/resume_db?driver=ODBC+Driver+17+for+SQL+Server")
engine = create_engine(DATABASE_URL)
SessionLocal = sessionmaker(autocommit=False, autoflush=False, bind=engine)

# 2. ADD THIS LINE: This creates the tables in SQL Server if they don't already exist
Base.metadata.create_all(bind=engine)

def get_db():
    db = SessionLocal()
    try:
        yield db
    finally:
        db.close()