-- Migration: 013_MakeEvidenceFileIdNullable
-- Description: Makes EvidenceFileId nullable in GeneratedReports table to allow reports without auto-save to evidence locker
-- Date: 2025-12-23
-- Note: SQLite does not support ALTER COLUMN, so we must recreate the table

-- Step 1: Rename the existing table
ALTER TABLE GeneratedReports RENAME TO GeneratedReports_old;

-- Step 2: Create the new table with nullable EvidenceFileId
CREATE TABLE GeneratedReports (
    Id INTEGER NOT NULL PRIMARY KEY,
    ReportId INTEGER NOT NULL,
    EvidenceFileId INTEGER NULL,
    GeneratedDate TEXT NOT NULL,
    GeneratedBy VARCHAR(256) NOT NULL,
    Status VARCHAR(50) NOT NULL,
    ErrorMessage TEXT,
    Parameters TEXT,
    CONSTRAINT FK_GeneratedReports_EvidenceFiles_EvidenceFileId FOREIGN KEY (EvidenceFileId) REFERENCES EvidenceFiles(Id) ON DELETE RESTRICT,
    CONSTRAINT FK_GeneratedReports_Reports_ReportId FOREIGN KEY (ReportId) REFERENCES Reports(Id) ON DELETE CASCADE
);

-- Step 3: Copy data from old table, converting 0 to NULL for invalid FK references
INSERT INTO GeneratedReports (Id, ReportId, EvidenceFileId, GeneratedDate, GeneratedBy, Status, ErrorMessage, Parameters)
SELECT Id, ReportId, CASE WHEN EvidenceFileId = 0 THEN NULL ELSE EvidenceFileId END, GeneratedDate, GeneratedBy, Status, ErrorMessage, Parameters
FROM GeneratedReports_old;

-- Step 4: Drop the old table
DROP TABLE GeneratedReports_old;

-- Step 5: Recreate indexes
CREATE INDEX IX_GeneratedReports_EvidenceFileId ON GeneratedReports (EvidenceFileId);
CREATE INDEX IX_GeneratedReports_GeneratedBy ON GeneratedReports (GeneratedBy);
CREATE INDEX IX_GeneratedReports_GeneratedDate ON GeneratedReports (GeneratedDate);
CREATE INDEX IX_GeneratedReports_ReportId ON GeneratedReports (ReportId);
CREATE INDEX IX_GeneratedReports_Status ON GeneratedReports (Status);
