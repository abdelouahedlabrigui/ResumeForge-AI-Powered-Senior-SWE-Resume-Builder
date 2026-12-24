import serpapi
import json
import os
from dotenv import load_dotenv
load_dotenv("../../.env")

class Jobs:
    def __init__(self, engine: str, q: str, location: str, language: str, country: str):
        self.q = q
        self.engine = engine
        self.location = location
        self.language = language
        self.country = country
        self.client = serpapi.Client(api_key=os.getenv("SERPAPI_KEY", ""))

    def search(self):
        results = self.client.search({
            "engine": f"{self.engine}",
            "q": f"{self.q}",
            "location": f"{self.location}",
            "google_domain": "google.com",
            "hl": f"{self.language}",
            "gl": f"{self.country}"
        })
        jobs_results = results["jobs_results"]

        return jobs_results