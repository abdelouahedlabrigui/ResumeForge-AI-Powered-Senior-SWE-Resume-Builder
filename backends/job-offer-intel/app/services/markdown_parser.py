"""Markdown normalisation, YAML frontmatter, section splitting and SHA-256 hashing."""
import hashlib
import json
import re
from dataclasses import dataclass, field

import yaml

_FRONTMATTER_RE = re.compile(r"\A---[ \t]*\n(.*?)\n---[ \t]*(?:\n|\Z)", re.DOTALL)
_HEADING_RE = re.compile(r"^(#{1,6})\s+(.*?)\s*#*\s*$")
_FENCE_RE = re.compile(r"^\s*(```|~~~)")
_HTML_COMMENT_RE = re.compile(r"<!--.*?-->", re.DOTALL)
_HTML_BLOCK_RE = re.compile(r"<(script|style)\b.*?</\1>", re.DOTALL | re.IGNORECASE)
_IMAGE_RE = re.compile(r"!\[[^\]]*\]\([^)]*\)")
_HRULE_RE = re.compile(r"^\s*([-*_])(\s*\1){2,}\s*$", re.MULTILINE)


@dataclass
class Section:
    level: int
    heading: str
    path: list[str]
    content: str


@dataclass
class ParsedMarkdown:
    normalized: str  # full normalised text (frontmatter included) -> stored as raw_markdown
    body: str  # normalised text without frontmatter -> hashed
    frontmatter: dict
    sections: list[Section] = field(default_factory=list)
    title: str | None = None
    content_hash: str = ""

    @property
    def frontmatter_json(self) -> str | None:
        if not self.frontmatter:
            return None
        return json.dumps(self.frontmatter, ensure_ascii=False, default=str)


def normalize(text: str) -> str:
    text = text.replace("\ufeff", "").replace("\r\n", "\n").replace("\r", "\n")
    text = _HTML_COMMENT_RE.sub("", text)
    text = _HTML_BLOCK_RE.sub("", text)
    text = _IMAGE_RE.sub("", text)
    text = "\n".join(line.rstrip() for line in text.split("\n"))
    text = _HRULE_RE.sub("", text)
    text = re.sub(r"\n{3,}", "\n\n", text)
    return text.strip()


def split_frontmatter(text: str) -> tuple[dict, str]:
    match = _FRONTMATTER_RE.match(text)
    if not match:
        return {}, text
    try:
        data = yaml.safe_load(match.group(1))
    except yaml.YAMLError:
        return {}, text
    if not isinstance(data, dict):
        return {}, text
    return data, text[match.end():].lstrip("\n")


def split_sections(body: str) -> list[Section]:
    sections: list[Section] = []
    stack: list[tuple[int, str]] = []
    current = Section(level=0, heading="", path=[], content="")
    buf: list[str] = []
    in_fence = False

    def flush() -> None:
        current.content = "\n".join(buf).strip()
        if current.heading or current.content:
            sections.append(current)

    for line in body.split("\n"):
        if _FENCE_RE.match(line):
            in_fence = not in_fence
        m = None if in_fence else _HEADING_RE.match(line)
        if m:
            flush()
            level, heading = len(m.group(1)), m.group(2).strip()
            while stack and stack[-1][0] >= level:
                stack.pop()
            stack.append((level, heading))
            current = Section(level=level, heading=heading, path=[h for _, h in stack], content="")
            buf = []
        else:
            buf.append(line)
    flush()
    return sections


def parse_markdown(text: str) -> ParsedMarkdown:
    cleaned = text.replace("\ufeff", "").replace("\r\n", "\n").replace("\r", "\n")
    fm, body = split_frontmatter(cleaned.lstrip("\n"))
    body = normalize(body)
    normalized = normalize(cleaned) if not fm else normalize(
        "---\n" + yaml.safe_dump(fm, allow_unicode=True, sort_keys=False).strip() + "\n---\n\n" + body
    )
    sections = split_sections(body)

    title = None
    if isinstance(fm.get("title"), str) and fm["title"].strip():
        title = fm["title"].strip()
    else:
        h1 = next((s.heading for s in sections if s.level == 1), None)
        title = h1 or next((s.heading for s in sections if s.heading), None)

    return ParsedMarkdown(
        normalized=normalized,
        body=body,
        frontmatter=fm,
        sections=sections,
        title=title,
        content_hash=hashlib.sha256(body.encode("utf-8")).hexdigest(),
    )
