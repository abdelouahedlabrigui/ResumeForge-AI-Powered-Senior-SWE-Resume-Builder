"""CPU-pinned local NLP: Transformers NER + deterministic tech/method/soft-skill tagging."""
import logging
import os
import re
import threading
from dataclasses import dataclass

# NFR-2: force CPU and cap threads *before* torch/transformers are imported.
os.environ["CUDA_VISIBLE_DEVICES"] = ""
os.environ.setdefault("OMP_NUM_THREADS", "4")
os.environ.setdefault("MKL_NUM_THREADS", "4")
os.environ.setdefault("TOKENIZERS_PARALLELISM", "false")

from app.core.config import get_settings  # noqa: E402
from app.services.markdown_parser import Section, parse_markdown  # noqa: E402

logger = logging.getLogger(__name__)

TECH_TERMS = [
    "Python", "Java", "JavaScript", "TypeScript", "C#", "C++", "Go", "Golang", "Rust", "Kotlin", "Swift", "PHP",
    "Ruby", "Scala", "SQL", "NoSQL", "React", "Angular", "Vue", "Node.js", "Django", "Flask", "FastAPI",
    "Spring Boot", ".NET", "ASP.NET", "Docker", "Kubernetes", "Terraform", "Ansible", "Jenkins", "GitLab",
    "GitHub Actions", "CI/CD", "AWS", "Azure", "GCP", "Google Cloud", "Linux", "PostgreSQL", "MySQL",
    "SQL Server", "MongoDB", "Redis", "Kafka", "RabbitMQ", "Elasticsearch", "GraphQL", "REST", "gRPC",
    "Microservices", "Machine Learning", "Deep Learning", "NLP", "LLM", "PyTorch", "TensorFlow", "Spark",
    "Hadoop", "Airflow", "Snowflake", "Power BI", "Tableau", "Cisco", "Prometheus", "Grafana", "Git",
]
METHOD_TERMS = [
    "Agile", "Scrum", "Kanban", "DevOps", "DevSecOps", "SRE", "TDD", "BDD", "Lean", "Waterfall",
    "Pair Programming", "Code Review", "Continuous Integration", "Continuous Delivery", "Infrastructure as Code",
    "ITIL", "SAFe",
]
SOFT_SKILL_TERMS = [
    "communication", "teamwork", "collaboration", "leadership", "mentoring", "problem solving", "autonomy",
    "ownership", "adaptability", "creativity", "critical thinking", "time management", "curiosity",
    "stakeholder management", "customer focus",
]

_CORP_SUFFIX = (
    r"(?:Inc\.?|Incorporated|Ltd\.?|Limited|LLC|LLP|PLC|GmbH|AG|S\.?A\.?|S\.?A\.?R\.?L\.?|SAS|B\.?V\.?|"
    r"N\.?V\.?|Corp\.?|Corporation|Co\.|Group|Holdings|Technologies|Solutions|Labs|Systems)"
)
_ORG_HEURISTIC_RE = re.compile(
    r"\b((?:[A-Z][\w&'-]+\s){0,3}[A-Z][\w&'-]+,?\s" + _CORP_SUFFIX + r")(?=\W|$)"
)


@dataclass
class ExtractedEntity:
    text: str
    label: str
    score: float


def _term_regex(term: str) -> re.Pattern:
    escaped = re.escape(term)
    return re.compile(rf"(?<![\w.+#]){escaped}(?![\w+#])", re.IGNORECASE)


_TAG_PATTERNS: list[tuple[str, str, re.Pattern]] = (
    [("TECH", t, _term_regex(t)) for t in TECH_TERMS]
    + [("METHOD", t, _term_regex(t)) for t in METHOD_TERMS]
    + [("SOFT_SKILL", t, _term_regex(t)) for t in SOFT_SKILL_TERMS]
)


def tag_keyphrases(text: str) -> list[ExtractedEntity]:
    found: list[ExtractedEntity] = []
    for label, term, pattern in _TAG_PATTERNS:
        # case-sensitive guard for short, ambiguous tokens
        if term in {"Go", "Git", "REST", "Lean", "SAFe"}:
            if not re.search(rf"(?<![\w.]){re.escape(term)}(?![\w.])", text):
                continue
        elif not pattern.search(text):
            continue
        found.append(ExtractedEntity(text=term, label=label, score=1.0))
    return found


# ---------------------------------------------------------------- NER

_ner_lock = threading.Lock()
_ner_pipeline = None
_ner_failed = False


def _load_ner():
    global _ner_pipeline, _ner_failed
    if _ner_pipeline is not None or _ner_failed:
        return _ner_pipeline
    with _ner_lock:
        if _ner_pipeline is not None or _ner_failed:
            return _ner_pipeline
        settings = get_settings()
        try:
            import torch
            from transformers import pipeline

            torch.set_num_threads(int(os.environ.get("OMP_NUM_THREADS", "4")))
            _ner_pipeline = pipeline(
                "token-classification",
                model=settings.ner_model,
                aggregation_strategy="simple",
                device=-1,
            )
            logger.info("Loaded NER model %s on CPU", settings.ner_model)
        except Exception:  # model missing / offline / import error -> heuristic fallback
            logger.exception("Could not load NER model; falling back to heuristic ORG extraction")
            _ner_failed = True
    return _ner_pipeline


_MD_SYNTAX_RE = re.compile(r"(\[([^\]]*)\]\([^)]*\))|[`*_>#|]|^\s*[-+]\s+", re.MULTILINE)


def _plain(text: str) -> str:
    text = _MD_SYNTAX_RE.sub(lambda m: m.group(2) or " ", text)
    return re.sub(r"[ \t]+", " ", text)


def _chunks(sections: list[Section], max_chars: int = 1200) -> list[str]:
    out: list[str] = []
    for s in sections:
        text = _plain(f"{s.heading}\n{s.content}".strip())
        buf = ""
        for para in re.split(r"\n+", text):
            if buf and len(buf) + len(para) + 1 > max_chars:
                out.append(buf)
                buf = ""
            while len(para) > max_chars:  # very long line: hard split on whitespace
                cut = para.rfind(" ", 0, max_chars)
                cut = cut if cut > 0 else max_chars
                out.append(para[:cut])
                para = para[cut:].lstrip()
            buf = f"{buf}\n{para}".strip() if buf else para
        if buf.strip():
            out.append(buf)
    return out


def _clean_entity_text(text: str) -> str:
    return re.sub(r"\s+", " ", text.replace("##", "")).strip(" .,;:-()[]\"'")


def run_ner(chunks: list[str]) -> list[ExtractedEntity]:
    settings = get_settings()
    nlp = _load_ner() if settings.ner_enabled else None
    best: dict[tuple[str, str], ExtractedEntity] = {}

    if nlp is not None:
        for chunk in chunks:
            for ent in nlp(chunk):
                label = str(ent.get("entity_group", "")).upper()
                if label not in {"ORG", "MISC", "LOC"}:  # PER is intentionally dropped
                    continue
                text = _clean_entity_text(ent["word"])
                score = float(ent["score"])
                if len(text) < 2 or score < settings.ner_min_score:
                    continue
                key = (text.lower(), label)
                if key not in best or best[key].score < score:
                    best[key] = ExtractedEntity(text, label, round(score, 4))
    else:
        for chunk in chunks:
            for m in _ORG_HEURISTIC_RE.finditer(chunk):
                text = _clean_entity_text(m.group(1))
                best.setdefault((text.lower(), "ORG"), ExtractedEntity(text, "ORG", 0.5))
    return sorted(best.values(), key=lambda e: (e.label, -e.score, e.text))


@dataclass
class NlpResult:
    entities: list[ExtractedEntity]

    def org_seeds(self, exclude_company: str | None = None) -> list[ExtractedEntity]:
        """ORG mentions that are *not* the hiring company (candidate partners/competitors)."""
        ex = (exclude_company or "").strip().lower()
        seeds = []
        for e in self.entities:
            if e.label != "ORG":
                continue
            low = e.text.lower()
            if ex and (low == ex or low in ex or ex in low):
                continue
            seeds.append(e)
        return seeds


def analyze(markdown: str, exclude_company: str | None = None) -> NlpResult:
    parsed = parse_markdown(markdown)
    entities = run_ner(_chunks(parsed.sections or [Section(0, "", [], parsed.body)]))
    entities += tag_keyphrases(parsed.body)
    return NlpResult(entities=entities)
