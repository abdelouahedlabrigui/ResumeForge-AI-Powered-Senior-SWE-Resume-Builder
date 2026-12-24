"""Async client for the local Ollama gateway (cloud model via `ollama signin`)."""
import asyncio
import copy
import json
import logging
import random
import re

import httpx
from pydantic import ValidationError

from app.core.config import Settings, get_settings
from app.schemas.llm import CompanyAwarenessOutput, PILLAR_COLUMNS
from app.services import prompts

logger = logging.getLogger(__name__)


class OllamaError(RuntimeError):
    pass


class _Retryable(Exception):
    def __init__(self, message: str, retry_after: float | None = None):
        super().__init__(message)
        self.retry_after = retry_after


def inline_refs(schema: dict) -> dict:
    """Resolve local $ref/$defs so the JSON schema is self-contained (friendlier to constrained decoding)."""
    defs = schema.get("$defs", {})

    def resolve(node):
        if isinstance(node, dict):
            if "$ref" in node:
                name = node["$ref"].split("/")[-1]
                merged = {**copy.deepcopy(defs[name]), **{k: v for k, v in node.items() if k != "$ref"}}
                return resolve(merged)
            return {k: resolve(v) for k, v in node.items() if k != "$defs"}
        if isinstance(node, list):
            return [resolve(v) for v in node]
        return node

    return resolve(schema)


_FENCE_RE = re.compile(r"^```(?:json)?\s*|\s*```$", re.IGNORECASE)
_RELATION_ALIASES = {"SUPPLIER": "VENDOR", "TOOL": "VENDOR", "PLATFORM": "VENDOR"}
_RELATION_TYPES = {"PARTNER", "COMPETITOR", "VENDOR", "CLIENT_DOMAIN"}


def _strip_fences(text: str) -> str:
    return _FENCE_RE.sub("", text.strip()).strip()


def _default_pillar() -> dict:
    return {
        "summary": "The posting does not provide enough evidence to assess this pillar.",
        "signals": [],
        "strength_score": 1,
        "red_flags_or_gaps": ["Insufficient evidence in the posting."],
    }


def _normalize_awareness_payload(payload: object, company_hint: str | None) -> object:
    """Repair safe shape variations emitted by models despite the JSON schema."""
    if not isinstance(payload, dict):
        return payload

    normalized = dict(payload)
    normalized.setdefault("company_name", company_hint or "Unknown")
    normalized.setdefault("industry", "Unknown")

    for field in PILLAR_COLUMNS:
        value = normalized.get(field)
        if not isinstance(value, dict):
            normalized[field] = _default_pillar()
            continue
        pillar = _default_pillar()
        pillar.update(value)
        normalized[field] = pillar

    ecosystem = normalized.get("ecosystem")
    if not isinstance(ecosystem, list):
        normalized["ecosystem"] = []
    else:
        repaired = []
        for entity in ecosystem:
            if not isinstance(entity, dict):
                continue
            item = dict(entity)
            if "name" not in item and isinstance(item.get("entity"), str):
                item["name"] = item["entity"]
            if "context_notes" not in item and isinstance(item.get("context"), str):
                item["context_notes"] = item["context"]
            relation_type = item.get("relation_type")
            if isinstance(relation_type, str):
                relation_type = relation_type.upper()
                item["relation_type"] = _RELATION_ALIASES.get(relation_type, relation_type)
            if item.get("relation_type") not in _RELATION_TYPES:
                continue
            repaired.append(item)
        normalized["ecosystem"] = repaired

    return normalized


class OllamaClient:
    def __init__(self, settings: Settings | None = None):
        self.settings = settings or get_settings()
        self._client = httpx.AsyncClient(
            base_url=self.settings.ollama_base_url,
            timeout=None,
        )

    async def aclose(self) -> None:
        await self._client.aclose()

    async def ping(self) -> bool:
        try:
            r = await self._client.get("/api/tags", timeout=None)
            return r.status_code == 200
        except httpx.HTTPError:
            return False

    async def _chat(self, messages: list[dict], *, fmt: dict | None = None, temperature: float = 0.2) -> str:
        payload: dict = {
            "model": self.settings.ollama_model,
            "messages": messages,
            "stream": False,
            "options": {"temperature": temperature},
        }
        if fmt is not None:
            payload["format"] = fmt

        max_retries = self.settings.ollama_max_retries
        delay = 1.0
        last: Exception | None = None
        for attempt in range(max_retries + 1):
            try:
                resp = await self._client.post("/api/chat", json=payload)
                if resp.status_code == 429 or resp.status_code >= 500:
                    ra = resp.headers.get("Retry-After")
                    raise _Retryable(
                        f"HTTP {resp.status_code}: {resp.text[:300]}",
                        float(ra) if ra and ra.replace(".", "", 1).isdigit() else None,
                    )
                if resp.status_code >= 400:
                    raise OllamaError(f"Ollama returned HTTP {resp.status_code}: {resp.text[:500]}")
                content = (resp.json().get("message") or {}).get("content", "")
                return content
            except (httpx.TransportError, _Retryable) as exc:
                last = exc
                if attempt == max_retries:
                    break
                wait = getattr(exc, "retry_after", None) or min(delay, 30.0)
                wait += random.uniform(0, 0.5)
                logger.warning("Ollama call failed (%s); retry %d/%d in %.1fs", exc, attempt + 1, max_retries, wait)
                await asyncio.sleep(wait)
                delay *= 2
        raise OllamaError(f"Ollama unreachable/failing after {max_retries + 1} attempts: {last!r}")

    async def extract_awareness(
        self, markdown: str, seed_orgs: list[str], company_hint: str | None
    ) -> CompanyAwarenessOutput:
        """Pass A: strict structured JSON across the 5 pillars + ecosystem."""
        schema = inline_refs(CompanyAwarenessOutput.model_json_schema())
        messages = [
            {"role": "system", "content": prompts.PASS_A_SYSTEM},
            {"role": "user", "content": prompts.pass_a_user(markdown, seed_orgs, company_hint)},
        ]
        last_error = ""
        for _ in range(3):
            content = await self._chat(messages, fmt=schema, temperature=0.2)
            try:
                payload = json.loads(_strip_fences(content))
                payload = _normalize_awareness_payload(payload, company_hint)
                return CompanyAwarenessOutput.model_validate(payload)
            except (ValidationError, json.JSONDecodeError) as exc:
                last_error = str(exc)[:1500]
                logger.warning("Pass A output failed validation: %s", last_error)
                messages += [
                    {"role": "assistant", "content": content},
                    {
                        "role": "user",
                        "content": "Your JSON did not validate against the schema:\n"
                        f"{last_error}\nReturn the corrected JSON only.",
                    },
                ]
        raise OllamaError(f"Pass A returned invalid JSON after retries: {last_error}")

    async def generate_dossier(
        self, markdown: str, awareness: CompanyAwarenessOutput, seed_orgs: list[str]
    ) -> str:
        """Pass B: expansive Markdown prep dossier (plain text, no JSON constraint)."""
        messages = [
            {"role": "system", "content": prompts.PASS_B_SYSTEM},
            {
                "role": "user",
                "content": prompts.pass_b_user(markdown, awareness.model_dump_json(indent=2), seed_orgs),
            },
        ]
        text = (await self._chat(messages, temperature=0.6)).strip()
        if not text:
            raise OllamaError("Pass B returned an empty dossier")
        return text


_client: OllamaClient | None = None


def get_ollama_client() -> OllamaClient:
    global _client
    if _client is None:
        _client = OllamaClient()
    return _client


async def close_ollama_client() -> None:
    global _client
    if _client is not None:
        await _client.aclose()
        _client = None
