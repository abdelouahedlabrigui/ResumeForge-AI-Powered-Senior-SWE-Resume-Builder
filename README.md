# ResumeForge

ResumeForge is a job-search and career intelligence platform composed of an
ASP.NET Core application, a React frontend, and several FastAPI services. It
supports candidate profile and resume management, job discovery, job-offer
analysis, project/skills extraction, and candidate-to-job matching.

## Projects

| Project | Location | Purpose | Default port |
| --- | --- | --- | ---: |
| **JobDeconstructor** | [`JobDeconstructor/`](JobDeconstructor/) | ASP.NET Core MVC application for profiles, resumes, job offers, analysis, matching, and PDF export | `5000`/`5001` |
| **Ledger** | [`portfolio-app/`](portfolio-app/) | React/Vite dashboard for project feeds, job search, offer intelligence, and company profiles | `5173` |
| **Jobs Posting API** | [`backends/jobs_posting/`](backends/jobs_posting/) | Searches Google Jobs through SerpApi and stores searchable job postings | `8100` |
| **Skills and Experiences API** | [`backends/skills_experiences/`](backends/skills_experiences/) | Ingests project READMEs and extracts structured projects, skills, experiences, and outcomes with Ollama | `8200` |
| **Job Offer Intelligence API** | [`backends/job-offer-intel/`](backends/job-offer-intel/) | Analyzes job offers, companies, ecosystems, and long-form dossiers with NLP and Ollama | `8300` |

Each project has its own README with project-specific configuration,
endpoints, and examples.

## Architecture

```text
                         +------------------+
                         |  Ledger frontend |
                         |  React + Vite    |
                         +--------+---------+
                                  |
                 +----------------+----------------+
                 |                |                |
        +--------v--------+ +-----v------+ +-------v--------+
        | Jobs Posting API| | Skills API | | Offer Intel API|
        |     :8100       | |   :8200    | |     :8300      |
        +--------+--------+ +-----+------+ +-------+--------+
                 |                |                |
                 +----------------+----------------+
                                  |
                         +--------v---------+
                         |  SQL Server and  |
                         |  Ollama services |
                         +------------------+

        +-----------------------------------------------+
        | JobDeconstructor ASP.NET Core MVC application |
        | profiles, resumes, matching, and PDF export   |
        +-----------------------------------------------+
```

## Technology

- **Web application:** .NET 10, ASP.NET Core MVC, Entity Framework Core,
  SQL Server, iTextSharp, Markdig
- **Frontend:** React, TypeScript, Vite, Tailwind CSS, React Router
- **APIs:** Python 3.10+, FastAPI, SQLAlchemy, Pydantic, Uvicorn
- **AI:** Ollama for local/cloud-compatible model workflows and Groq for
  cloud-based resume and matching feedback
- **Storage:** Microsoft SQL Server

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Python 3.10 or newer
- Node.js and npm
- A reachable SQL Server instance
- Microsoft ODBC Driver 17 for SQL Server
- Optional: [Ollama](https://ollama.com/) for AI features
- Optional: SerpApi credentials for the Jobs Posting API

Do not commit API keys, database passwords, or other credentials. Use
environment variables or local configuration files instead.

## Quick Start

### 1. Start the backend services

Create a virtual environment and install dependencies for each Python service:

```bash
cd backends/jobs_posting
python -m venv .venv
source .venv/bin/activate
pip install -r requirements.txt
uvicorn app.main:app --reload --host 0.0.0.0 --port 8100
```

Run the other APIs in separate terminals:

```bash
cd backends/skills_experiences
uvicorn app.main:app --reload --host 0.0.0.0 --port 8200
```

```bash
cd backends/job-offer-intel
uvicorn app.main:app --reload --host 0.0.0.0 --port 8300
```

Configure each service using its local README and `.env` file.

### 2. Start Ledger

```bash
cd portfolio-app
npm install
npm run dev
```

Open the Vite URL shown in the terminal, normally
`http://localhost:5173`.

### 3. Start JobDeconstructor

Configure `ConnectionStrings:DefaultConnection` and any optional LLM or
external API settings, then run:

```bash
cd JobDeconstructor
dotnet restore
dotnet run
```

The application applies Entity Framework Core migrations during startup. Its
launch profile determines the HTTPS and HTTP URLs.

## Service Documentation

- [JobDeconstructor README](JobDeconstructor/README.md)
- [Ledger README](portfolio-app/README.md)
- [Jobs Posting API README](backends/jobs_posting/README.md)
- [Skills and Experiences API README](backends/skills_experiences/README.md)
- [Job Offer Intelligence API README](backends/job-offer-intel/README.md)
- [Backend services overview](backends/README.md)

## Useful URLs

When the services are running, FastAPI exposes interactive documentation at:

- Jobs Posting API: <http://localhost:8100/docs>
- Skills and Experiences API: <http://localhost:8200/docs>
- Job Offer Intelligence API: <http://localhost:8300/docs>

The Ledger frontend provides the user-facing dashboard. JobDeconstructor
provides the MVC workflow for managing candidate data, resumes, job offers,
analysis, matching, and generated PDF documents.

## Repository Layout

```text
.
├── JobDeconstructor/              # ASP.NET Core MVC application
├── portfolio-app/                 # React/Vite Ledger frontend
├── backends/
│   ├── jobs_posting/              # Job search and persistence API
│   ├── skills_experiences/        # Project README ingestion API
│   └── job-offer-intel/           # Offer and company intelligence API
└── README.md
```
