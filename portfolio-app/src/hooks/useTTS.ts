import { useCallback, useEffect, useRef, useState } from "react";

export type TTSStatus = "idle" | "loading" | "playing" | "paused" | "error";

export function normalizeSpeechText(text: string) {
  return text
    .replace(/\\r\\n|\\n|\\r/g, "\n")
    .replace(/\r\n?/g, "\n");
}

export function splitIntoSentences(text: string) {
  return (
    normalizeSpeechText(text)
      .match(/[^.!?]+[.!?]+["')\]]*|[^.!?]+/g)
      ?.map((sentence) => sentence.trim())
      .filter(Boolean) ?? []
  );
}

export const TTS_LANGUAGES = [
  { code: "en", label: "English" },
  { code: "es", label: "Spanish" },
  { code: "fr", label: "French" },
  { code: "it", label: "Italian" },
  { code: "pt", label: "Portuguese" },
  { code: "ro", label: "Romanian" },
  { code: "ca", label: "Catalan" },
  { code: "la", label: "Latin" },
] as const;

interface UseTTSOptions {
  lang?: string;
  volume?: number;
  rate?: number;
}

export function useTTS(options: UseTTSOptions = {}) {
  const { lang = "en", volume = 1, rate = 1 } = options;
  const [status, setStatus] = useState<TTSStatus>("idle");
  const [error, setError] = useState<string | null>(null);
  const [activeSentenceIndex, setActiveSentenceIndex] = useState<number | null>(
    null
  );
  const audioRef = useRef<HTMLAudioElement | null>(null);
  const abortRef = useRef<AbortController | null>(null);
  const urlRef = useRef<string | null>(null);

  const cleanup = useCallback(() => {
    if (urlRef.current) {
      URL.revokeObjectURL(urlRef.current);
      urlRef.current = null;
    }
    if (audioRef.current) {
      audioRef.current.pause();
      audioRef.current = null;
    }
  }, []);

  const stop = useCallback(() => {
    abortRef.current?.abort();
    cleanup();
    setActiveSentenceIndex(null);
    setStatus("idle");
  }, [cleanup]);

  const speak = useCallback(
    async (text: string) => {
      const sentences = splitIntoSentences(text);
      if (sentences.length === 0) return;
      stop();
      const abortController = new AbortController();
      abortRef.current = abortController;
      setError(null);
      try {
        for (const [index, sentence] of sentences.entries()) {
          setStatus("loading");
          const response = await fetch("/tts", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            signal: abortController.signal,
            body: JSON.stringify({ text: sentence, lang, volume, rate }),
          });
          if (!response.ok) {
            throw new Error(`TTS request failed (${response.status})`);
          }

          const blob = await response.blob();
          if (abortController.signal.aborted) return;
          const url = URL.createObjectURL(blob);
          urlRef.current = url;
          const audio = new Audio(url);
          audio.volume = Math.min(Math.max(volume, 0), 1);
          audioRef.current = audio;

          await new Promise<void>((resolve, reject) => {
            const finish = () => {
              audio.onended = null;
              audio.onerror = null;
              abortController.signal.removeEventListener("abort", finish);
              resolve();
            };
            audio.onended = finish;
            audio.onerror = () => {
              audio.onended = null;
              abortController.signal.removeEventListener("abort", finish);
              reject(new Error("Playback failed"));
            };
            abortController.signal.addEventListener("abort", finish, {
              once: true,
            });
            audio.play().then(() => {
              if (!abortController.signal.aborted) {
                setActiveSentenceIndex(index);
                setStatus("playing");
              }
            }).catch(reject);
          });
          cleanup();
          if (abortController.signal.aborted) return;
        }
        setActiveSentenceIndex(null);
        setStatus("idle");
      } catch (err) {
        cleanup();
        if ((err as Error).name === "AbortError") {
          setStatus("idle");
          setActiveSentenceIndex(null);
          return;
        }
        setError(err instanceof Error ? err.message : "Could not read this aloud");
        setActiveSentenceIndex(null);
        setStatus("error");
      }
    },
    [lang, volume, rate, stop, cleanup]
  );

  const togglePause = useCallback(() => {
    const audio = audioRef.current;
    if (!audio) return;
    if (audio.paused) {
      audio.play();
      setStatus("playing");
    } else {
      audio.pause();
      setStatus("paused");
    }
  }, []);

  useEffect(() => cleanup, [cleanup]);

  return { status, error, speak, stop, togglePause, activeSentenceIndex };
}
