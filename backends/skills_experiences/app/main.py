# app/main.py
import os

from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware

# Import the APIRouter that contains all endpoint definitions
from app.api.router import router as api_router
from app.api.projects import router as projects_router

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
    app.include_router(api_router, prefix="/api")
    app.include_router(projects_router)

    return app

# Instantiate the app that will be used by ASGI servers (uvicorn, hypercorn, etc.)
app = get_app()

# Optional: enable running via `python -m app.main`
# if __name__ == "__main__":
#     import uvicorn

#     uvicorn.run(
#         "app.main:app",
#         host=os.getenv("HOST", "0.0.0.0"),
#         port=int(os.getenv("PORT", 8000)),
#         reload=os.getenv("RELOAD", "true").lower() == "true",
#     )