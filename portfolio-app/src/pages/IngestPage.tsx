import { useCallback, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { CheckCircle2, Loader2, UploadCloud, XCircle } from "lucide-react";
import { ledgerApi } from "@/api/client";

type UploadState = "idle" | "uploading" | "done" | "error";

export default function IngestPage() {
  const [file, setFile] = useState<File | null>(null);
  const [state, setState] = useState<UploadState>("idle");
  const [message, setMessage] = useState<string | null>(null);
  const [dragging, setDragging] = useState(false);
  const inputRef = useRef<HTMLInputElement>(null);
  const navigate = useNavigate();

  const chooseFile = useCallback((f: File | null) => {
    setFile(f);
    setState("idle");
    setMessage(null);
  }, []);

  const onDrop = (e: React.DragEvent) => {
    e.preventDefault();
    setDragging(false);
    const dropped = e.dataTransfer.files?.[0];
    if (dropped) chooseFile(dropped);
  };

  const submit = async () => {
    if (!file) return;
    setState("uploading");
    setMessage(null);
    try {
      const res = await ledgerApi.ingestFile(file);
      setState("done");
      setMessage(res.message);
    } catch (err) {
      setState("error");
      setMessage(err instanceof Error ? err.message : "Ingestion failed");
    }
  };

  return (
    <div className="mx-auto max-w-feed px-6 py-10">
      <h1 className="font-display text-[30px] font-medium text-ink">
        Log a project
      </h1>
      <p className="mt-1 text-[15px] text-slate">
        Upload a README and it's parsed into a project, its skills, and its
        experience log.
      </p>

      <div
        onDragOver={(e) => {
          e.preventDefault();
          setDragging(true);
        }}
        onDragLeave={() => setDragging(false)}
        onDrop={onDrop}
        onClick={() => inputRef.current?.click()}
        className={`mt-8 flex cursor-pointer flex-col items-center justify-center gap-2 border-2 border-dashed px-6 py-14 text-center transition-colors ${
          dragging ? "border-pine bg-pine/5" : "border-line"
        }`}
      >
        <UploadCloud size={26} className="text-pine" />
        <p className="text-[15px] text-ink">
          {file ? file.name : "Drop a .md file, or click to browse"}
        </p>
        <p className="text-[12.5px] text-slate">
          Markdown README files only
        </p>
        <input
          ref={inputRef}
          type="file"
          accept=".md,text/markdown"
          className="hidden"
          onChange={(e) => chooseFile(e.target.files?.[0] ?? null)}
        />
      </div>

      <div className="mt-5 flex items-center gap-3">
        <button
          type="button"
          disabled={!file || state === "uploading"}
          onClick={submit}
          className="inline-flex items-center gap-2 bg-pine px-5 py-2.5 text-[14px] font-medium text-paper transition-opacity hover:opacity-90 disabled:cursor-not-allowed disabled:opacity-40"
        >
          {state === "uploading" && (
            <Loader2 size={15} className="animate-spin" />
          )}
          Ingest file
        </button>
        {file && state === "idle" && (
          <button
            type="button"
            onClick={() => chooseFile(null)}
            className="text-[13.5px] text-slate hover:text-ink"
          >
            Clear
          </button>
        )}
      </div>

      {state === "done" && (
        <div className="mt-5 flex items-center gap-2 border border-moss/40 bg-moss/10 px-4 py-3 text-[14px] text-moss">
          <CheckCircle2 size={16} />
          {message}
          <button
            type="button"
            onClick={() => navigate("/")}
            className="ml-auto font-medium underline underline-offset-2"
          >
            View feed
          </button>
        </div>
      )}

      {state === "error" && (
        <div className="mt-5 flex items-center gap-2 border border-red-300 bg-red-50 px-4 py-3 text-[14px] text-red-700">
          <XCircle size={16} />
          {message}
        </div>
      )}
    </div>
  );
}
