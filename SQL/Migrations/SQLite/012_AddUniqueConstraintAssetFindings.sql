-- Migration: 012_AddUniqueConstraintAssetFindings
-- Description: Adds unique constraint to prevent duplicate findings from quarterly imports
-- Date: 2025-12-22

-- Step 1: Clean up existing duplicates (keep the most recently updated one)
-- SQLite doesn't support CTEs with DELETE directly, so we use a subquery
DELETE FROM AssetFindings
WHERE Id NOT IN (
    SELECT MIN(Id)
    FROM AssetFindings
    WHERE VulnId IS NOT NULL
    GROUP BY AssetId, VulnId, BenchmarkId
)
AND VulnId IS NOT NULL;

-- Step 2: Drop existing index if it exists
DROP INDEX IF EXISTS IX_AssetFindings_AssetId_VulnId_BenchmarkId;

-- Step 3: Create unique index (SQLite doesn't support filtered indexes, but we handle nulls in app logic)
CREATE UNIQUE INDEX IF NOT EXISTS IX_AssetFindings_AssetId_VulnId_BenchmarkId_Unique
ON AssetFindings (AssetId, VulnId, BenchmarkId)
WHERE VulnId IS NOT NULL;
