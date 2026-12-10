IF COL_LENGTH('dbo.project', 'description') IS NULL
    ALTER TABLE dbo.project ADD description NVARCHAR(MAX) NULL;

IF COL_LENGTH('dbo.project', 'repository_url') IS NULL
    ALTER TABLE dbo.project ADD repository_url NVARCHAR(2048) NULL;

IF OBJECT_ID('dbo.project_outcome', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.project_outcome (
        outcome_id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        project_id INT NOT NULL,
        content NVARCHAR(MAX) NOT NULL,
        created_at DATETIME2 NOT NULL
            CONSTRAINT DF_project_outcome_created_at DEFAULT GETUTCDATE(),
        CONSTRAINT FK_project_outcome_project
            FOREIGN KEY (project_id) REFERENCES dbo.project(project_id)
            ON DELETE CASCADE
    );
    CREATE INDEX IX_project_outcome_project_id
        ON dbo.project_outcome(project_id);
END;
