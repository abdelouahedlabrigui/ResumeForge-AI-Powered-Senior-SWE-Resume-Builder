interface SkillTagProps {
  name: string;
}

export default function SkillTag({ name }: SkillTagProps) {
  return (
    <span className="inline-flex items-center rounded-full border border-brass/40 bg-brass/10 px-2.5 py-0.5 text-[12.5px] font-medium text-brass2">
      {name}
    </span>
  );
}
