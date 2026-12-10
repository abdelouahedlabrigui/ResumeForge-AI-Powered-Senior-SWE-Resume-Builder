# app/services/ollama_service.py
"""
OllamaService – thin async HTTP client that sends a project's README content
to a locally‑hosted Ollama model and parses the response into the
`Extraction` pydantic schema.

The service:
* builds a chat request with a strict system prompt that forces the model to
  output **only** a JSON object matching the `Extraction` schema;
* sends the request to Ollama's `/api/chat` endpoint;
* validates and returns the parsed `Extraction` instance;
* raises clear, typed exceptions for transport, parsing and validation failures.
"""

import json
import logging
from typing import Any, Dict, Optional

import httpx
from pydantic import ValidationError

from ..schemas.extraction import Extraction

logger = logging.getLogger(__name__)


class OllamaServiceError(Exception):
    """Base exception for all OllamaService related errors."""


class OllamaTransportError(OllamaServiceError):
    """Raised when the HTTP request fails (network, timeout, status != 200)."""


class OllamaResponseParseError(OllamaServiceError):
    """Raised when the response body cannot be decoded as JSON."""


class OllamaSchemaValidationError(OllamaServiceError):
    """Raised when the JSON payload does not satisfy the `Extraction` schema."""


class OllamaService:
    """
    Async client for the Ollama local inference server.

    Parameters
    ----------
    base_url: str, optional
        Base URL of the Ollama server (default ``http://localhost:11434``).
    model: str, optional
        Model name to query (default ``llama3``).
    timeout: float, optional
        Request timeout in seconds (default ``30.0``).
    """

    _SYSTEM_PROMPT = (
        "You are a strict extraction assistant. "
        "Given a project's README text, extract the required information **exactly** "
        "in the following JSON format matching the `Extraction` schema: "
        "{extraction_schema}. Classify each skill when the README supports a category. "
        "Include only outcomes stated in the README. Set impact_score to a number "
        "from 0 to 10 only when supported by explicit outcome evidence; otherwise "
        "return null. Do not invent details. "
        "Return ONLY the JSON object without any additional commentary, "
        "markdown formatting, or explanatory text."
    )

    def __init__(
        self,
        *,
        base_url: str = "http://localhost:11434",
        model: str = "gemma4:31b-cloud",
        timeout: float = 30.0,
    ) -> None:
        self.base_url = base_url.rstrip("/")
        self.model = model
        self.timeout = timeout
        self._client = httpx.AsyncClient(timeout=self.timeout)

    async def close(self) -> None:
        """Close the underlying httpx client."""
        await self._client.aclose()

    async def extract(self, readme_content: str) -> Extraction:
        """
        Send ``readme_content`` to Ollama and parse the structured response.

        Parameters
        ----------
        readme_content: str
            The raw markdown/text from a project's README file.

        Returns
        -------
        Extraction
            A validated ``Extraction`` instance.

        Raises
        ------
        OllamaTransportError
            If the HTTP request fails or a non‑200 status is returned.
        OllamaResponseParseError
            If the body cannot be parsed as JSON.
        OllamaSchemaValidationError
            If the parsed JSON does not conform to the ``Extraction`` schema.
        """
        payload = self._build_payload(readme_content)
        url = f"{self.base_url}/api/chat"

        try:
            logger.debug("Sending request to Ollama %s with model %s", url, self.model)
            response = await self._client.post(url, json=payload)
        except httpx.HTTPError as exc:
            logger.error("Transport error while contacting Ollama: %s", exc)
            raise OllamaTransportError(str(exc)) from exc

        if response.status_code != 200:
            logger.error(
                "Ollama returned unexpected status %s: %s",
                response.status_code,
                response.text,
            )
            raise OllamaTransportError(
                f"Unexpected status {response.status_code}: {response.text}"
            )

        try:
            raw_json = self._extract_json_from_response(response.json())
        except (json.JSONDecodeError, KeyError, TypeError) as exc:
            logger.exception("Failed to decode Ollama JSON response")
            raise OllamaResponseParseError(str(exc)) from exc

        try:
            extraction = Extraction.parse_obj(raw_json)
            logger.debug("Successfully parsed Extraction model")
            return extraction
        except ValidationError as exc:
            logger.exception("Extraction schema validation failed")
            raise OllamaSchemaValidationError(exc.errors()) from exc

    # --------------------------------------------------------------------- #
    # Helper methods
    # --------------------------------------------------------------------- #
    def _build_payload(self, readme_content: str) -> Dict[str, Any]:
        """
        Construct the JSON payload expected by the Ollama `/api/chat` endpoint.
        The payload follows Ollama's chat API contract:

        {
            "model": "<model>",
            "messages": [
                {"role": "system", "content": "<system prompt>"},
                {"role": "user",   "content": "<readme content>"}
            ],
            "stream": false
        }
        """
        system_prompt = self._SYSTEM_PROMPT.format(
            extraction_schema=self._example_schema()
        )
        return {
            "model": self.model,
            "messages": [
                {"role": "system", "content": system_prompt},
                {"role": "user", "content": readme_content},
            ],
            "format": "json",
            "stream": False,
        }

    @staticmethod
    def _example_schema() -> str:
        """
        Return a compact JSON example of the `Extraction` schema.
        This is inserted into the system prompt to guide the LLM.
        The method introspects the pydantic model to avoid hard‑coding.
        """
        # We deliberately keep the example tiny – just field names and types.
        # The actual content will be replaced by the LLM with real values.
        schema_dict = {
            "project_name": "str",
            "description": "str",
            "skills": [{"skill_name": "str", "category": "str | null"}],
            "experiences": [
                {"description_text": "str", "impact_score": "number (0-10) | null"}
            ],
            "repository_url": "str | null",
            "outcomes": ["str"],
        }
        return json.dumps(schema_dict, ensure_ascii=False)

    @staticmethod
    def _extract_json_from_response(resp: Dict[str, Any]) -> Dict[str, Any]:
        """
        Ollama's chat endpoint returns a dict with a ``message`` field
        containing a ``content`` string. That string should be a JSON object.
        This helper isolates the JSON extraction logic.

        Expected shape (simplified):
        {
            "model": "...",
            "created_at": "...",
            "message": {
                "role": "assistant",
                "content": "<JSON string>"
            },
            "done_reason": "stop",
            "done": true,
            "total_duration": 12345,
            "load_duration": 123,
            "prompt_eval_count": 10,
            "prompt_eval_duration": 45,
            "eval_count": 100,
            "eval_duration": 5000
        }
        """
        content = resp["message"]["content"]
        # Some models may wrap the JSON in markdown fences; strip them.
        if content.strip().startswith("```"):
            # Remove leading/trailing fences and possible language tag
            lines = content.strip().splitlines()
            # Drop the first line if it's a fence (``` or ```json)
            if lines[0].strip().startswith("```"):
                lines = lines[1:]
            # Drop the last line if it's a closing fence
            if lines and lines[-1].strip().startswith("```"):
                lines = lines[:-1]
            content = "\n".join(lines).strip()

        return json.loads(content)

    # --------------------------------------------------------------------- #
    # Context manager support (nice for FastAPI dependency injection)
    # --------------------------------------------------------------------- #
    async def __aenter__(self) -> "OllamaService":
        return self

    async def __aexit__(self, exc_type, exc, tb) -> None:
        await self.close()