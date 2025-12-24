-- Migration: 005_AddManualOverrideToFindings
-- Description: Adds ManualOverride fields to AssetFindings table to protect manually verified findings from scan overwrites
-- Date: 2025-12-17

-- Add ManualOverride columns to AssetFindings
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('AssetFindings') AND name = 'ManualOverride')
BEGIN
    ALTER TABLE AssetFindings ADD ManualOverride BIT NOT NULL DEFAULT 0;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('AssetFindings') AND name = 'ManualOverrideDate')
BEGIN
    ALTER TABLE AssetFindings ADD ManualOverrideDate DATETIME2 NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('AssetFindings') AND name = 'ManualOverrideBy')
BEGIN
    ALTER TABLE AssetFindings ADD ManualOverrideBy NVARCHAR(100) NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('AssetFindings') AND name = 'ManualOverrideReason')
BEGIN
    ALTER TABLE AssetFindings ADD ManualOverrideReason NVARCHAR(1000) NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('AssetFindings') AND name = 'STPTestCaseId')
BEGIN
    ALTER TABLE AssetFindings ADD STPTestCaseId INT NULL;
END
GO

-- Create index for faster lookups of manually overridden findings
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AssetFindings_ManualOverride' AND object_id = OBJECT_ID('AssetFindings'))
BEGIN
    CREATE INDEX IX_AssetFindings_ManualOverride ON AssetFindings (ManualOverride) WHERE ManualOverride = 1;
END
GO

-- Create index for STP test case lookups
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AssetFindings_STPTestCaseId' AND object_id = OBJECT_ID('AssetFindings'))
BEGIN
    CREATE INDEX IX_AssetFindings_STPTestCaseId ON AssetFindings (STPTestCaseId) WHERE STPTestCaseId IS NOT NULL;
END
GO

PRINT 'Migration 005_AddManualOverrideToFindings completed successfully';
