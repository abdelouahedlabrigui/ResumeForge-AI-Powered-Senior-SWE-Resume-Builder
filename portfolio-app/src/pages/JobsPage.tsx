import { useEffect, useState } from "react";
import {
  AlertCircle,
  ChevronLeft,
  ChevronRight,
  Loader2,
  RefreshCw,
  Search,
} from "lucide-react";
import { jobsApi } from "@/api/client";
import type { DistinctFilters, Job, SearchAndSaveRequest } from "@/types";
import JobResultCard from "@/components/JobResultCard";

const emptySearch: SearchAndSaveRequest = {
  engine_name: "google_jobs",
  q: "AI Engineer",
  location: "Rabat",
  language: "en",
  country: "ma",
};
const jobsPerPage = 10;

function Select({
  label,
  value,
  onChange,
  options,
}: {
  label: string;
  value: string;
  onChange: (v: string) => void;
  options: string[];
}) {
  return (
    <label className="block text-[13px] text-slate">
      {label}
      <select
        value={value}
        onChange={(e) => onChange(e.target.value)}
        className="mt-1 block w-full border border-line bg-white px-3 py-2 text-[14px] text-ink"
      >
        <option value="">Any</option>
        {options.map((o) => (
          <option key={o} value={o}>
            {o}
          </option>
        ))}
      </select>
    </label>
  );
}

export default function JobsPage() {
  const [filters, setFilters] = useState<DistinctFilters | null>(null);
  const [filtersError, setFiltersError] = useState<string | null>(null);

  const [saveForm, setSaveForm] = useState<SearchAndSaveRequest>(emptySearch);
  const [saving, setSaving] = useState(false);
  const [saveMessage, setSaveMessage] = useState<string | null>(null);

  const [title, setTitle] = useState("");
  const [company, setCompany] = useState("");
  const [location, setLocation] = useState("");
  const [jobs, setJobs] = useState<Job[] | null>(null);
  const [jobsPage, setJobsPage] = useState(1);
  const [searching, setSearching] = useState(false);
  const [searchError, setSearchError] = useState<string | null>(null);

  const loadFilters = () => {
    jobsApi
      .distinctFilters()
      .then(setFilters)
      .catch((err) => setFiltersError(err.message));
  };

  useEffect(loadFilters, []);

  const runSearchAndSave = async () => {
    setSaving(true);
    setSaveMessage(null);
    try {
      const res = await jobsApi.searchAndSave(saveForm);
      setSaveMessage(
        `Fetched ${res.fetched}, saved ${res.new_saved} new listing${
          res.new_saved === 1 ? "" : "s"
        }.`
      );
      loadFilters();
    } catch (err) {
      setSaveMessage(
        err instanceof Error ? `Search failed: ${err.message}` : "Search failed"
      );
    } finally {
      setSaving(false);
    }
  };

  const runSearch = async () => {
    setSearching(true);
    setSearchError(null);
    try {
      const res = await jobsApi.searchJobs({
        title: title || undefined,
        company_name: company || undefined,
        location: location || undefined,
      });
      setJobs(res.jobs);
      setJobsPage(1);
    } catch (err) {
      setSearchError(err instanceof Error ? err.message : "Search failed");
    } finally {
      setSearching(false);
    }
  };

  const pageCount = Math.ceil((jobs?.length ?? 0) / jobsPerPage);
  const pageJobs = jobs?.slice(
    (jobsPage - 1) * jobsPerPage,
    jobsPage * jobsPerPage
  );

  return (
    <div className="mx-auto grid max-w-5xl grid-cols-1 gap-10 px-6 py-10 lg:grid-cols-[300px_1fr]">
      <aside className="space-y-6">
        <div className="border border-line bg-white/40 p-5">
          <h2 className="font-display text-[16px] font-medium text-pine">
            Fetch new listings
          </h2>
          <div className="mt-3 space-y-3">
            <label className="block text-[13px] text-slate">
              Search term
              <input
                value={saveForm.q}
                onChange={(e) =>
                  setSaveForm((f) => ({ ...f, q: e.target.value }))
                }
                className="mt-1 block w-full border border-line bg-white px-3 py-2 text-[14px] text-ink"
              />
            </label>
            <label className="block text-[13px] text-slate">
              Location
              <input
                value={saveForm.location}
                onChange={(e) =>
                  setSaveForm((f) => ({ ...f, location: e.target.value }))
                }
                className="mt-1 block w-full border border-line bg-white px-3 py-2 text-[14px] text-ink"
              />
            </label>
            <div className="grid grid-cols-2 gap-2">
              <label className="block text-[13px] text-slate">
                Language
                <input
                  value={saveForm.language}
                  onChange={(e) =>
                    setSaveForm((f) => ({ ...f, language: e.target.value }))
                  }
                  className="mt-1 block w-full border border-line bg-white px-3 py-2 text-[14px] text-ink"
                />
              </label>
              <label className="block text-[13px] text-slate">
                Country
                <input
                  value={saveForm.country}
                  onChange={(e) =>
                    setSaveForm((f) => ({ ...f, country: e.target.value }))
                  }
                  className="mt-1 block w-full border border-line bg-white px-3 py-2 text-[14px] text-ink"
                />
              </label>
            </div>
            <button
              type="button"
              onClick={runSearchAndSave}
              disabled={saving}
              className="inline-flex w-full items-center justify-center gap-2 bg-pine px-4 py-2.5 text-[14px] font-medium text-paper hover:opacity-90 disabled:opacity-50"
            >
              {saving ? (
                <Loader2 size={14} className="animate-spin" />
              ) : (
                <RefreshCw size={14} />
              )}
              Fetch &amp; save
            </button>
            {saveMessage && (
              <p className="text-[12.5px] text-slate">{saveMessage}</p>
            )}
          </div>
        </div>

        <div className="border border-line bg-white/40 p-5">
          <h2 className="font-display text-[16px] font-medium text-pine">
            Search saved listings
          </h2>
          {filtersError && (
            <p className="mt-2 flex items-center gap-1.5 text-[12.5px] text-brass2">
              <AlertCircle size={13} />
              {filtersError}
            </p>
          )}
          <div className="mt-3 space-y-3">
            <Select
              label="Title"
              value={title}
              onChange={setTitle}
              options={filters?.titles ?? []}
            />
            <Select
              label="Company"
              value={company}
              onChange={setCompany}
              options={filters?.companies ?? []}
            />
            <Select
              label="Location"
              value={location}
              onChange={setLocation}
              options={filters?.locations ?? []}
            />
            <button
              type="button"
              onClick={runSearch}
              disabled={searching}
              className="inline-flex w-full items-center justify-center gap-2 border border-pine px-4 py-2.5 text-[14px] font-medium text-pine hover:bg-pine hover:text-paper disabled:opacity-50"
            >
              {searching ? (
                <Loader2 size={14} className="animate-spin" />
              ) : (
                <Search size={14} />
              )}
              Search
            </button>
          </div>
        </div>
      </aside>

      <div>
        <h1 className="font-display text-[26px] font-medium text-ink">
          Jobs
        </h1>
        <p className="mt-1 text-[15px] text-slate">
          Pull fresh listings, then filter what's saved.
        </p>

        <div className="mt-6 space-y-4">
          {searchError && (
            <div className="flex items-center gap-2 border border-red-300 bg-red-50 px-4 py-3 text-[14px] text-red-700">
              <AlertCircle size={16} />
              {searchError}
            </div>
          )}
          {jobs === null && !searchError && (
            <p className="border border-dashed border-line py-10 text-center text-[14px] text-slate">
              Choose a filter and search to see saved listings.
            </p>
          )}
          {jobs !== null && jobs.length === 0 && (
            <p className="border border-dashed border-line py-10 text-center text-[14px] text-slate">
              No listings match those filters.
            </p>
          )}
          {jobs !== null && jobs.length > jobsPerPage && (
            <nav
              aria-label="Job results pagination"
              className="flex items-center justify-between border border-line bg-white/40 px-4 py-2 text-[13px] text-slate"
            >
              <span>
                Showing {(jobsPage - 1) * jobsPerPage + 1}–
                {Math.min(jobsPage * jobsPerPage, jobs.length)} of {jobs.length}
              </span>
              <div className="flex items-center gap-2">
                <button
                  type="button"
                  onClick={() => setJobsPage((page) => Math.max(1, page - 1))}
                  disabled={jobsPage === 1}
                  aria-label="Previous page"
                  className="inline-flex items-center gap-1 border border-line px-2 py-1 hover:border-pine disabled:cursor-not-allowed disabled:opacity-40"
                >
                  <ChevronLeft size={14} />
                  Previous
                </button>
                <span>
                  Page {jobsPage} of {pageCount}
                </span>
                <button
                  type="button"
                  onClick={() =>
                    setJobsPage((page) => Math.min(pageCount, page + 1))
                  }
                  disabled={jobsPage === pageCount}
                  aria-label="Next page"
                  className="inline-flex items-center gap-1 border border-line px-2 py-1 hover:border-pine disabled:cursor-not-allowed disabled:opacity-40"
                >
                  Next
                  <ChevronRight size={14} />
                </button>
              </div>
            </nav>
          )}
          {pageJobs?.map((job) => (
            <JobResultCard key={job.id} job={job} />
          ))}
        </div>
      </div>
    </div>
  );
}
