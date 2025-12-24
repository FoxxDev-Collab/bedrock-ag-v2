-- Migration: 013_MakeEvidenceFileIdNullable
-- Description: Makes EvidenceFileId nullable in GeneratedReports table to allow reports without auto-save to evidence locker
-- Date: 2025-12-23

-- Step 1: Drop the foreign key constraint
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_GeneratedReports_EvidenceFiles_EvidenceFileId')
BEGIN
    ALTER TABLE GeneratedReports DROP CONSTRAINT FK_GeneratedReports_EvidenceFiles_EvidenceFileId;
END
GO

-- Step 2: Alter the column to allow NULL
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('GeneratedReports') AND name = 'EvidenceFileId' AND is_nullable = 0)
BEGIN
    ALTER TABLE GeneratedReports ALTER COLUMN EvidenceFileId INT NULL;
END
GO

-- Step 3: Update any existing records with EvidenceFileId = 0 to NULL (invalid FK references)
UPDATE GeneratedReports SET EvidenceFileId = NULL WHERE EvidenceFileId = 0;
GO

-- Step 4: Recreate the foreign key constraint
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_GeneratedReports_EvidenceFiles_EvidenceFileId')
BEGIN
    ALTER TABLE GeneratedReports ADD CONSTRAINT FK_GeneratedReports_EvidenceFiles_EvidenceFileId
        FOREIGN KEY (EvidenceFileId) REFERENCES EvidenceFiles(Id);
END
GO

PRINT 'Migration 013_MakeEvidenceFileIdNullable completed successfully';
