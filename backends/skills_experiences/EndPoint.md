```bash
curl -X 'GET' \
  'http://10.42.0.243:8200/api/projects' \
  -H 'accept: */*'
```

```json
[
  {
    "project_id": 1002,
    "project_name": "Ubuntu File and Directory Operations",
    "source_file_name": "Manipulating-Files-and-Directories.md",
    "raw_content": "# Ubuntu File and Directory Operations — Software Requirements Specification\n\n## 1. Purpose and scope\n\nSpecify a responsive, auditable interface for browsing and manipulating files and directories on an Ubuntu Linux host. ..., and configured resource limits.\n\n",
    "created_at": "2026-11-19T16:21:09.733000",
    "markdown_file": {
      "file_id": 1002,
      "filename": "Manipulating-Files-and-Directories.md",
      "raw_content": "# Ubuntu File and Directory Operations — Software Requirements Specification\n\n## 1. Purpose and scope\n\nSpecify a responsive, auditable interface for browsing and manipulating files and directories on an Ubuntu Linux host. ..., and configured resource limits.\n\n",
      "created_at": "2026-11-19T16:21:09.627000",
      "updated_at": "2026-11-19T16:21:09.627000"
    },
    "experiences": [
      {
        "experience_id": 1002,
        "project_id": 1002,
        "description_text": "Implementing a file-management service with workspace boundaries and path normalization",
        "impact_score": null,
        "created_at": "2026-11-19T16:21:09.883000"
      },
      {
        "experience_id": 1003,
        "project_id": 1002,
        "description_text": "Developing a typed operation API for Linux utilities (ls, find, cp, mv, rm, etc.)",
        "impact_score": null,
        "created_at": "2026-11-19T16:21:09.883000"
      },
      {
        "experience_id": 1004,
        "project_id": 1002,
        "description_text": "Creating secure file-system interfaces with path confinement and authorization checks",
        "impact_score": null,
        "created_at": "2026-11-19T16:21:09.883000"
      },
      {
        "experience_id": 1005,
        "project_id": 1002,
        "description_text": "Building a responsive UI for directory navigation, pagination, and bounded file previews",
        "impact_score": null,
        "created_at": "2026-11-19T16:21:09.883000"
      },
      {
        "experience_id": 1006,
        "project_id": 1002,
        "description_text": "Designing audit trails for high-impact file system operations",
        "impact_score": null,
        "created_at": "2026-11-19T16:21:09.883000"
      }
    ],
    "project_skills": [
      {
        "project_id": 1002,
        "skill_id": 1002,
        "created_at": "2026-11-19T16:21:09.970000",
        "skill": {
          "skill_id": 1002,
          "skill_name": "FastAPI",
          "category": null
        }
      },
      {
        "project_id": 1002,
        "skill_id": 1003,
        "created_at": "2026-11-19T16:21:09.987000",
        "skill": {
          "skill_id": 1003,
          "skill_name": "Pydantic v2",
          "category": null
        }
      },
      {
        "project_id": 1002,
        "skill_id": 1004,
        "created_at": "2026-11-19T16:21:09.993000",
        "skill": {
          "skill_id": 1004,
          "skill_name": "Blazor WebAssembly",
          "category": null
        }
      },
      {
        "project_id": 1002,
        "skill_id": 1005,
        "created_at": "2026-11-19T16:21:10.010000",
        "skill": {
          "skill_id": 1005,
          "skill_name": "MongoDB",
          "category": null
        }
      },
      {
        "project_id": 1002,
        "skill_id": 1006,
        "created_at": "2026-11-19T16:21:10.013000",
        "skill": {
          "skill_id": 1006,
          "skill_name": "Ubuntu Linux",
          "category": null
        }
      }
    ],
    "skills": [
      {
        "skill_id": 1002,
        "skill_name": "FastAPI",
        "category": null
      },
      {
        "skill_id": 1003,
        "skill_name": "Pydantic v2",
        "category": null
      },
      {
        "skill_id": 1004,
        "skill_name": "Blazor WebAssembly",
        "category": null
      },
      {
        "skill_id": 1005,
        "skill_name": "MongoDB",
        "category": null
      },
      {
        "skill_id": 1006,
        "skill_name": "Ubuntu Linux",
        "category": null
      }
    ]
  }
]
```