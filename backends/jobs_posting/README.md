# Job Posting Search API

FastAPI service for searching job postings through SerpApi and storing them in
Microsoft SQL Server. Saved postings can be searched and filtered by title,
company, location, and description.

## Features

- Search Google Jobs through SerpApi.
- Save new postings while skipping existing `job_id` values.
- Store apply options associated with each posting.
- Search saved postings, including English-only postings.
- Return distinct titles, companies, and locations for filter controls.
- Automatic Swagger and ReDoc documentation.

## Tech stack

- Python 3.10+
- FastAPI and Uvicorn
- SQLAlchemy
- Microsoft SQL Server via `pyodbc`
- SerpApi
- Pydantic and `python-dotenv`

## Prerequisites

- Python 3.10 or newer
- A reachable SQL Server instance
- Microsoft ODBC Driver 17 for SQL Server
- A SerpApi API key with access to the Google Jobs engine

## Configuration

Set these environment variables before starting the service:

```dotenv
SERPAPI_KEY="your-serpapi-key"
DATABASE_URL="mssql+pyodbc://<user>:<password>@<host>:1433/<database>?driver=ODBC+Driver+17+for+SQL+Server"
CORS_ALLOW_ORIGINS="http://localhost:3000"
```

`CORS_ALLOW_ORIGINS` is optional and defaults to `*`. Use a comma-separated
list when more than one frontend origin is required.

The service creates the `jobs`, `apply_options`, `english_jobs`, and
`english_apply_options` tables when the application starts if they do not
already exist. Ensure the configured database user can create tables and
read/write data.

## Install and run

From this directory:

```bash
python -m venv .venv
source .venv/bin/activate
pip install -r requirements.txt
uvicorn app.main:app --reload --host 0.0.0.0 --port 8100
```

The service is available at:

- API: <http://localhost:8100>
- Swagger UI: <http://localhost:8100/docs>
- ReDoc: <http://localhost:8100/redoc>

## API endpoints

All job endpoints use the `/jobs` prefix.

| Method | Path | Description |
| --- | --- | --- |
| `GET` | `/jobs/all` | Return all saved jobs |
| `GET` | `/jobs/search-jobs` | Search saved jobs by `title`, `company_name`, and/or `location` |
| `GET` | `/jobs/search-english-jobs` | Search English jobs by `title`, `company_name`, `location`, and/or `description` |
| `GET` | `/jobs/filters/distinct` | Return distinct titles, companies, and locations |
| `GET` | `/jobs/filters/distinct-by-column?column_name=title` | Return distinct values for `title`, `company_name`, or `location` |
| `POST` | `/jobs/search-and-save` | Fetch jobs from SerpApi and save new postings |
| `POST` | `/jobs/search-and-save-english` | Fetch English jobs from SerpApi and save new postings |

## Examples

Search saved jobs:

```bash
curl "http://localhost:8100/jobs/search-jobs?title=software%20engineer&location=Casablanca"
```

Search English jobs:

```bash
curl "http://localhost:8100/jobs/search-english-jobs?company_name=Microsoft&description=python"
```

List filter values:

```bash
curl "http://localhost:8100/jobs/filters/distinct"
curl "http://localhost:8100/jobs/filters/distinct-by-column?column_name=location"
```

Fetch and save jobs:

```bash
curl -X POST "http://localhost:8100/jobs/search-and-save" \
  -H "Content-Type: application/json" \
  -d '{
    "q": "senior software engineer",
    "location": "Casablanca",
    "language": "en",
    "country": "ma",
    "engine_name": "google_jobs"
  }'
```

The English endpoint accepts the same payload and always uses `language: "en"`:

```bash
curl -X POST "http://localhost:8100/jobs/search-and-save-english" \
  -H "Content-Type: application/json" \
  -d '{
    "q": "backend engineer",
    "location": "Morocco",
    "country": "ma"
  }'
```

Successful save responses have this shape:

```json
{
  "status": "success",
  "fetched": 10,
  "new_saved": 8
}
```

Saved-job search responses have this shape:

```json
{
  "status": "success",
  "total_results": 1,
  "jobs": [
    {
      "id": 1,
      "job_id": "serpapi-job-id",
      "title": "Senior Software Engineer",
      "company_name": "Example Inc.",
      "location": "Casablanca",
      "via": "Example Inc.",
      "share_link": "https://...",
      "thumbnail": "https://...",
      "schedule_type": "Full-time",
      "source_link": "https://...",
      "description": "Job description",
      "apply_options": [
        {
          "title": "Apply on company site",
          "link": "https://..."
        }
      ]
    }
  ]
}
```

## Database model

- `jobs`: general saved job postings.
- `apply_options`: application links for `jobs`.
- `english_jobs`: English-only saved job postings.
- `english_apply_options`: application links for `english_jobs`.

`job_id` is used by the save endpoints to avoid inserting duplicate results.

## Project structure

```text
jobs_posting/
├── app/
│   ├── database/db.py          # SQLAlchemy models and database sessions
│   ├── routes/jobs_search.py   # HTTP endpoints
│   ├── schemas/models.py       # Request models
│   ├── services/jobs.py        # SerpApi integration
│   └── main.py                 # FastAPI application
├── requirements.txt
└── README.md
```
