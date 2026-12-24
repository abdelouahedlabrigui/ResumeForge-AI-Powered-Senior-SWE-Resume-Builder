# Job Offer Intelligence & Company Awareness API

FastAPI backend implementing `company-jobs-hunting.md`: ingest Markdown job offers, run a local CPU NER/keyphrase pass,
then `gpt-oss:120b-cloud` (via local Ollama) for a 5-pillar structured analysis (Pass A) and a long-form dossier (Pass B),
persisted in SQL Server 2022.

## Run

```bash
python -m venv .venv && source .venv/bin/activate
pip install -r requirements.txt
cp .env.example .env            # adjust SQLSERVER_DSN
ollama signin                   # once, for the *-cloud model
uvicorn app.main:app --reload --port 8000
```

Docs: http://localhost:8000/docs. With `AUTO_CREATE_TABLES=true` tables are created on startup (create the `JobIntel`
database first). For migrations: `alembic revision --autogenerate -m "init" && alembic upgrade head`
(set `AUTO_CREATE_TABLES=false` afterwards).

## Try it

```bash
curl -F "file=@posting.md" -F "company_hint=Acme" localhost:8000/api/v1/offers/ingest   # 202 {job_offer_id, status}
curl localhost:8000/api/v1/offers/1                       # status, pillars, ecosystem, NLP entities
curl -OJ "localhost:8000/api/v1/offers/1/dossier?download=true"
```

## Endpoints

| Method | Path | Notes |
| --- | --- | --- |
| POST | `/api/v1/offers/ingest` | multipart `.md` + optional `company_hint` -> 202; 409 if duplicate hash |
| POST | `/api/v1/offers/ingest-raw` | `{title?, markdown, company_hint?}` -> 202 |
| GET | `/api/v1/offers` | filters: `company_id`, `company`, `status`, `date_from`, `date_to`, `pillar`+`min_score`, `limit`, `offset` |
| GET | `/api/v1/offers/{id}` | `?include_markdown=true` adds the raw text |
| GET | `/api/v1/offers/{id}/dossier` | `text/markdown`; `?download=true` attachment, `?format=json` |
| GET | `/api/v1/offers/{id}/ecosystem` | optional `relation_type`, `source_type` filters |
| POST | `/api/v1/offers/{id}/reprocess` | re-runs Ollama stages only (COMPLETED/FAILED offers) |
| GET | `/api/v1/companies` | companies with offer counts |
| GET | `/api/v1/companies/{id}/profile` | aggregated pillars + ecosystem across postings |
| GET | `/api/v1/companies/{id}/related` | companies sharing partners/competitors |
| GET | `/healthz`, `/readyz` | readiness checks SQL Server + Ollama (503 if either is down) |

## Notes

- Pipeline runs in-process via `BackgroundTasks`. Offers left `PENDING`/`NLP_DONE` by a restart are marked `FAILED`
  on startup; call `/reprocess` to retry. Run a single worker, or move to a real queue before scaling out.
- NER (`dslim/bert-base-NER`) is forced to CPU (`CUDA_VISIBLE_DEVICES=""`, 4 threads). If the model can't be loaded or
  `NER_ENABLED=false`, a heuristic ORG extractor is used instead. Person entities are discarded.
- Tests (`pytest`) use SQLite and a mocked Ollama; they need no GPU, torch, SQL Server or network.
