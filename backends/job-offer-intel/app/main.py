"""FastAPI entry point: lifespan, CORS, routers, /healthz, /readyz."""
import logging
from contextlib import asynccontextmanager

from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import JSONResponse
from sqlalchemy import select, text, update

from app.core.config import get_settings
from app.core.database import SessionLocal, engine
from app.models import Base, JobOffer, JobStatus
from app.routers import companies, offers
from app.services.ollama_service import close_ollama_client, get_ollama_client

logging.basicConfig(level=logging.INFO, format="%(asctime)s %(levelname)s %(name)s: %(message)s")
logger = logging.getLogger("app")


@asynccontextmanager
async def lifespan(app: FastAPI):
    settings = get_settings()
    if settings.auto_create_tables:
        Base.metadata.create_all(engine)
    # Background tasks are in-process: anything still PENDING/NLP_DONE was interrupted by a restart.
    with SessionLocal() as db:
        stale = db.scalars(
            select(JobOffer.id).where(JobOffer.status.in_([JobStatus.PENDING, JobStatus.NLP_DONE]))
        ).all()
        if stale:
            db.execute(
                update(JobOffer)
                .where(JobOffer.id.in_(stale))
                .values(status=JobStatus.FAILED, error_message="Interrupted by server restart; call POST /reprocess")
            )
            db.commit()
            logger.warning("Marked %d interrupted offers as FAILED", len(stale))
    yield
    await close_ollama_client()
    engine.dispose()


app = FastAPI(
    title="Job Offer Intelligence & Company Awareness API",
    version="1.0.0",
    description="Ingest Markdown job offers, run local NLP + gpt-oss:120b-cloud, and get a 5-pillar company analysis and dossier.",
    lifespan=lifespan,
)
app.add_middleware(
    CORSMiddleware,
    allow_origins=get_settings().cors_origins,
    allow_methods=["*"],
    allow_headers=["*"],
)
app.include_router(offers.router)
app.include_router(companies.router)


@app.get("/healthz", tags=["health"])
def healthz():
    return {"status": "ok"}


@app.get("/readyz", tags=["health"])
async def readyz():
    checks: dict[str, str] = {}
    try:
        with engine.connect() as conn:
            conn.execute(text("SELECT 1"))
        checks["database"] = "ok"
    except Exception as exc:  # noqa: BLE001
        checks["database"] = f"error: {type(exc).__name__}"
    checks["ollama"] = "ok" if await get_ollama_client().ping() else "unreachable"
    ready = all(v == "ok" for v in checks.values())
    return JSONResponse({"status": "ready" if ready else "not_ready", "checks": checks}, status_code=200 if ready else 503)
