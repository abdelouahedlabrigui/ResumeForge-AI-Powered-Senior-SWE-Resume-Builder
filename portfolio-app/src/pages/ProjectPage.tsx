import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { ArrowLeft, FileText, Loader2 } from "lucide-react";
import { ledgerApi } from "@/api/client";
import type { Project } from "@/types";
import MarkdownView from "@/components/MarkdownView";
import SkillTag from "@/components/SkillTag";
import TTSButton from "@/components/TTSButton";

export default function ProjectPage() {
  const { projectId } = useParams<{ projectId: string }>();
  const [project, setProject] = useState<Project | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!projectId) return;
    setProject(null);
    setError(null);
    ledgerApi
      .getProject(Number(projectId))
      .then(setProject)
      .catch((err) => setError(err.message));
  }, [projectId]);

  if (error) {
    return (
      <div className="mx-auto max-w-feed px-6 py-10 text-[14px] text-red-700">
        Couldn't load this project: {error}
      </div>
    );
  }

  if (!project) {
    return (
      <div className="mx-auto flex max-w-feed items-center gap-2 px-6 py-10 text-slate">
        <Loader2 size={16} className="animate-spin" />
        Loading…
      </div>
    );
  }

  const flatText = [
    project.project_name,
    project.raw_content.replace(/[#*_`>[\]()]/g, ""),
  ].join(". ");

  return (
    <div className="mx-auto max-w-feed px-6 py-10">
      <Link
        to="/"
        className="inline-flex items-center gap-1.5 text-[13.5px] text-slate hover:text-pine"
      >
        <ArrowLeft size={14} />
        Back to feed
      </Link>

      <p className="mt-5 flex items-center gap-1.5 text-[12.5px] text-slate">
        <FileText size={13} />
        {project.source_file_name} ·{" "}
        {new Date(project.created_at).toLocaleDateString(undefined, {
          year: "numeric",
          month: "short",
          day: "numeric",
        })}
      </p>
      <h1 className="mt-1 font-display text-[32px] font-medium leading-tight text-ink">
        {project.project_name}
      </h1>

      {project.skills.length > 0 && (
        <div className="mt-3 flex flex-wrap gap-1.5">
          {project.skills.map((s) => (
            <SkillTag key={s.skill_id} name={s.skill_name} />
          ))}
        </div>
      )}

      <div className="mt-4">
        <TTSButton text={flatText} label="Read this project aloud" />
      </div>

      <div className="mt-8 border-t border-line pt-8">
        <MarkdownView content={project.raw_content} />
      </div>

      {project.experiences.length > 0 && (
        <div className="mt-10 border-t border-line pt-8">
          <h2 className="font-display text-[20px] font-medium text-pine">
            Experience log
          </h2>
          <ul className="mt-4 space-y-4">
            {project.experiences.map((exp) => (
              <li key={exp.experience_id} className="border-l-2 border-brass/50 pl-4">
                <p className="text-[14.5px] leading-relaxed text-ink/85">
                  {exp.description_text}
                </p>
                {exp.impact_score !== null && (
                  <p className="mt-1 text-[12.5px] text-slate">
                    Impact score: {exp.impact_score}
                  </p>
                )}
              </li>
            ))}
          </ul>
        </div>
      )}
    </div>
  );
}
