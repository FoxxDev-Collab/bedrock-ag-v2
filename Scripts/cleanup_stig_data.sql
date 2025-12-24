-- STIG Library Cleanup Script
-- Run this to remove corrupted benchmark data and allow fresh re-import
--
-- WARNING: This will DELETE data! Review the SELECT queries first to confirm what will be deleted.

-- ============================================
-- STEP 1: Review what will be deleted
-- ============================================

-- Show all benchmarks and their rule counts
SELECT
    b.Id,
    b.BenchmarkId,
    b.Title,
    b.Version,
    b.Release,
    b.TotalRules,
    b.ImportDate,
    b.IsCurrentVersion
FROM Benchmarks b
ORDER BY b.BenchmarkId, b.Version, b.Release;

-- Show STIGLibrary rule counts by BenchmarkId, Version, and Release
SELECT
    BenchmarkId,
    Version,
    Release,
    COUNT(*) AS RuleCount
FROM STIGLibrary
GROUP BY BenchmarkId, Version, Release
ORDER BY BenchmarkId, Version, Release;

-- ============================================
-- STEP 2: Delete specific benchmark (MODIFY AS NEEDED)
-- ============================================

-- Option A: Delete ALL data for a specific BenchmarkId (e.g., Windows 11 STIG)
-- Uncomment and modify the BenchmarkId as needed:

/*
-- First, show what will be deleted
SELECT * FROM Benchmarks WHERE BenchmarkId = 'Windows_11_STIG';
SELECT COUNT(*) AS RulesToDelete FROM STIGLibrary WHERE BenchmarkId = 'Windows_11_STIG';

-- Then delete (run these after confirming the above)
DELETE FROM STIGLibrary WHERE BenchmarkId = 'Windows_11_STIG';
DELETE FROM Benchmarks WHERE BenchmarkId = 'Windows_11_STIG';
*/

-- Option B: Delete a specific version only
-- Uncomment and modify as needed:

/*
-- Delete only V2R5 of a benchmark
DELETE FROM STIGLibrary
WHERE BenchmarkId = 'Windows_11_STIG'
  AND Version = '2'
  AND Release = '5';

DELETE FROM Benchmarks
WHERE BenchmarkId = 'Windows_11_STIG'
  AND Version = '2'
  AND Release = '5';
*/

-- ============================================
-- STEP 3: Delete ALL STIG data (NUCLEAR OPTION)
-- ============================================

-- WARNING: This deletes EVERYTHING! Only use if you want to start fresh.

/*
-- Show totals before deletion
SELECT 'Benchmarks' AS TableName, COUNT(*) AS RecordCount FROM Benchmarks
UNION ALL
SELECT 'STIGLibrary', COUNT(*) FROM STIGLibrary;

-- Delete all data
DELETE FROM STIGLibrary;
DELETE FROM Benchmarks;

-- Reset identity seeds (SQL Server)
-- DBCC CHECKIDENT ('STIGLibrary', RESEED, 0);
-- DBCC CHECKIDENT ('Benchmarks', RESEED, 0);
*/

-- ============================================
-- STEP 4: Verify cleanup
-- ============================================

-- Run these after cleanup to verify
SELECT 'Benchmarks' AS TableName, COUNT(*) AS RecordCount FROM Benchmarks
UNION ALL
SELECT 'STIGLibrary', COUNT(*) FROM STIGLibrary;
