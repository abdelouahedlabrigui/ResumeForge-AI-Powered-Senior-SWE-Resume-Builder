```bash
curl -X 'GET' \
  'http://10.42.0.243:8200/api/projects' \
  -H 'accept: */*'
```

```json
[
  {
    "project_id": 2002,
    "project_name": "AI-Powered Local Developer Search Engine Assistant",
    "description": "A local-first RAG (Retrieval-Augmented Generation) engine that blends fast line/pattern context retrieval from local software engineering reference books with Ollama and Hugging Face transformer-based LLMs.",
    "repository_url": null,
    "source_file_name": "search-engine-powered-ai.md",
    "raw_content": "This Software Requirements Specification (SRS) ... the assistant gracefully falls back to base LLM parametric knowledge while notifying the user that local reference files had no exact match.",
    "created_at": "2026-11-28T00:40:52.917000",
    "markdown_file": {
      "file_id": 2002,
      "filename": "search-engine-powered-ai.md",
      "raw_content": "This Software Requirements Specification (SRS) ... the assistant gracefully falls back to base LLM parametric knowledge while notifying the user that local reference files had no exact match.",
      "created_at": "2026-11-28T00:40:52.897000",
      "updated_at": "2026-11-28T00:40:52.897000"
    },
    "experiences": [
      {
        "experience_id": 2004,
        "project_id": 2002,
        "description_text": "Built a technical markdown analysis system that generates project scaffolds based on uploaded specification files and retrieved reference contexts.",
        "impact_score": null,
        "created_at": "2026-11-28T00:40:53.020000"
      }
    ],
    "outcomes": [
      {
        "outcome_id": 3,
        "project_id": 2002,
        "content": "System operates entirely without external cloud API dependencies",
        "created_at": "2026-11-28T00:40:53.027000"
      }
    ],
    "project_skills": [
      {
        "project_id": 2002,
        "skill_id": 2005,
        "created_at": "2026-11-28T00:40:53.227000",
        "skill": {
          "skill_id": 2005,
          "skill_name": "Hugging Face transformers",
          "category": "LLM Engine"
        }
      }
    ],
    "skills": [
      {
        "skill_id": 2005,
        "skill_name": "Hugging Face transformers",
        "category": "LLM Engine"
      }
    ]
  }
]
```