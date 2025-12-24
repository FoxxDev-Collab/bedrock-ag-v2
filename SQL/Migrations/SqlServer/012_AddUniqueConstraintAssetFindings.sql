-- Migration: 012_AddUniqueConstraintAssetFindings
-- Description: Adds unique constraint to prevent duplicate findings from quarterly imports
-- Date: 2025-12-22

-- Step 1: Clean up existing duplicates (keep the most recently updated one)
;WITH DuplicateCTE AS (
    SELECT Id,
           ROW_NUMBER() OVER (
               PARTITION BY AssetId, VulnId, BenchmarkId
               ORDER BY LastModifiedDate DESC, LastScanDate DESC, Id DESC
           ) AS RowNum
    FROM AssetFindings
    WHERE VulnId IS NOT NULL
)
DELETE FROM AssetFindings
WHERE Id IN (
    SELECT Id FROM DuplicateCTE WHERE RowNum > 1
);

PRINT 'Cleaned up duplicate AssetFindings records';

-- Step 2: Drop existing non-unique index if it exists
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AssetFindings_AssetId_VulnId_BenchmarkId' AND object_id = OBJECT_ID('AssetFindings'))
BEGIN
    DROP INDEX IX_AssetFindings_AssetId_VulnId_BenchmarkId ON AssetFindings;
    PRINT 'Dropped existing non-unique index';
END
GO

-- Step 3: Create unique filtered index (only for non-null VulnIds)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AssetFindings_AssetId_VulnId_BenchmarkId_Unique' AND object_id = OBJECT_ID('AssetFindings'))
BEGIN
    CREATE UNIQUE INDEX IX_AssetFindings_AssetId_VulnId_BenchmarkId_Unique
    ON AssetFindings (AssetId, VulnId, BenchmarkId)
    WHERE VulnId IS NOT NULL;
    PRINT 'Created unique filtered index';
END
GO

PRINT 'Migration 012_AddUniqueConstraintAssetFindings completed successfully';
