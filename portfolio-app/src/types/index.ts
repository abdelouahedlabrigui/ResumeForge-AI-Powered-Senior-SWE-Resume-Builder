export interface Skill {
  skill_id: number;
  skill_name: string;
  category: string | null;
}

export interface ProjectSkill {
  project_id: number;
  skill_id: number;
  created_at: string;
  skill: Skill;
}

export interface Experience {
  experience_id: number;
  project_id: number;
  description_text: string;
  impact_score: number | null;
  created_at: string;
}

export interface MarkdownFile {
  file_id: number;
  filename: string;
  raw_content: string;
  created_at: string;
  updated_at: string;
}

export interface Project {
  project_id: number;
  project_name: string;
  source_file_name: string;
  raw_content: string;
  created_at: string;
  markdown_file: MarkdownFile;
  experiences: Experience[];
  project_skills: ProjectSkill[];
  skills: Skill[];
}

export interface IngestResponse {
  processed_files: number;
  message: string;
}

export interface JobApplyOption {
  title: string;
  link: string;
}

export interface Job {
  id: number;
  job_id: string;
  title: string;
  company_name: string;
  location: string;
  via: string;
  share_link: string;
  thumbnail: string;
  schedule_type: string;
  source_link: string;
  description: string;
  apply_options: JobApplyOption[];
}

export interface SearchAndSaveRequest {
  engine_name: string;
  q: string;
  location: string;
  language: string;
  country: string;
}

export interface SearchAndSaveResponse {
  status: string;
  fetched: number;
  new_saved: number;
}

export interface DistinctFilters {
  titles: string[];
  companies: string[];
  locations: string[];
}

export interface SearchJobsResponse {
  status: string;
  total_results: number;
  jobs: Job[];
}


