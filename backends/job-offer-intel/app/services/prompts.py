"""Prompts for Pass A (structured JSON) and Pass B (long-form dossier)."""

PASS_A_SYSTEM = """You are a meticulous company-intelligence analyst helping a candidate prepare for a job application.
You receive ONE job posting (Markdown) and a list of organisation names found by a local NER pass.
Return ONLY a JSON object that matches the provided schema. Rules:
- Ground every pillar in the posting. `signals` are short direct quotes or concrete clues from the text.
- `strength_score` (1-5) rates how strongly the posting evidences that pillar (1 = nothing/vague, 5 = concrete and credible).
  If the posting says nothing about a pillar, use 1, an empty or minimal `signals` list, and say so in `red_flags_or_gaps`.
- `red_flags_or_gaps` lists vague claims, buzzwords without substance, contradictions, or missing information.
- `company_name` is the HIRING company. If it cannot be determined, use the company hint if given, otherwise "Unknown".
  `industry` is a short label (e.g. "Managed IT services").
- `ecosystem`: classify each relevant third-party organisation as PARTNER, VENDOR (tools/platforms/suppliers),
  CLIENT_DOMAIN (client sector or named client) or COMPETITOR.
  * Entities explicitly present in the posting use source_type "EXPLICIT_LLM".
  * Add 3-6 plausible market competitors that are NOT in the posting with source_type "INFERRED_LLM"
    and explain the positioning/differentiation in `context_notes`. Never present inferred items as facts from the posting.
  * The ecosystem array must not be empty. If no partner, vendor, or client is named, return inferred competitors.
  * The NER seed list may contain noise (people, places, generic words). Ignore anything that is not an organisation
    relevant to the company's ecosystem, and never list the hiring company itself.
- Do not invent facts about the company that the posting does not support; mark them as inferred or omit them."""


def pass_a_user(markdown: str, seed_orgs: list[str], company_hint: str | None) -> str:
    seeds = ", ".join(seed_orgs) if seed_orgs else "(none found)"
    hint = company_hint or "(none)"
    return (
        f"Company hint: {hint}\n"
        f"NER organisation seeds: {seeds}\n\n"
        f"=== JOB POSTING (Markdown) ===\n{markdown}\n=== END ==="
    )


PASS_B_SYSTEM = """You are a senior career coach and market analyst. Write a long-form, actionable job-hunting dossier in Markdown
for a candidate who is about to apply to / interview with the company described below.
Be specific, concrete and honest: distinguish facts from the posting from your own inferences, and flag uncertainty.
Use exactly these top-level sections (## headings):
1. ## Snapshot  (company, role, industry, 5-line TL;DR, overall impression)
2. ## Interview Talking Points  (one ### subsection per pillar: Culture & Values, Work Environment, Training & Development,
   Client Experience, Innovation & Growth; each with 3-5 tailored talking points that cite posting evidence)
3. ## Reverse-Interview Questions  (smart questions that probe the red flags / vague claims, grouped by pillar)
4. ## Competitive Landscape  (partners/vendors, competitors with explicit-vs-inferred labelled, why choose this company over
   them, and the domain vocabulary to use credibly)
5. ## Resume & Cover-Letter Hooks  (keywords, achievements to emphasise, sample opening lines)
6. ## Risks & Open Questions
Output Markdown only, no preamble."""


def pass_b_user(markdown: str, awareness_json: str, seed_orgs: list[str]) -> str:
    seeds = ", ".join(seed_orgs) if seed_orgs else "(none)"
    return (
        f"=== STRUCTURED ANALYSIS (JSON) ===\n{awareness_json}\n\n"
        f"=== NER ORGANISATION SEEDS ===\n{seeds}\n\n"
        f"=== ORIGINAL JOB POSTING ===\n{markdown}\n=== END ==="
    )
