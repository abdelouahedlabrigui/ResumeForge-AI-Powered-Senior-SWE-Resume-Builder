```log
sqlalchemy.exc.IntegrityError: (pyodbc.IntegrityError) ('23000', "[23000] [Microsoft][ODBC Driver 17 for SQL Server][SQL Server]Cannot insert duplicate key row in object 'dbo.markdown_file' with unique index 'ix_markdown_file_filename'. The duplicate key value is (README.md). (2601) (SQLParamData)")
[SQL: INSERT INTO markdown_file (filename, raw_content, created_at, updated_at) OUTPUT inserted.file_id VALUES (?, ?, ?, ?)]
[parameters: ('README.md', "# JobDeconstructor\n\nJobDeconstructor is an ASP.NET Core MVC application for building a candidate profile, managing job offers, analyzing job requir ... (5090 characters truncated) ... g the EF model:\n\n```bash\ndotnet ef migrations add <MigrationName>\n```\n\nTo apply migrations manually:\n\n```bash\ndotnet ef database update\n```", datetime.datetime(2026, 12, 10, 20, 17, 20, 877653), datetime.datetime(2026, 12, 10, 20, 17, 20, 877686))]

```