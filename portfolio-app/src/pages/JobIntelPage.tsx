import React, { useCallback, useEffect, useMemo, useState } from "react";
import type {
  Tab,
  OfferList,
  Company,
  OfferDetail,
  CompanyProfile,
  RelatedCompany,
  EcosystemItem,
  IngestResponse,
} from "../types/jobs.intel.types.ts";
import "./JobIntelPage.css";

const API_BASE_URL = "http://localhost:8300";
const API = `${API_BASE_URL}/api/v1`;



const PILLARS = [
  ["culture_and_values", "Culture & values"],
  ["work_environment", "Work environment"],
  ["training_and_development", "Training & development"],
  ["client_experience", "Client experience"],
  ["innovation_and_growth", "Innovation & growth"],
] as const;

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${API}${path}`, init);
  if (!response.ok) {
    let message = `${response.status} ${response.statusText}`;
    try {
      const body = await response.json();
      message = typeof body.detail === "string"
        ? body.detail
        : JSON.stringify(body.detail ?? body);
    } catch { /* retain HTTP status */ }
    throw new Error(message);
  }
  if (response.status === 204) return undefined as T;
  return response.json() as Promise<T>;
}

function dateLabel(value?: string) {
  if (!value) return "—";
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? value : date.toLocaleString();
}
function scoreLabel(value?: number | null) {
  return value == null ? "Not scored" : `${value.toFixed(1)} / 5`;
}
function pretty(value: string) {
  return value.replaceAll("_", " ").replace(/\b\w/g, c => c.toUpperCase());
}

export default function JobIntelligenceDashboard() {
  const [tab, setTab] = useState<Tab>("offers");
  const [offers, setOffers] = useState<OfferList | null>(null);
  const [companies, setCompanies] = useState<Company[]>([]);
  const [selectedOffer, setSelectedOffer] = useState<OfferDetail | null>(null);
  const [selectedCompany, setSelectedCompany] = useState<CompanyProfile | null>(null);
  const [related, setRelated] = useState<RelatedCompany[]>([]);
  const [ecosystem, setEcosystem] = useState<EcosystemItem[]>([]);
  const [dossier, setDossier] = useState<string>("");
  const [dossierFormat, setDossierFormat] = useState<"markdown" | "json">("markdown");
  const [companyFilter, setCompanyFilter] = useState("");
  const [statusFilter, setStatusFilter] = useState("");
  const [pillarFilter, setPillarFilter] = useState("");
  const [minScore, setMinScore] = useState("");
  const [page, setPage] = useState(0);
  const [limit, setLimit] = useState(25);
  const [includeMarkdown, setIncludeMarkdown] = useState(false);
  const [relationType, setRelationType] = useState("");
  const [sourceType, setSourceType] = useState("");
  const [file, setFile] = useState<File | null>(null);
  const [companyHint, setCompanyHint] = useState("");
  const [rawTitle, setRawTitle] = useState("");
  const [rawMarkdown, setRawMarkdown] = useState("");
  const [busy, setBusy] = useState(false);
  const [health, setHealth] = useState<"checking" | "online" | "offline">("checking");
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");

  const loadOffers = useCallback(async () => {
    const params = new URLSearchParams({
      limit: String(limit), offset: String(page * limit),
    });
    if (companyFilter.trim()) params.set("company", companyFilter.trim());
    if (statusFilter) params.set("status", statusFilter);
    if (pillarFilter) params.set("pillar", pillarFilter);
    if (minScore) params.set("min_score", minScore);
    const data = await request<OfferList>(`/offers?${params}`);
    setOffers(data);
  }, [limit, page, companyFilter, statusFilter, pillarFilter, minScore]);

  const loadCompanies = useCallback(async () => {
    setCompanies(await request<Company[]>("/companies"));
  }, []);

  const checkHealth = useCallback(async () => {
    try {
      await Promise.all([request<unknown>("/healthz"), request<unknown>("/readyz")]);
      setHealth("online");
    } catch { setHealth("offline"); }
  }, []);

  useEffect(() => { void checkHealth(); void loadOffers(); void loadCompanies(); }, [checkHealth, loadOffers, loadCompanies]);
  useEffect(() => { setPage(0); }, [companyFilter, statusFilter, pillarFilter, minScore, limit]);

  const run = async (action: () => Promise<void>) => {
    setBusy(true); setError(""); setNotice("");
    try { await action(); } catch (e) { setError(e instanceof Error ? e.message : "Request failed"); }
    finally { setBusy(false); }
  };

  const openOffer = (id: number) => run(async () => {
    setSelectedOffer(await request<OfferDetail>(`/offers/${id}?include_markdown=${includeMarkdown}`));
    setDossier("");
    setEcosystem([]);
  });

  const loadEcosystem = () => {
    if (!selectedOffer) return;
    void run(async () => {
      const params = new URLSearchParams();
      if (relationType) params.set("relation_type", relationType);
      if (sourceType) params.set("source_type", sourceType);
      setEcosystem(await request<EcosystemItem[]>(`/offers/${selectedOffer.id}/ecosystem?${params}`));
    });
  };

  const openCompany = (id: number) => run(async () => {
    setSelectedCompany(await request<CompanyProfile>(`/companies/${id}/profile`));
    setRelated(await request<RelatedCompany[]>(`/companies/${id}/related`));
    setTab("companies");
  });

  const generateDossier = () => {
    if (!selectedOffer) return;
    void run(async () => {
      const response = await fetch(
        `${API}/offers/${selectedOffer.id}/dossier?format=${dossierFormat}&download=false`,
      );
      if (!response.ok) throw new Error(`${response.status} ${response.statusText}`);
      const contentType = response.headers.get("content-type") ?? "";
      const body = contentType.includes("application/json")
        ? JSON.stringify(await response.json(), null, 2)
        : await response.text();
      setDossier(body);
    });
  };

  const downloadDossier = () => {
    if (!selectedOffer) return;
    void run(async () => {
      const response = await fetch(
        `${API}/offers/${selectedOffer.id}/dossier?format=${dossierFormat}&download=true`,
      );
      if (!response.ok) throw new Error(`${response.status} ${response.statusText}`);
      const blob = await response.blob();
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = `offer-${selectedOffer.id}-dossier.${dossierFormat === "json" ? "json" : "md"}`;
      a.click();
      URL.revokeObjectURL(url);
    });
  };

  const ingestFile = () => {
    if (!file) { setError("Choose a Markdown file first."); return; }
    void run(async () => {
      const body = new FormData();
      body.append("file", file);
      if (companyHint.trim()) body.append("company_hint", companyHint.trim());
      const result = await request<IngestResponse>("/offers/ingest", { method: "POST", body });
      setNotice(`Accepted: ${result.title} · Offer #${result.job_offer_id} · ${result.status}`);
      setFile(null); await loadOffers();
    });
  };

  const ingestRaw = () => void run(async () => {
    if (!rawMarkdown.trim()) throw new Error("Markdown content is required.");
    const result = await request<IngestResponse>("/offers/ingest-raw", {
      method: "POST", headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        title: rawTitle.trim() || null,
        markdown: rawMarkdown,
        company_hint: companyHint.trim() || null,
      }),
    });
    setNotice(`Accepted: ${result.title} · Offer #${result.job_offer_id} · ${result.status}`);
    setRawTitle(""); setRawMarkdown(""); await loadOffers();
  });

  const reprocess = () => {
    if (!selectedOffer) return;
    void run(async () => {
      const result = await request<IngestResponse>(`/offers/${selectedOffer.id}/reprocess`, { method: "POST" });
      setNotice(`Reprocessing accepted: ${result.title} · ${result.status}`);
      setSelectedOffer(await request<OfferDetail>(`/offers/${selectedOffer.id}?include_markdown=${includeMarkdown}`));
    });
  };

  const pages = useMemo(() => Math.max(1, Math.ceil((offers?.total ?? 0) / limit)), [offers, limit]);

  return (
    <main className="jid-shell">
      <header className="jid-header">
        <div className="jid-brand">
          <div className="jid-logo">JI</div>
          <div><strong>Job Intelligence</strong><small>Offer analysis · Company awareness</small></div>
        </div>
        <div className="jid-header-right">
          <span className={`jid-health ${health}`}><i /> API {health}</span>
          <button className="jid-button ghost" onClick={() => void run(async () => { await checkHealth(); await loadOffers(); await loadCompanies(); })}>↻ Refresh</button>
        </div>
      </header>

      <nav className="jid-nav">
        {(["offers", "companies", "ingest"] as const).map(item =>
          <button key={item} className={tab === item ? "active" : ""} onClick={() => setTab(item)}>
            {item === "offers" ? "▤ Offers" : item === "companies" ? "▦ Companies" : "＋ Ingest"}
          </button>
        )}
        <span className="jid-nav-note">API · localhost:8300</span>
      </nav>

      {error && <div className="jid-alert error"><strong>Request error</strong> {error}<button onClick={() => setError("")}>×</button></div>}
      {notice && <div className="jid-alert success">{notice}<button onClick={() => setNotice("")}>×</button></div>}

      {tab === "offers" && (
        <section className="jid-content">
          <div className="jid-section-heading">
            <div><span className="jid-eyebrow">INTELLIGENCE WORKSPACE</span><h1>Job offers</h1><p>Explore ingested postings, analysis scores and company signals.</p></div>
            <button className="jid-button primary" onClick={() => setTab("ingest")}>＋ Add offer</button>
          </div>
          <div className="jid-stats">
            <div><span>Total offers</span><strong>{offers?.total ?? "—"}</strong></div>
            <div><span>Current page</span><strong>{offers?.items.length ?? "—"}</strong></div>
            <div><span>Companies tracked</span><strong>{companies.length}</strong></div>
            <div><span>Page</span><strong>{page + 1} / {pages}</strong></div>
          </div>
          <div className="jid-panel jid-filters">
            <label>Company contains<input value={companyFilter} onChange={e => setCompanyFilter(e.target.value)} placeholder="Search company..." /></label>
            <label>Status<input value={statusFilter} onChange={e => setStatusFilter(e.target.value)} placeholder="e.g. completed" /></label>
            <label>Pillar<select value={pillarFilter} onChange={e => setPillarFilter(e.target.value)}><option value="">All pillars</option>{PILLARS.map(([key, label]) => <option key={key} value={key}>{label}</option>)}</select></label>
            <label>Minimum score<select value={minScore} onChange={e => setMinScore(e.target.value)}><option value="">Any score</option>{[1, 2, 3, 4, 5].map(n => <option key={n} value={n}>{n} / 5</option>)}</select></label>
            <label>Page size<select value={limit} onChange={e => setLimit(Number(e.target.value))}>{[10, 25, 50, 100, 200].map(n => <option key={n}>{n}</option>)}</select></label>
          </div>

          <div className="jid-workspace">
            <section className="jid-panel jid-list-panel">
              <div className="jid-panel-title"><strong>Offer registry</strong><span>{offers?.total ?? 0} records</span></div>
              <div className="jid-table-wrap">
                <table className="jid-table">
                  <thead><tr><th>Position</th><th>Company</th><th>Status</th><th>Strength</th><th>Created</th><th /></tr></thead>
                  <tbody>
                    {offers?.items.map(offer => (
                      <tr key={offer.id} className={selectedOffer?.id === offer.id ? "selected" : ""}>
                        <td><button className="jid-link" onClick={() => void openOffer(offer.id)}>{offer.title}</button><small>#{offer.id}</small></td>
                        <td>{offer.company ? <button className="jid-link muted" onClick={() => void openCompany(offer.company!.id)}>{offer.company.name}</button> : "—"}</td>
                        <td><span className={`jid-status ${offer.status.toLowerCase()}`}>{offer.status}</span></td>
                        <td>{scoreLabel(offer.avg_strength_score)}</td>
                        <td>{dateLabel(offer.created_at)}</td>
                        <td><button className="jid-icon-button" title="Open offer" onClick={() => void openOffer(offer.id)}>↗</button></td>
                      </tr>
                    ))}
                    {!offers?.items.length && <tr><td colSpan={6} className="jid-empty">No offers found. Try changing the filters or ingest a Markdown posting.</td></tr>}
                  </tbody>
                </table>
              </div>
              <div className="jid-pagination"><span>Showing {offers?.items.length ?? 0} of {offers?.total ?? 0}</span><div><button disabled={page === 0 || busy} onClick={() => setPage(p => p - 1)}>← Previous</button><b>{page + 1} / {pages}</b><button disabled={page + 1 >= pages || busy} onClick={() => setPage(p => p + 1)}>Next →</button></div></div>
            </section>

            <aside className="jid-panel jid-detail-panel">
              {!selectedOffer ? <div className="jid-empty-state"><span>◫</span><strong>Select an offer</strong><p>Choose a record to inspect its company, five-pillar analysis, NLP entities and ecosystem.</p></div> : (
                <>
                  <div className="jid-panel-title"><div><span className="jid-eyebrow">OFFER #{selectedOffer.id}</span><h2>{selectedOffer.title}</h2></div><button className="jid-icon-button" onClick={() => setSelectedOffer(null)}>×</button></div>
                  <div className="jid-detail-meta"><span className={`jid-status ${selectedOffer.status.toLowerCase()}`}>{selectedOffer.status}</span><span>{dateLabel(selectedOffer.created_at)}</span></div>
                  {selectedOffer.company && <button className="jid-company-chip" onClick={() => void openCompany(selectedOffer.company!.id)}>▦ {selectedOffer.company.name} · View profile ↗</button>}
                  {selectedOffer.error_message && <div className="jid-alert error">{selectedOffer.error_message}</div>}
                  <div className="jid-inline-actions">
                    <label className="jid-check"><input type="checkbox" checked={includeMarkdown} onChange={e => setIncludeMarkdown(e.target.checked)} /> Include Markdown</label>
                    <button className="jid-button" disabled={busy} onClick={() => void openOffer(selectedOffer.id)}>Reload</button>
                    <button className="jid-button" disabled={busy} onClick={reprocess}>↻ Reprocess</button>
                  </div>
                  <h3>Five-pillar assessment</h3>
                  <div className="jid-pillar-grid">
                    {PILLARS.map(([key, label]) => {
                      const insight = selectedOffer.pillars?.[key];
                      return <div className="jid-pillar" key={key}><div><strong>{label}</strong><b>{insight ? `${insight.strength_score}/5` : "—"}</b></div>{insight ? <><p>{insight.summary}</p><div className="jid-score-track"><i style={{ width: `${insight.strength_score * 20}%` }} /></div>{insight.red_flags_or_gaps.length > 0 && <small className="jid-warning">Gaps: {insight.red_flags_or_gaps.join(" · ")}</small>}</> : <p className="jid-muted">No pillar assessment available.</p>}</div>;
                    })}
                  </div>
                  <h3>NLP entities <span className="jid-count">{selectedOffer.nlp_entities.length}</span></h3>
                  <div className="jid-tags">{selectedOffer.nlp_entities.map(entity => <span key={entity.id} title={`Score: ${entity.score ?? "N/A"}`}><b>{entity.label}</b> {entity.text}</span>)}</div>
                  <h3>Ecosystem signals <span className="jid-count">{selectedOffer.ecosystem.length}</span></h3>
                  <div className="jid-inline-actions">
                    <select value={relationType} onChange={e => setRelationType(e.target.value)}><option value="">All relations</option>{["PARTNER", "COMPETITOR", "VENDOR", "CLIENT_DOMAIN"].map(x => <option key={x}>{x}</option>)}</select>
                    <select value={sourceType} onChange={e => setSourceType(e.target.value)}><option value="">All sources</option>{["EXPLICIT_NLP", "EXPLICIT_LLM", "INFERRED_LLM"].map(x => <option key={x}>{x}</option>)}</select>
                    <button className="jid-button" onClick={loadEcosystem}>Load filtered</button>
                  </div>
                  {(ecosystem.length ? ecosystem : selectedOffer.ecosystem).map(item => <div className="jid-ecosystem-row" key={item.id}><div><strong>{item.entity_name}</strong><small>{item.source_type}</small></div><span>{item.relation_type}</span>{item.confidence != null && <b>{item.confidence.toFixed(3)}</b>}</div>)}
                  <h3>Dossier</h3>
                  <div className="jid-inline-actions"><select value={dossierFormat} onChange={e => setDossierFormat(e.target.value as "markdown" | "json")}><option value="markdown">Markdown</option><option value="json">JSON</option></select><button className="jid-button primary" disabled={busy} onClick={generateDossier}>Generate</button><button className="jid-button" disabled={busy} onClick={downloadDossier}>↓ Download</button></div>
                  {dossier && <pre className="jid-dossier">{dossier}</pre>}
                  {selectedOffer.raw_markdown && <details className="jid-raw"><summary>Source Markdown</summary><pre>{selectedOffer.raw_markdown}</pre></details>}
                  <details className="jid-raw"><summary>Frontmatter & metadata</summary><pre>{JSON.stringify({ frontmatter: selectedOffer.frontmatter, model_used: selectedOffer.model_used, content_hash: selectedOffer.content_hash, source_filename: selectedOffer.source_filename, has_dossier: selectedOffer.has_dossier }, null, 2)}</pre></details>
                </>
              )}
            </aside>
          </div>
        </section>
      )}

      {tab === "companies" && (
        <section className="jid-content">
          <div className="jid-section-heading"><div><span className="jid-eyebrow">COMPANY AWARENESS</span><h1>Company intelligence</h1><p>Explore company profiles, offer coverage and shared ecosystem entities.</p></div></div>
          <div className="jid-company-layout">
            <section className="jid-panel"><div className="jid-panel-title"><strong>Tracked companies</strong><span>{companies.length} companies</span></div>
              {companies.map(company => <button className={`jid-company-row ${selectedCompany?.company.id === company.id ? "active" : ""}`} key={company.id} onClick={() => void openCompany(company.id)}><span className="jid-company-avatar">{company.name.slice(0, 1).toUpperCase()}</span><span><strong>{company.name}</strong><small>{company.industry || "Industry not specified"} · {company.headquarters || "HQ not specified"}</small></span><b>{company.offer_count} offers</b></button>)}
              {!companies.length && <p className="jid-empty">No companies available.</p>}
            </section>
            <section className="jid-panel">
              {!selectedCompany ? <div className="jid-empty-state"><span>▦</span><strong>Select a company</strong><p>Company profile and related-company intelligence will appear here.</p></div> : <>
                <span className="jid-eyebrow">COMPANY PROFILE · #{selectedCompany.company.id}</span><h2>{selectedCompany.company.name}</h2><p className="jid-muted">{selectedCompany.company.industry || "Industry not specified"} · {selectedCompany.company.headquarters || "Headquarters not specified"}</p>
                <div className="jid-stats compact"><div><span>Total offers</span><strong>{selectedCompany.offers_total}</strong></div><div><span>Completed</span><strong>{selectedCompany.offers_completed}</strong></div><div><span>Ecosystem signals</span><strong>{selectedCompany.ecosystem.length}</strong></div></div>
                <h3>Pillar aggregates</h3>{selectedCompany.pillars.map(p => <div className="jid-aggregate" key={p.pillar}><div><strong>{pretty(p.pillar)}</strong><b>{scoreLabel(p.avg_strength_score)}</b></div><p>{p.latest_summary || "No summary available."}</p><small>{p.offers_scored} offers scored</small></div>)}
                <h3>Company ecosystem</h3>{selectedCompany.ecosystem.map((item, i) => <div className="jid-ecosystem-row" key={`${item.entity_name}-${i}`}><div><strong>{item.entity_name}</strong><small>{item.source_types.join(", ")}</small></div><span>{item.relation_type}</span><b>{item.mentions} mentions</b></div>)}
                <h3>Related companies</h3>{related.map(item => <div className="jid-related" key={item.company.id}><div><strong>{item.company.name}</strong><small>{item.shared_entities.map(e => e.entity_name).join(" · ")}</small></div><b>{item.shared_count} shared</b><button className="jid-link" onClick={() => void openCompany(item.company.id)}>Open ↗</button></div>)}
                <h3>Company offers</h3>{selectedCompany.offers.map(offer => <button className="jid-offer-row" key={offer.id} onClick={() => { setTab("offers"); void openOffer(offer.id); }}><span>{offer.title}</span><small>{offer.status} · {scoreLabel(offer.avg_strength_score)}</small></button>)}
              </>}
            </section>
          </div>
        </section>
      )}

      {tab === "ingest" && (
        <section className="jid-content">
          <div className="jid-section-heading"><div><span className="jid-eyebrow">DATA PIPELINE</span><h1>Ingest job offers</h1><p>Submit a Markdown job posting for NLP extraction and company analysis.</p></div></div>
          <div className="jid-ingest-grid">
            <section className="jid-panel jid-ingest-card"><div className="jid-ingest-icon">↑</div><h2>Upload Markdown file</h2><p>Send a <code>.md</code> job posting using multipart form data.</p>
              <label className="jid-field">Markdown file<input type="file" accept=".md,text/markdown,text/plain" onChange={e => setFile(e.target.files?.[0] ?? null)} /></label>
              <label className="jid-field">Company hint <span>Optional</span><input value={companyHint} onChange={e => setCompanyHint(e.target.value)} placeholder="Company name" /></label>
              {file && <div className="jid-file-preview">▤ {file.name} · {(file.size / 1024).toFixed(1)} KB</div>}
              <button className="jid-button primary wide" disabled={busy || !file} onClick={ingestFile}>{busy ? "Submitting..." : "Upload & ingest"}</button>
            </section>
            <section className="jid-panel jid-ingest-card"><div className="jid-ingest-icon">✎</div><h2>Paste raw Markdown</h2><p>Send a JSON request with title, markdown and optional company hint.</p>
              <label className="jid-field">Offer title <span>Optional</span><input value={rawTitle} onChange={e => setRawTitle(e.target.value)} placeholder="Senior Backend Engineer" /></label>
              <label className="jid-field">Company hint <span>Optional</span><input value={companyHint} onChange={e => setCompanyHint(e.target.value)} placeholder="Company name" /></label>
              <label className="jid-field">Markdown content<textarea className="jid-markdown-input" value={rawMarkdown} onChange={e => setRawMarkdown(e.target.value)} placeholder={"# Position title\\n\\nPaste the complete job posting here..."} /></label>
              <button className="jid-button primary wide" disabled={busy || !rawMarkdown.trim()} onClick={ingestRaw}>{busy ? "Submitting..." : "Submit raw Markdown"}</button>
            </section>
          </div>
          <div className="jid-api-note"><strong>Pipeline note</strong><span>Both ingestion endpoints return HTTP 202 with an offer ID, status and title. Refresh the Offers registry to inspect processing results.</span></div>
        </section>
      )}
      {busy && <div className="jid-busy"><i /> Working…</div>}
      <footer className="jid-footer"><span>Job Offer Intelligence & Company Awareness</span><span>REST API · v1 · {API_BASE_URL}</span></footer>
    </main>
  );
}
