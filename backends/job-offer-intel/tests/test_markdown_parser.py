from app.services.markdown_parser import parse_markdown
from app.services.nlp_service import tag_keyphrases


def test_frontmatter_sections_and_hash_stability():
    a = parse_markdown("---\ntitle: T\nsource: x\n---\n# H1\ntext\n\n## H2\n- a\n- b\n")
    b = parse_markdown("# H1\r\ntext   \r\n\r\n\r\n\r\n## H2\r\n- a\r\n- b\r\n")
    assert a.frontmatter == {"title": "T", "source": "x"} and a.title == "T"
    assert [(s.level, s.heading, s.path) for s in a.sections] == [(1, "H1", ["H1"]), (2, "H2", ["H1", "H2"])]
    assert a.content_hash == b.content_hash  # frontmatter + whitespace do not affect the hash


def test_code_fence_headings_ignored_and_boilerplate_stripped():
    p = parse_markdown("# A\n```\n# not a heading\n```\n<!-- c -->\n![img](x.png)\n---\nend")
    assert [s.heading for s in p.sections] == ["A"]
    assert "<!--" not in p.body and "img" not in p.body


def test_keyphrase_tagging():
    tags = {(e.label, e.text) for e in tag_keyphrases("We use C++, Node.js and go-to-market; Agile with strong communication.")}
    assert ("TECH", "C++") in tags and ("TECH", "Node.js") in tags
    assert ("METHOD", "Agile") in tags and ("SOFT_SKILL", "communication") in tags
    assert ("TECH", "Go") not in tags
