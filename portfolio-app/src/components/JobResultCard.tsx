import { ExternalLink, MapPin } from "lucide-react";
import { useCallback, useState } from "react";
import type { Job } from "@/types";
import { normalizeSpeechText, splitIntoSentences } from "@/hooks/useTTS";
import TTSButton from "./TTSButton";

interface JobResultCardProps {
  job: Job;
}

export default function JobResultCard({ job }: JobResultCardProps) {
  const description = normalizeSpeechText(job.description);
  const descriptionSentences = splitIntoSentences(description);
  const intro = `${job.title} at ${job.company_name}, ${job.location}.`;
  const introSentenceCount = splitIntoSentences(intro).length;
  const [activeDescriptionSentence, setActiveDescriptionSentence] = useState<
    number | null
  >(null);
  let descriptionCursor = 0;
  const handleSentenceChange = useCallback(
    (index: number | null) => {
      setActiveDescriptionSentence(
        index !== null && index >= introSentenceCount
          ? index - introSentenceCount
          : null
      );
    },
    [introSentenceCount]
  );

  return (
    <article className="border border-line bg-white/40 p-5">
      <div className="flex items-start gap-3">
        {job.thumbnail && (
          <img
            src={job.thumbnail}
            alt=""
            className="h-10 w-10 shrink-0 rounded-sm border border-line object-cover"
          />
        )}
        <div className="min-w-0 flex-1">
          <h3 className="font-display text-[17px] font-medium leading-snug text-ink">
            {job.title}
          </h3>
          <p className="mt-0.5 text-[13.5px] text-slate">
            {job.company_name} · via {job.via}
          </p>
          <p className="mt-0.5 flex items-center gap-1 text-[12.5px] text-slate">
            <MapPin size={12} />
            {job.location} · {job.schedule_type}
          </p>
        </div>
      </div>

      <p className="mt-3 whitespace-pre-line text-[14px] leading-relaxed text-ink/80">
        {descriptionSentences.map((sentence, index) => {
          const sentenceStart = description.indexOf(sentence, descriptionCursor);
          const leadingWhitespace = description.slice(
            descriptionCursor,
            sentenceStart
          );
          descriptionCursor = sentenceStart + sentence.length;

          return (
            <span key={`${index}-${sentence}`}>
              {leadingWhitespace}
              <span
                className={
                  activeDescriptionSentence === index
                    ? "bg-black text-white"
                    : undefined
                }
              >
                {sentence}
              </span>
            </span>
          );
        })}
        {description.slice(descriptionCursor)}
      </p>

      <div className="mt-4 flex flex-wrap items-center gap-2">
        <TTSButton
          text={`${intro} ${description}`}
          label="Read job"
          onSentenceChange={handleSentenceChange}
        />
        {job.apply_options.map((opt) => (
          <a
            key={opt.link}
            href={opt.link}
            target="_blank"
            rel="noreferrer"
            className="inline-flex items-center gap-1.5 rounded-full bg-pine px-3 py-1 text-[13px] font-medium text-paper hover:opacity-90"
          >
            Apply on {opt.title}
            <ExternalLink size={12} />
          </a>
        ))}
      </div>
    </article>
  );
}
