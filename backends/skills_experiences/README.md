# Project Skills and Experiences API

A FastAPI service that ingests project README files, uses a local Ollama model to extract structured project details, and stores those details in Microsoft SQL Server.

## Features

- Upload a Markdown or README file for AI extraction.
- Store projects, source Markdown, skills, experiences, and outcomes.
- Search experiences by keyword or associated skill.
- Aggregate skill usage across projects.
- List projects and retrieve project details by ID.

## Tech Stack

- Python and FastAPI
- Pydantic
- SQLAlchemy
- Microsoft SQL Server with `pyodbc`
- Ollama-compatible chat API

## API Routes

| Method | Path | Description |
| --- | --- | --- |
| `POST` | `/api/ingest` | Upload one README file and persist extracted data |
| `GET` | `/api/search/experiences` | Search experiences by `keyword` and/or `skill` |
| `GET` | `/api/metrics/skills` | Return skill usage counts |
| `GET` | `/api/projects` | List all projects |
| `GET` | `/api/projects/{project_id}` | Get one project |
| `GET` | `/docs` | Open the Swagger UI |
| `GET` | `/redoc` | Open the ReDoc UI |

## Requirements

- Python 3.10 or newer
- Microsoft SQL Server
- Microsoft ODBC Driver 17 for SQL Server
- Ollama running at `http://localhost:11434`
- An Ollama model that is available locally

## Configuration

Create a `.env` file in the service directory:

```dotenv
DATABASE_URL="mssql+pyodbc://<user>:<password>@<host>:1433/<database>?driver=ODBC+Driver+17+for+SQL+Server"
CORS_ALLOW_ORIGINS="http://localhost:3000"
```

`CORS_ALLOW_ORIGINS` is optional and defaults to `*`.

The ingestion service currently uses `gemma4:31b-cloud` as its default Ollama model. Update the `model` argument in `app/services/ollama_service.py` if another model should be used.

## Install

From this directory:

```bash
python -m venv .venv
source .venv/bin/activate
pip install fastapi uvicorn sqlalchemy pyodbc python-dotenv httpx pydantic
```

Ensure the SQL Server database is reachable and that the configured user can create tables and insert records.

## Run

Start the API with:

```bash
uvicorn app.main:app --reload --host 0.0.0.0 --port 8200
```

The service will then be available at:

- API: `http://localhost:8200`
- Swagger: `http://localhost:8200/docs`
- ReDoc: `http://localhost:8200/redoc`

## Ingest a README

```bash
curl -X POST \
  "http://localhost:8200/api/ingest" \
  -F "file=@README.md"
```

Example response:

```json
{
  "processed_files": 1,
  "message": "Ingestion completed successfully"
}
```

Re-ingesting a file with the same filename updates the existing project and Markdown record instead of creating duplicate database rows.

## Query Examples

Search experiences by text:

```bash
curl "http://localhost:8200/api/search/experiences?keyword=API"
```

Search experiences by skill:

```bash
curl "http://localhost:8200/api/search/experiences?skill=FastAPI"
```

Combine keyword and skill filters:

```bash
curl "http://localhost:8200/api/search/experiences?keyword=performance&skill=Python"
```

Get skill usage metrics:

```bash
curl "http://localhost:8200/api/metrics/skills"
```

List or retrieve projects:

```bash
curl "http://localhost:8200/api/projects"
curl "http://localhost:8200/api/projects/1002"
```
