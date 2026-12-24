import { Route, Routes } from "react-router-dom";
import Navbar from "@/components/Navbar";
import FeedPage from "@/pages/FeedPage";
import ProjectPage from "@/pages/ProjectPage";
import IngestPage from "@/pages/IngestPage";
import JobsPage from "@/pages/JobsPage";
import JobIntelligenceDashboard from "./pages/JobIntelPage";

export default function App() {
  return (
    <div className="min-h-screen bg-paper">
      <Navbar />
      <main>
        <Routes>
          <Route path="/" element={<FeedPage />} />
          <Route path="/projects/:projectId" element={<ProjectPage />} />
          <Route path="/ingest" element={<IngestPage />} />
          <Route path="/jobs" element={<JobsPage />} />
          <Route path="/jobs-intel" element={<JobIntelligenceDashboard />} />
        </Routes>
      </main>
    </div>
  );
}
