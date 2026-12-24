import { NavLink } from "react-router-dom";
import { BookMarked, Briefcase, UploadCloud, Brain } from "lucide-react";

const linkBase =
  "flex items-center gap-1.5 text-[14px] transition-colors px-3 py-1.5 rounded-full";

export default function Navbar() {
  return (
    <header className="sticky top-0 z-10 border-b border-line bg-paper/90 backdrop-blur">
      <div className="mx-auto flex max-w-5xl items-center justify-between px-6 py-3">
        <NavLink to="/" className="flex items-center gap-2">
          <span className="flex h-7 w-7 items-center justify-center rounded-md bg-pine font-display text-[15px] font-medium text-paper">
            L
          </span>
          <span className="font-display text-[19px] font-medium text-ink">
            Ledger
          </span>
        </NavLink>

        <nav className="flex items-center gap-1">
          <NavLink
            to="/"
            end
            className={({ isActive }) =>
              `${linkBase} ${
                isActive ? "bg-pine text-paper" : "text-slate hover:bg-pine/5"
              }`
            }
          >
            <BookMarked size={15} />
            Feed
          </NavLink>
          <NavLink
            to="/ingest"
            className={({ isActive }) =>
              `${linkBase} ${
                isActive ? "bg-pine text-paper" : "text-slate hover:bg-pine/5"
              }`
            }
          >
            <UploadCloud size={15} />
            Ingest
          </NavLink>
          <NavLink
            to="/jobs"
            className={({ isActive }) =>
              `${linkBase} ${
                isActive ? "bg-pine text-paper" : "text-slate hover:bg-pine/5"
              }`
            }
          >
            <Briefcase size={15} />
            Jobs
          </NavLink>
          <NavLink
            to="/jobs-intel"
            className={({ isActive }) =>
              `${linkBase} ${
                isActive ? "bg-pine text-paper" : "text-slate hover:bg-pine/5"
              }`
            }
          >
            <Brain size={15} />
            Jobs Intel
          </NavLink>
        </nav>
      </div>
    </header>
  );
}
