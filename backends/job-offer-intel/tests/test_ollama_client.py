import asyncio
import json

import httpx
import pytest

from app.core.config import Settings
from app.services import ollama_service
from app.services.ollama_service import OllamaClient, OllamaError
from tests.conftest import awareness


def make_client(handler) -> OllamaClient:
    c = OllamaClient(Settings(ollama_max_retries=2))
    c._client = httpx.AsyncClient(base_url="http://test", transport=httpx.MockTransport(handler))
    return c


@pytest.fixture(autouse=True)
def no_sleep(monkeypatch):
    async def fast(_):
        return None

    monkeypatch.setattr(ollama_service.asyncio, "sleep", fast)


def test_retries_on_429_and_5xx_then_succeeds():
    seen = []

    def handler(request):
        seen.append(json.loads(request.content))
        if len(seen) == 1:
            return httpx.Response(429, text="slow down")
        if len(seen) == 2:
            return httpx.Response(503, text="busy")
        return httpx.Response(200, json={"message": {"content": awareness().model_dump_json()}})

    out = asyncio.run(make_client(handler).extract_awareness("md", ["Cisco"], None))
    assert out.company_name == "Acme Systems" and len(seen) == 3
    assert seen[0]["stream"] is False and seen[0]["model"] == "gpt-oss:120b-cloud"
    assert "$defs" not in json.dumps(seen[0]["format"])


def test_invalid_json_is_repaired_with_follow_up():
    calls = []

    def handler(request):
        calls.append(json.loads(request.content))
        content = "```json\n{\"company_name\": 1}\n```" if len(calls) == 1 else awareness().model_dump_json()
        return httpx.Response(200, json={"message": {"content": content}})

    out = asyncio.run(make_client(handler).extract_awareness("md", [], "Acme"))
    assert out.industry == "Managed IT services" and len(calls) == 2
    assert "did not validate" in calls[1]["messages"][-1]["content"]


def test_common_structured_output_shape_variations_are_normalized():
    def handler(request):
        return httpx.Response(
            200,
            json={
                "message": {
                    "content": json.dumps(
                        {
                            "company_name": "Acme Systems",
                            "industry": "Managed IT services",
                            "culture_and_values": [],
                            "work_environment": {},
                            "ecosystem": [
                                {
                                    "entity": "Cisco",
                                    "relation_type": "SUPPLIER",
                                    "source_type": "EXPLICIT_LLM",
                                    "context_notes": "named in posting",
                                },
                                {"name": "Unclassified", "source_type": "INFERRED_LLM"},
                            ],
                        }
                    )
                }
            },
        )

    out = asyncio.run(make_client(handler).extract_awareness("md", [], None))
    assert out.culture_and_values.strength_score == 1
    assert out.work_environment.red_flags_or_gaps == ["Insufficient evidence in the posting."]
    assert out.ecosystem[0].name == "Cisco"
    assert out.ecosystem[0].relation_type == "VENDOR"
    assert len(out.ecosystem) == 1


def test_client_error_is_not_retried_and_exhaustion_raises():
    n = {"c": 0}

    def bad_request(request):
        n["c"] += 1
        return httpx.Response(400, text="nope")

    with pytest.raises(OllamaError):
        asyncio.run(make_client(bad_request).generate_dossier("md", awareness(), []))
    assert n["c"] == 1

    with pytest.raises(OllamaError, match="3 attempts"):
        asyncio.run(make_client(lambda r: httpx.Response(500, text="x")).generate_dossier("md", awareness(), []))
