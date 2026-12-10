import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { AlertCircle, Loader2, UploadCloud } from "lucide-react";
import { ledgerApi } from "@/api/client";
import type { Project } from "@/types";
import ProjectCard from "@/components/ProjectCard";
import AtAGlance from "@/components/AtAGlance";

export default function FeedPage() {
  const [projects, setProjects] = useState<Project[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    ledgerApi
      .listProjects()
      .then(setProjects)
      .catch((err) => setError(err.message));
  }, []);

  return (
    <div className="mx-auto grid max-w-5xl grid-cols-1 gap-10 px-6 py-10 lg:grid-cols-[1fr_280px]">
      <div className="max-w-feed">
        <h1 className="font-display text-[30px] font-medium leading-tight text-ink">
          What's been built
        </h1>
        <p className="mt-1 text-[15px] text-slate">
          Every ingested README, in the order it landed.
        </p>

        <div className="mt-8">
          {error && (
            <div className="flex items-center gap-2 border border-brass/40 bg-brass/10 px-4 py-3 text-[14px] text-brass2">
              <AlertCircle size={16} />
              Couldn't load projects: {error}
            </div>
          )}

          {!error && !projects && (
            <div className="flex items-center gap-2 py-10 text-slate">
              <Loader2 size={16} className="animate-spin" />
              Loading projects…
            </div>
          )}

          {projects && projects.length === 0 && (
            <div className="border border-dashed border-line py-14 text-center">
              <p className="text-[15px] text-slate">
                Nothing ingested yet.
              </p>
              <Link
                to="/ingest"
                className="mt-3 inline-flex items-center gap-1.5 text-[14px] font-medium text-pine hover:underline"
              >
                <UploadCloud size={15} />
                Ingest your first README
              </Link>
            </div>
          )}

          {projects &&
            projects
              .slice()
              .sort(
                (a, b) =>
                  new Date(b.created_at).getTime() -
                  new Date(a.created_at).getTime()
              )
              .map((p) => <ProjectCard key={p.project_id} project={p} />)}
        </div>
      </div>

      {projects && projects.length > 0 && <AtAGlance projects={projects} />}
    </div>
  );
}
