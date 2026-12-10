import { Link } from "react-router-dom";
import { FileText, ArrowUpRight } from "lucide-react";
import type { Project } from "@/types";
import SkillTag from "./SkillTag";
import TTSButton from "./TTSButton";

function formatDate(iso: string) {
  return new Date(iso).toLocaleDateString(undefined, {
    year: "numeric",
    month: "short",
    day: "numeric",
  });
}

function excerpt(markdown: string, max = 220) {
  const plain = markdown
    .replace(/```[\s\S]*?```/g, " ")
    .replace(/[#*_`>[\]()]/g, "")
    .replace(/\s+/g, " ")
    .trim();
  return plain.length > max ? plain.slice(0, max).trimEnd() + "…" : plain;
}

interface ProjectCardProps {
  project: Project;
}

export default function ProjectCard({ project }: ProjectCardProps) {
  const speakText = [
    project.project_name,
    excerpt(project.raw_content, 600),
  ].join(". ");

  return (
    <article className="relative border-b border-line py-6 pl-5">
      <span className="absolute left-0 top-6 h-[calc(100%-3rem)] w-[3px] rounded-full bg-pine/15" />

      <div className="flex items-start justify-between gap-3">
        <div>
          <p className="mb-1 flex items-center gap-1.5 text-[12.5px] text-slate">
            <FileText size={13} />
            {project.source_file_name} · {formatDate(project.created_at)}
          </p>
          <Link to={`/projects/${project.project_id}`}>
            <h2 className="font-display text-[22px] font-medium leading-snug text-ink hover:text-pine">
              {project.project_name}
            </h2>
          </Link>
        </div>
        <Link
          to={`/projects/${project.project_id}`}
          className="mt-1 shrink-0 rounded-full border border-line p-1.5 text-slate transition-colors hover:border-pine hover:text-pine"
          aria-label={`Open ${project.project_name}`}
        >
          <ArrowUpRight size={16} />
        </Link>
      </div>

      <p className="mt-2 text-[15px] leading-relaxed text-ink/80">
        {excerpt(project.raw_content)}
      </p>

      {project.skills.length > 0 && (
        <div className="mt-3 flex flex-wrap gap-1.5">
          {project.skills.map((s) => (
            <SkillTag key={s.skill_id} name={s.skill_name} />
          ))}
        </div>
      )}

      <div className="mt-4 flex items-center gap-3">
        <TTSButton text={speakText} />
        {project.experiences.length > 0 && (
          <span className="text-[12.5px] text-slate">
            {project.experiences.length} logged{" "}
            {project.experiences.length === 1 ? "experience" : "experiences"}
          </span>
        )}
      </div>
    </article>
  );
}
