import os
import tempfile

# Must be set before the app is imported (engine is built at import time).
_db = os.path.join(tempfile.mkdtemp(), "test.db")
os.environ["SQLSERVER_DSN"] = f"sqlite:///{_db}"
os.environ["NER_ENABLED"] = "false"
os.environ["AUTO_CREATE_TABLES"] = "true"
os.environ["OLLAMA_MAX_RETRIES"] = "1"

import pytest  # noqa: E402
from fastapi.testclient import TestClient  # noqa: E402

from app.schemas.llm import CompanyAwarenessOutput  # noqa: E402


def _pillar(score: int, tag: str) -> dict:
    return {"summary": f"{tag} summary", "signals": [f"{tag} signal"], "strength_score": score, "red_flags_or_gaps": [f"{tag} gap"]}


def awareness(company: str = "Acme Systems", score: int = 4) -> CompanyAwarenessOutput:
    return CompanyAwarenessOutput.model_validate(
        {
            "company_name": company,
            "industry": "Managed IT services",
            "culture_and_values": _pillar(score, "culture"),
            "work_environment": _pillar(score, "env"),
            "training_and_development": _pillar(2, "train"),
            "client_experience": _pillar(score, "client"),
            "innovation_and_growth": _pillar(score, "innov"),
            "ecosystem": [
                {"name": "Cisco", "relation_type": "PARTNER", "source_type": "EXPLICIT_LLM", "context_notes": "named in posting"},
                {"name": "Datacom", "relation_type": "COMPETITOR", "source_type": "INFERRED_LLM", "context_notes": "similar MSP"},
            ],
        }
    )


class FakeOllama:
    def __init__(self):
        self.calls = 0
        self.company = "Acme Systems"
        self.fail = False

    async def extract_awareness(self, markdown, seed_orgs, company_hint):
        self.calls += 1
        if self.fail:
            from app.services.ollama_service import OllamaError

            raise OllamaError("boom")
        return awareness(self.company)

    async def generate_dossier(self, markdown, aw, seed_orgs):
        return f"# Dossier\n\n## Snapshot\n{aw.company_name}"

    async def ping(self):
        return True


@pytest.fixture()
def fake_ollama(monkeypatch):
    fake = FakeOllama()
    monkeypatch.setattr("app.services.pipeline.get_ollama_client", lambda: fake)
    monkeypatch.setattr("app.main.get_ollama_client", lambda: fake)
    return fake


@pytest.fixture()
def client(fake_ollama):
    from app.main import app

    with TestClient(app) as c:
        yield c
