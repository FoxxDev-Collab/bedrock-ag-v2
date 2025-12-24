-- =============================================
-- Migration: 006_AddBenchmarkVersionTracking
-- Description: Add ImportDate, ImportedBy, and SourceFileName columns to Benchmarks table
-- Date: 2025-12-18
-- =============================================

-- Add ImportDate column to Benchmarks table
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Benchmarks') AND name = 'ImportDate')
BEGIN
    ALTER TABLE Benchmarks ADD ImportDate DATETIME2(7) NOT NULL DEFAULT GETUTCDATE();
END
GO

-- Add ImportedBy column to Benchmarks table
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Benchmarks') AND name = 'ImportedBy')
BEGIN
    ALTER TABLE Benchmarks ADD ImportedBy NVARCHAR(100) NULL;
END
GO

-- Add SourceFileName column to Benchmarks table
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Benchmarks') AND name = 'SourceFileName')
BEGIN
    ALTER TABLE Benchmarks ADD SourceFileName NVARCHAR(500) NULL;
END
GO

-- Create index on ImportDate for performance
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('Benchmarks') AND name = 'IX_Benchmarks_ImportDate')
BEGIN
    CREATE INDEX IX_Benchmarks_ImportDate ON Benchmarks (ImportDate);
END
GO
