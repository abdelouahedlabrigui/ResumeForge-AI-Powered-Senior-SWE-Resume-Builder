

export type CompanyRef = { id: number; name: string; industry?: string | null; headquarters?: string | null };
export type OfferSummary = {
  id: number; title: string; status: string; company?: CompanyRef | null;
  created_at: string; avg_strength_score?: number | null;
};
export type OfferList = { total: number; limit: number; offset: number; items: OfferSummary[] };
export type NlpEntity = { id: number; text: string; label: string; score?: number | null };
export type EcosystemItem = {
  id: number; entity_name: string; relation_type: string; source_type: string;
  confidence?: number | null; context_notes?: string | null;
};
export type PillarInsight = {
  summary: string; signals: string[]; strength_score: number; red_flags_or_gaps: string[];
};
export type Pillars = Partial<Record<
  "culture_and_values" | "work_environment" | "training_and_development" |
  "client_experience" | "innovation_and_growth", PillarInsight | null
>>;
export type OfferDetail = {
  id: number; title: string; status: string; error_message?: string | null;
  company?: CompanyRef | null; source_filename?: string | null; content_hash: string;
  frontmatter: Record<string, unknown>; created_at: string; pillars?: Pillars | null;
  model_used?: string | null; has_dossier: boolean; ecosystem: EcosystemItem[];
  nlp_entities: NlpEntity[]; raw_markdown?: string | null;
};
export type Company = CompanyRef & { offer_count: number };
export type CompanyProfile = {
  company: CompanyRef; offers_total: number; offers_completed: number;
  offers: OfferSummary[];
  pillars: Array<{
    pillar: string; offers_scored: number; avg_strength_score?: number | null;
    latest_summary?: string | null; top_signals: string[]; red_flags_or_gaps: string[];
  }>;
  ecosystem: Array<{
    entity_name: string; relation_type: string; mentions: number;
    source_types: string[]; sample_notes?: string[];
  }>;
};
export type RelatedCompany = {
  company: CompanyRef; shared_count: number;
  shared_entities: Array<{ entity_name: string; relation_types: string[] }>;
};
export type IngestResponse = { job_offer_id: number; status: string; title: string };
export type Tab = "offers" | "companies" | "ingest";