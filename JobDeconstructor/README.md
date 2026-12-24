# JobDeconstructor

JobDeconstructor is an ASP.NET Core MVC application for building a candidate profile, managing job offers, analyzing job requirements with a local or cloud LLM, and calculating candidate-to-job match scores. It also supports resume editing, LLM feedback, PDF preview/download, and integration with external job-search and project APIs.

## Features

- **Profile management:** create and edit candidate profiles, work experience, education, skills, certifications, languages, interests, and desired positions.
- **Resume builder:** generate a structured resume and preview or download it as a PDF.
- **Job offers:** create, edit, translate, search, and store job descriptions.
- **Job postings:** save structured company, role, requirement, and metadata sections, then view or download them as Markdown.
- **Job analysis:** extract required skills, tools, education, experience, and certifications from a job description.
- **Candidate matching:** compare a profile with a job and save match scores and detailed requirement results.
- **LLM assessments:** use Ollama for local analysis or Groq for cloud-based assessment and feedback.
- **Project matching:** load projects from an external API and include selected project skills in match scoring.

## Technology

- .NET 10 / ASP.NET Core MVC
- Entity Framework Core 10
- SQL Server
- Ollama HTTP API
- Groq-compatible HTTP API
- iTextSharp for PDF generation
- Markdig and Westwind Markdown support

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server, reachable through a connection string
- Optional: [Ollama](https://ollama.com/) for local LLM features
- Optional: A Groq API key for Groq-backed resume or match feedback
- Optional: compatible job-search and projects HTTP services

## Configuration

The application reads configuration from `appsettings.json`, `appsettings.Development.json`, user secrets, environment variables, or command-line configuration.

### SQL Server

Set `ConnectionStrings:DefaultConnection`. The application applies EF Core migrations automatically when it starts.

Example environment variable:

```bash
export ConnectionStrings__DefaultConnection='Server=localhost,1433;Database=hiring_db;User Id=sa;Password=<password>;Encrypt=True;TrustServerCertificate=True'
```

### Ollama

Configure the Ollama server and model:

```bash
export LLMSettings__OllamaBaseUrl='http://localhost:11434'
export LLMSettings__OllamaModel='gemma4:31b-cloud'
```

The project UI also references models such as `qwen3:0.6b`, `gemma2:2b`, `llama3.2:1b`, and `gemma4:31b-cloud`. Make sure any model selected in the UI is installed in your Ollama instance.

For example:

```bash
ollama pull qwen3:0.6b
ollama pull qwen3:1.7b
```

### Groq

Set your Groq API key and model:

```bash
export LLMSettings__GroqApiKey='<your-groq-api-key>'
export LLMSettings__GroqModel='<your-groq-model>'
```

Do not commit API keys or database passwords. Rotate any credential that has already been committed.

### External APIs

```bash
export JobSearchApi__BaseUrl='http://127.0.0.1:8100/'
export ProjectsApi__BaseUrl='http://10.42.0.243:8200/'
```

The projects API is expected to expose `GET /api/projects`. Project and job API services are optional in some flows, but some pages and actions require them.

## Run Locally

Restore and build:

```bash
dotnet restore
dotnet build
```

Run the HTTP profile:

```bash
dotnet run --launch-profile http
```

The default development URL is `http://localhost:5160`. The HTTPS profile is also available:

```bash
dotnet run --launch-profile https
```

On startup, EF Core applies the migrations found in `Migrations/`.

## Screenshots

### Profile Dashboard

![Candidate profile dashboard](images/profile-dashboard.png)

Manage candidate experience, education, skills, certifications, languages, interests, and desired positions. Request AI feedback for selected resume sections against an optional target job.

### Job Offers

![Job offers](images/job-offers.png)

Manage saved job offers and launch analysis, match scoring, or deletion actions from the job-offer list.

### Create Job Offer

![Create a new job offer](images/new-job-offer.png)

Create a job offer manually, or use the structured job-posting workflow to capture frontmatter, company details, role information, requirements, benefits, and ecosystem details.

### Job Analysis

![Job analysis report](images/job-analysis-report.png)

Analyze a job description as a company persona, visualize requirement weights by category, and compare mandatory requirements with nice-to-have skills.

### Match Results

![Candidate-to-job match results](images/job-match-results.png)

View an overall candidate-to-job match score, category breakdown, requirement-level evidence, and an AI-generated assessment with targeted improvement suggestions.

## Main Routes

| Area | Route | Purpose |
|---|---|---|
| Home | `/` | Application entry page |
| Profiles | `/UserProfile/Index` | List candidate profiles |
| Profile dashboard | `/UserProfile/Dashboard?id=<profile-id>` | View a profile and its details |
| Profile projects | `/UserProfile/Projects?userProfileId=<profile-id>` | Browse and assign projects |
| Resumes | `/Resume/Index` | List resumes |
| Resume builder | `/Resume/Create?id=<resume-id>` | Create or edit a resume |
| Job offers | `/JobOffer/Index` | List job offers |
| Add a job | `/JobOffer/Create` | Create a job offer |
| Job search | `/JobOffer/Search` | Search the configured external job API |
| Job translation | `/JobOffer/Translate` | Translate and store a job description |
| Job postings | `/JobPostings/Index` | Search and manage structured job postings |
| Add a job posting | `/JobPostings/Create` | Create a structured Markdown-friendly job posting |
| Job posting details | `/JobPostings/Details/<id>` | View a saved posting as rendered Markdown |
| Download posting | `/JobPostings/DownloadMarkdown/<id>` | Download a saved posting as a Markdown file |
| Job analysis | `/JobAnalysis/Analyse/<job-id>` | Analyze a job description |
| Match profile | `/JobAnalysis/Match?jobId=<job-id>` | Match a profile against a job |
| Match results | `/JobAnalysis/MatchResults?jobId=<job-id>` | View match history for a job |

## Project Structure

```text
Controllers/       MVC request handlers
Models/            EF entities and view models
Services/          Ollama, Groq, scoring, PDF, and translation services
Views/             Razor UI views
Migrations/        EF Core database migrations
images/            Application screenshots used in this README
wwwroot/           Static CSS and JavaScript
```

## Database

The `AppDbContext` is registered with SQL Server and contains profile, resume, job offer, structured job posting, requirement, persona, and match entities. Migrations are applied automatically in `Program.cs`.

To create a migration after changing the EF model:

```bash
dotnet ef migrations add <MigrationName>
```

To apply migrations manually:

```bash
dotnet ef database update
```