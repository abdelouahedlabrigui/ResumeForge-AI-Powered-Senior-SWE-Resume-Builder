"""Application settings (loaded from environment / .env)."""
from functools import lru_cache

from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    model_config = SettingsConfigDict(env_file=".env", env_file_encoding="utf-8", extra="ignore")

    # SQL Server 2022 via pyodbc (ODBC Driver 18)
    sqlserver_dsn: str = (
        "mssql+pyodbc://sa:rootROOT10.!@10.42.0.243:1433/resume_db"
        "?driver=ODBC+Driver+17+for+SQL+Server&TrustServerCertificate=yes"
    )

    # Ollama gateway (cloud model reached through the local daemon)
    ollama_base_url: str = "http://localhost:11434"
    ollama_model: str = "gemma4:31b-cloud"
    ollama_timeout: float = 180.0
    ollama_max_retries: int = 4

    # Local CPU NER
    ner_model: str = "dslim/bert-base-NER"
    ner_enabled: bool = True
    ner_min_score: float = 0.7

    auto_create_tables: bool = True
    max_upload_bytes: int = 1_000_000
    cors_origins: list[str] = ["*"]


@lru_cache
def get_settings() -> Settings:
    return Settings()
