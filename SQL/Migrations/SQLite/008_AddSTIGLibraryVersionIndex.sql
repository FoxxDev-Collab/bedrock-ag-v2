-- Migration: 008_AddSTIGLibraryVersionIndex
-- Description: Adds indexes for version-aware STIG rule storage and benchmark lookups
-- Date: 2025-12-17

-- STIGLibrary - Version-aware composite index
CREATE INDEX IF NOT EXISTS IX_STIGLibrary_BenchmarkId_VulnId_Version ON STIGLibrary (BenchmarkId, VulnId, Version);

-- Benchmarks - For version lookups
CREATE INDEX IF NOT EXISTS IX_Benchmarks_BenchmarkId_IsCurrentVersion ON Benchmarks (BenchmarkId, IsCurrentVersion);
CREATE INDEX IF NOT EXISTS IX_Benchmarks_BenchmarkId_Version ON Benchmarks (BenchmarkId, Version);
