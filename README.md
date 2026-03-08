# ⚡ ResumeForge — AI-Powered Senior SWE Resume Builder

> ASP.NET Core MVC · SQL Server · Groq LLM · Ollama · iTextSharp PDF

---

## 🎯 Features

| Feature | Details |
|---|---|
| **Smart Input Forms** | Step-by-step wizard with dynamic sections (experience, skills, education, refs) |
| **Profile Photo Upload** | JPG/PNG upload with live preview, stored in `wwwroot/uploads` |
| **Groq Assessment** | LLaMA-70B scores Summary, Experience, Education, Skills (0–10 each) |
| **Ollama Iterative Critique** | Run repeated critique passes; each iteration builds on previous feedback |
| **Improvement Suggestions** | Per-section Ollama tips triggered on demand |
| **Score History Chart** | Canvas chart showing score progression across iterations |
| **ATS Feedback** | Keywords gap analysis optimized for startup hiring + ATS tools |
| **PDF Export** | iTextSharp-generated ATS-ready PDF with profile photo, clean two-column layout |

---

## 🚀 Quick Start

### 1. Prerequisites

```bash
# .NET 8 SDK
dotnet --version   # should be 8.x

# SQL Server (LocalDB is fine for dev)
# Groq API key  → https://console.groq.com
# Ollama running locally → https://ollama.ai
ollama pull llama3
```

### 2. Configure

Edit `appsettings.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=ResumeBuilderDb;Trusted_Connection=True"
  },
  "LLMSettings": {
    "GroqApiKey": "gsk_YOUR_API_KEY_HERE",
    "GroqModel": "llama3-70b-8192",
    "OllamaBaseUrl": "http://localhost:11434",
    "OllamaModel": "llama3"
  }
}
```

### 3. Run

```bash
cd ResumeBuilder
dotnet restore
dotnet run
```

Open: **https://localhost:5001**

---

## 📁 Project Structure

```
ResumeBuilder/
├── Controllers/
│   ├── HomeController.cs        # Dashboard
│   └── ResumeController.cs      # CRUD, assessment, PDF
├── Data/
│   └── ResumeDbContext.cs       # EF Core DbContext
├── Models/
│   └── ResumeModels.cs          # Resume, WorkExperience, Skill, Assessment...
├── Services/
│   └── LlmServices.cs           # GroqService, OllamaService, PdfService
├── Views/
│   ├── Home/Index.cshtml        # Landing dashboard
│   ├── Resume/
│   │   ├── Index.cshtml         # Resume list
│   │   ├── Create.cshtml        # Multi-step form
│   │   └── Assessment.cshtml    # AI feedback dashboard
│   └── Shared/_Layout.cshtml
├── wwwroot/
│   ├── css/site.css             # Design system
│   ├── js/site.js               # Global utils
│   └── js/resume-form.js        # Dynamic form engine
├── appsettings.json
└── Program.cs
```

---

## 🤖 LLM Integration

### Groq (Fast Assessment)

- Endpoint: `POST https://api.groq.com/openai/v1/chat/completions`
- Model: `llama3-70b-8192` (fastest)
- Returns structured JSON scores + feedback for each resume section
- Identifies missing ATS keywords

### Ollama (Iterative Critique)

- Endpoint: `POST http://localhost:11434/api/generate`
- Model: configurable (default: `llama3`)
- Iterative: each critique pass reads previous feedback, progressively improves
- On-demand per-section improvement suggestions

### Assessment Response Schema

```json
{
  "summaryScore": 8,
  "experienceScore": 7,
  "educationScore": 9,
  "skillsScore": 6,
  "overallScore": 7,
  "summaryFeedback": "Strong opening but lacks quantified impact...",
  "experienceFeedback": "Add more STAR-format bullet points...",
  "educationFeedback": "Consider listing relevant coursework...",
  "skillsFeedback": "Missing cloud-native keywords...",
  "generalRecommendations": "• Add GitHub project links\n• Quantify team sizes",
  "atsFeedback": "Good keyword density. Missing: Terraform, CI/CD, microservices",
  "missingKeywords": "Terraform, Microservices, CI/CD, Observability, OpenTelemetry"
}
```

---

## 📄 PDF Layout

The generated PDF is designed for:

- **ATS parsers**: Single logical reading order, no multi-column tricks
- **Human recruiters**: Clean blue accent color, visual hierarchy
- **Tech startups**: Direct, quantified, no fluff

**Sections in order:**
1. Header (name, contact, photo, links)
2. Professional Summary
3. Work Experience (with ★ achievements highlighted)
4. Technical Skills (grouped by category)
5. Education
6. Certifications
7. References (card grid)

---

## 🗄️ Database Schema

```
Resume (1) ──< WorkExperience
       (1) ──< Education
       (1) ──< Skill
       (1) ──< Certification
       (1) ──< Reference
       (1) ──< AssessmentFeedback
```

`AssessmentFeedback` stores per-iteration scores from both Groq and Ollama, enabling the improvement trend chart.

---

## 🔧 Extending

**Add more LLM models:**
- Update `LLMSettings:GroqModel` or `LLMSettings:OllamaModel` in `appsettings.json`
- Groq supports: `llama3-70b-8192`, `mixtral-8x7b-32768`, `gemma-7b-it`

**Customize PDF styling:**
- Edit `PdfService.GenerateResumeAsync()` in `Services/LlmServices.cs`
- Colors defined via `BaseColor` at top of method

**Add authentication:**
- Add ASP.NET Core Identity to `Program.cs`
- Filter `ResumeController` queries by `UserId`

---

## ⚡ Tips for Best Results

1. **Professional Summary**: Aim for 2–3 sentences, mention years of experience + 2 key technologies + 1 quantified result
2. **Responsibilities**: Use STAR format — Situation, Task, Action, Result
3. **Achievements**: Every bullet should have a number: %, $, X users, X% reduction
4. **Skills**: List technologies you can discuss comfortably in an interview (not aspirational)
5. **Run multiple Ollama critique passes** until score stabilizes above 8/10
