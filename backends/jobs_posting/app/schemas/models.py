from pydantic import BaseModel

class JobSearchRequest(BaseModel):
    engine_name: str = "google_jobs"
    q: str
    location: str
    language: str = "en"
    country: str = "ma"

