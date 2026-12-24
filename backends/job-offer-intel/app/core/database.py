"""SQLAlchemy 2.0 engine + session factory."""
from collections.abc import Iterator

from sqlalchemy import create_engine
from sqlalchemy.engine import Engine
from sqlalchemy.orm import Session, sessionmaker

from app.core.config import get_settings


def build_engine(dsn: str) -> Engine:
    kwargs: dict = {}
    if dsn.startswith("mssql"):
        kwargs.update(
            pool_recycle=1800,
            pool_pre_ping=True,
            pool_use_lifo=True,
            fast_executemany=True,
        )
    elif dsn.startswith("sqlite"):
        kwargs["connect_args"] = {"check_same_thread": False}
    return create_engine(dsn, **kwargs)


engine = build_engine(get_settings().sqlserver_dsn)
SessionLocal = sessionmaker(bind=engine, autoflush=False, expire_on_commit=False)


def get_db() -> Iterator[Session]:
    db = SessionLocal()
    try:
        yield db
    finally:
        db.close()
