import type { Project } from "@/types";

interface AtAGlanceProps {
  projects: Project[];
}

export default function AtAGlance({ projects }: AtAGlanceProps) {
  const skillCounts = new Map<string, number>();
  projects.forEach((p) =>
    p.skills.forEach((s) =>
      skillCounts.set(s.skill_name, (skillCounts.get(s.skill_name) ?? 0) + 1)
    )
  );
  const topSkills = [...skillCounts.entries()]
    .sort((a, b) => b[1] - a[1])
    .slice(0, 8);

  const experienceCount = projects.reduce(
    (sum, p) => sum + p.experiences.length,
    0
  );

  return (
    <aside className="sticky top-20 space-y-6">
      <div className="border border-line bg-white/40 p-5">
        <h3 className="font-display text-[16px] font-medium text-pine">
          At a glance
        </h3>
        <dl className="mt-3 space-y-2 text-[14px]">
          <div className="flex items-center justify-between">
            <dt className="text-slate">Projects logged</dt>
            <dd className="font-mono text-ink">{projects.length}</dd>
          </div>
          <div className="flex items-center justify-between">
            <dt className="text-slate">Distinct skills</dt>
            <dd className="font-mono text-ink">{skillCounts.size}</dd>
          </div>
          <div className="flex items-center justify-between">
            <dt className="text-slate">Experience entries</dt>
            <dd className="font-mono text-ink">{experienceCount}</dd>
          </div>
        </dl>
      </div>

      {topSkills.length > 0 && (
        <div className="border border-line bg-white/40 p-5">
          <h3 className="font-display text-[16px] font-medium text-pine">
            Recurring skills
          </h3>
          <ul className="mt-3 space-y-1.5">
            {topSkills.map(([name, count]) => (
              <li
                key={name}
                className="flex items-center justify-between text-[13.5px] text-ink/80"
              >
                <span>{name}</span>
                <span className="font-mono text-slate">{count}</span>
              </li>
            ))}
          </ul>
        </div>
      )}
    </aside>
  );
}
