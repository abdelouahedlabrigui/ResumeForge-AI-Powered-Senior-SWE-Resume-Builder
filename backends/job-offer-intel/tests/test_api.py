import uuid

POSTING = """---
title: Senior Network Engineer
company: Acme Systems
url: https://example.com/jobs/1
posted_date: 2026-12-01
---

# Senior Network Engineer

Acme Systems Inc. is a managed IT provider. We partner with Cisco and use Terraform and Python.

## What we offer
- Mentoring, certifications and a learning budget
- Agile teams, hybrid work, strong collaboration

<!-- internal note -->
## Clients
We run 24/7 SLAs for hospitals. {nonce}
"""


def posting():
    return POSTING.format(nonce=uuid.uuid4().hex)


def test_health(client):
    assert client.get("/healthz").json() == {"status": "ok"}
    r = client.get("/readyz")
    assert r.status_code == 200 and r.json()["checks"] == {"database": "ok", "ollama": "ok"}


def test_ingest_raw_pipeline_and_endpoints(client):
    r = client.post("/api/v1/offers/ingest-raw", json={"markdown": posting()})
    assert r.status_code == 202
    body = r.json()
    assert body["status"] == "PENDING" and body["title"] == "Senior Network Engineer"
    oid = body["job_offer_id"]

    d = client.get(f"/api/v1/offers/{oid}").json()
    assert d["status"] == "COMPLETED", d
    assert d["company"]["name"] == "Acme Systems" and d["company"]["industry"] == "Managed IT services"
    assert d["frontmatter"]["url"] == "https://example.com/jobs/1"
    assert d["pillars"]["training_and_development"]["strength_score"] == 2
    assert d["has_dossier"] is True
    labels = {(e["label"], e["text"]) for e in d["nlp_entities"]}
    assert ("TECH", "Python") in labels and ("METHOD", "Agile") in labels
    assert {e["entity_name"] for e in d["ecosystem"]} == {"Cisco", "Datacom"}

    dossier = client.get(f"/api/v1/offers/{oid}/dossier?download=true")
    assert dossier.headers["content-type"].startswith("text/markdown")
    assert "attachment" in dossier.headers["content-disposition"]
    assert "Acme Systems" in dossier.text
    assert client.get(f"/api/v1/offers/{oid}/dossier?format=json").json()["dossier_md"].startswith("# Dossier")

    eco = client.get(f"/api/v1/offers/{oid}/ecosystem?relation_type=COMPETITOR").json()
    assert [e["entity_name"] for e in eco] == ["Datacom"]


def test_duplicate_ingest_conflict(client):
    text = posting()
    first = client.post("/api/v1/offers/ingest-raw", json={"markdown": text})
    second = client.post("/api/v1/offers/ingest-raw", json={"markdown": text.replace("\n", "\r\n")})
    assert second.status_code == 409
    assert second.json()["detail"]["existing_offer_id"] == first.json()["job_offer_id"]


def test_file_upload_and_validation(client):
    r = client.post(
        "/api/v1/offers/ingest",
        files={"file": ("job.md", posting().encode(), "text/markdown")},
        data={"company_hint": "Hinted Co"},
    )
    assert r.status_code == 202
    d = client.get(f"/api/v1/offers/{r.json()['job_offer_id']}").json()
    assert d["company"]["name"] == "Hinted Co" and d["source_filename"] == "job.md"
    bad = client.post("/api/v1/offers/ingest", files={"file": ("job.pdf", b"x", "application/pdf")})
    assert bad.status_code == 415
    assert client.get("/api/v1/offers/999999").status_code == 404


def test_failure_then_reprocess(client, fake_ollama):
    fake_ollama.fail = True
    oid = client.post("/api/v1/offers/ingest-raw", json={"markdown": posting()}).json()["job_offer_id"]
    d = client.get(f"/api/v1/offers/{oid}").json()
    assert d["status"] == "FAILED" and "boom" in d["error_message"]
    assert client.get(f"/api/v1/offers/{oid}/dossier").status_code == 409

    fake_ollama.fail = False
    assert client.post(f"/api/v1/offers/{oid}/reprocess").status_code == 202
    d = client.get(f"/api/v1/offers/{oid}").json()
    assert d["status"] == "COMPLETED" and len(d["ecosystem"]) == 2
    # reprocessing again replaces rows rather than duplicating them
    client.post(f"/api/v1/offers/{oid}/reprocess")
    assert len(client.get(f"/api/v1/offers/{oid}/ecosystem").json()) == 2


def test_company_profile_filters_and_related(client, fake_ollama):
    fake_ollama.company = "Globex Corp"
    a = client.post("/api/v1/offers/ingest-raw", json={"markdown": posting(), "company_hint": "Globex Corp"}).json()
    b = client.post("/api/v1/offers/ingest-raw", json={"markdown": posting(), "company_hint": "Globex Corp"}).json()
    fake_ollama.company = "Initech"
    client.post("/api/v1/offers/ingest-raw", json={"markdown": posting(), "company_hint": "Initech"})

    companies = {c["name"]: c for c in client.get("/api/v1/companies").json()}
    gid = companies["Globex Corp"]["id"]
    assert companies["Globex Corp"]["offer_count"] == 2

    prof = client.get(f"/api/v1/companies/{gid}/profile").json()
    assert prof["offers_total"] == 2 and prof["offers_completed"] == 2
    train = next(p for p in prof["pillars"] if p["pillar"] == "training_and_development")
    assert train["avg_strength_score"] == 2 and train["offers_scored"] == 2
    cisco = next(e for e in prof["ecosystem"] if e["entity_name"] == "Cisco")
    assert cisco["mentions"] == 2

    related = client.get(f"/api/v1/companies/{gid}/related").json()
    initech = next(r for r in related if r["company"]["name"] == "Initech")  # DB is shared across tests
    assert initech["shared_count"] == 2
    assert all(r["company"]["id"] != gid for r in related)

    lst = client.get("/api/v1/offers", params={"company": "globex"}).json()
    assert lst["total"] >= 2 and all(i["company"]["name"] == "Globex Corp" for i in lst["items"])
    high = client.get("/api/v1/offers", params={"pillar": "culture_and_values", "min_score": 4, "company": "globex"}).json()
    low = client.get("/api/v1/offers", params={"pillar": "training_and_development", "min_score": 3}).json()
    assert high["total"] >= 2 and low["total"] == 0
    assert a["job_offer_id"] != b["job_offer_id"]
    assert client.get("/api/v1/companies/9999/profile").status_code == 404
