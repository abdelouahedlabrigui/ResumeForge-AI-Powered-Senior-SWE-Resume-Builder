from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware
import os

from .routes.jobs_search import router as jobs_search_router

def get_app() -> FastAPI:
    """
    Create and configure a FastAPI application instance.
    """
    app = FastAPI(
        title="Project Skill Extraction API",
        description="Upload project READMEs, extract skills & experiences, and query them.",
        version="0.1.0",
        # You can add any global settings here (e.g., docs_url, redoc_url)
    )

    # CORS settings – adjust origins as needed for your frontend
    app.add_middleware(
        CORSMiddleware,
        allow_origins=os.getenv("CORS_ALLOW_ORIGINS", "*").split(","),
        allow_credentials=True,
        allow_methods=["*"],
        allow_headers=["*"],
    )

    # Include the API router with a common prefix
    app.include_router(jobs_search_router)
    

    return app

# Instantiate the app that will be used by ASGI servers (uvicorn, hypercorn, etc.)
app = get_app()