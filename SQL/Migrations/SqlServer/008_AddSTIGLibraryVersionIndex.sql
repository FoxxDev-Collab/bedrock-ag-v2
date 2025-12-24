-- Migration: 008_AddSTIGLibraryVersionIndex
-- Description: Adds indexes for version-aware STIG rule storage and benchmark lookups
-- Date: 2025-12-17

-- ==============================================
-- STIGLibrary - Version-aware composite index
-- Allows storing multiple versions of same rule
-- ==============================================
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_STIGLibrary_BenchmarkId_VulnId_Version' AND object_id = OBJECT_ID('STIGLibrary'))
BEGIN
    CREATE INDEX IX_STIGLibrary_BenchmarkId_VulnId_Version ON STIGLibrary (BenchmarkId, VulnId, Version) INCLUDE (Severity, CAT, RuleTitle);
END
GO

-- ==============================================
-- Benchmarks - For version lookups
-- ==============================================
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Benchmarks_BenchmarkId_IsCurrentVersion' AND object_id = OBJECT_ID('Benchmarks'))
BEGIN
    CREATE INDEX IX_Benchmarks_BenchmarkId_IsCurrentVersion ON Benchmarks (BenchmarkId, IsCurrentVersion) INCLUDE (Version, Release, Title);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Benchmarks_BenchmarkId_Version' AND object_id = OBJECT_ID('Benchmarks'))
BEGIN
    CREATE INDEX IX_Benchmarks_BenchmarkId_Version ON Benchmarks (BenchmarkId, Version) INCLUDE (Release, IsCurrentVersion);
END
GO

PRINT 'Migration 008_AddSTIGLibraryVersionIndex completed successfully';
