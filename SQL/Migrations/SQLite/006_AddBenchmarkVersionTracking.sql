-- 006_AddBenchmarkVersionTracking.sql
-- Adds version tracking metadata columns to Benchmarks

ALTER TABLE Benchmarks ADD COLUMN ImportDate TEXT NOT NULL DEFAULT (datetime('now'));
ALTER TABLE Benchmarks ADD COLUMN ImportedBy TEXT;
ALTER TABLE Benchmarks ADD COLUMN SourceFileName TEXT;

CREATE INDEX IF NOT EXISTS IX_Benchmarks_ImportDate ON Benchmarks(ImportDate);
