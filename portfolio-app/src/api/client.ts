import type {
  DistinctFilters,
  IngestResponse,
  Project,
  SearchAndSaveRequest,
  SearchAndSaveResponse,
  SearchJobsResponse,
} from "@/types";

// Requests are sent to relative paths (/api, /jobs, /tts) which vite.config.ts
// proxies to the real hosts in dev. Point your own reverse proxy the same
// way for a production build.

async function request<T>(url: string, init?: RequestInit): Promise<T> {
  const res = await fetch(url, {
    headers: { accept: "application/json", ...(init?.headers ?? {}) },
    ...init,
  });
  if (!res.ok) {
    const body = await res.text().catch(() => "");
    throw new Error(`${res.status} ${res.statusText}: ${body.slice(0, 300)}`);
  }
  return res.json() as Promise<T>;
}

export const ledgerApi = {
  ingestFile(file: File): Promise<IngestResponse> {
    const form = new FormData();
    form.append("file", file, file.name);
    return request<IngestResponse>("http://10.42.0.243:8200/api/ingest", {
      method: "POST",
      body: form,
    });
  },

  listProjects(): Promise<Project[]> {
    return request<Project[]>("http://10.42.0.243:8200/api/projects");
  },

  getProject(projectId: number): Promise<Project> {
    return request<Project>(`http://10.42.0.243:8200/api/projects/${projectId}`);
  },
};

export const jobsApi = {
  searchAndSave(payload: SearchAndSaveRequest): Promise<SearchAndSaveResponse> {
    return request<SearchAndSaveResponse>("http://10.42.0.243:8100/jobs/search-and-save", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload),
    });
  },

  distinctFilters(): Promise<DistinctFilters> {
    return request<DistinctFilters>("http://10.42.0.243:8100/jobs/filters/distinct");
  },

  searchJobs(params: {
    title?: string;
    company_name?: string;
    location?: string;
  }): Promise<SearchJobsResponse> {
    const qs = new URLSearchParams();
    if (params.title) qs.set("title", params.title);
    if (params.company_name) qs.set("company_name", params.company_name);
    if (params.location) qs.set("location", params.location);
    return request<SearchJobsResponse>(`http://10.42.0.243:8100/jobs/search-jobs?${qs.toString()}`);
  },
};
