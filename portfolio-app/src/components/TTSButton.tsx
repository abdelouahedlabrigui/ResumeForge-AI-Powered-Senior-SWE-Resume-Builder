import { useEffect, useState } from "react";
import { Loader2, Pause, Volume2 } from "lucide-react";
import { TTS_LANGUAGES, useTTS } from "@/hooks/useTTS";

interface TTSButtonProps {
  text: string;
  label?: string;
  onSentenceChange?: (index: number | null) => void;
}

export default function TTSButton({
  text,
  label = "Read aloud",
  onSentenceChange,
}: TTSButtonProps) {
  const [lang, setLang] = useState("en");
  const { status, speak, togglePause, activeSentenceIndex } = useTTS({
    lang,
    volume: 1,
    rate: 1.7,
  });

  useEffect(() => {
    onSentenceChange?.(activeSentenceIndex);
  }, [activeSentenceIndex, onSentenceChange]);

  const onClick = () => {
    if (status === "idle" || status === "error") {
      speak(text);
    } else {
      togglePause();
    }
  };

  return (
    <div className="inline-flex items-center gap-2">
      <button
        type="button"
        onClick={onClick}
        className="inline-flex items-center gap-1.5 rounded-full border border-line px-3 py-1 text-[13px] text-slate transition-colors hover:border-pine hover:text-pine"
      >
        {status === "loading" ? (
          <Loader2 size={14} className="animate-spin" />
        ) : status === "playing" ? (
          <Pause size={14} />
        ) : (
          <Volume2 size={14} />
        )}
        <span>
          {status === "loading"
            ? "Loading…"
            : status === "playing"
            ? "Pause"
            : status === "paused"
            ? "Resume"
            : status === "error"
            ? "Try again"
            : label}
        </span>
      </button>

      <label className="inline-flex items-center gap-1 text-[12.5px] text-slate">
        <span className="sr-only">Speech language</span>
        <select
          value={lang}
          onChange={(event) => setLang(event.target.value)}
          aria-label="Speech language"
          className="rounded-full border border-line bg-transparent px-2 py-1 text-[12.5px] text-slate focus:border-pine focus:outline-none"
        >
          {TTS_LANGUAGES.map(({ code, label: languageLabel }) => (
            <option key={code} value={code}>
              {languageLabel}
            </option>
          ))}
        </select>
      </label>
    </div>
  );
}
