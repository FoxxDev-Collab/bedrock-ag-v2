-- Migration: 011_AddImportProtectionFields
-- Description: Adds protection tracking fields to ScanImportHistory for import protection feature
-- Date: 2025-12-22

-- Add ProtectedRulesSkipped column
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('ScanImportHistory') AND name = 'ProtectedRulesSkipped')
BEGIN
    ALTER TABLE ScanImportHistory ADD ProtectedRulesSkipped INT NOT NULL DEFAULT 0;
END
GO

-- Add SkipReasons column
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('ScanImportHistory') AND name = 'SkipReasons')
BEGIN
    ALTER TABLE ScanImportHistory ADD SkipReasons NVARCHAR(MAX) NULL;
END
GO

-- Add AdminOverrideUsed column
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('ScanImportHistory') AND name = 'AdminOverrideUsed')
BEGIN
    ALTER TABLE ScanImportHistory ADD AdminOverrideUsed BIT NOT NULL DEFAULT 0;
END
GO

-- Add AdminOverrideBy column
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('ScanImportHistory') AND name = 'AdminOverrideBy')
BEGIN
    ALTER TABLE ScanImportHistory ADD AdminOverrideBy NVARCHAR(100) NULL;
END
GO

-- Add AdminOverrideReason column
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('ScanImportHistory') AND name = 'AdminOverrideReason')
BEGIN
    ALTER TABLE ScanImportHistory ADD AdminOverrideReason NVARCHAR(MAX) NULL;
END
GO

PRINT 'Migration 011_AddImportProtectionFields completed successfully';
