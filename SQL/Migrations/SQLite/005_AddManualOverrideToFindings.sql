-- Migration: 005_AddManualOverrideToFindings
-- Description: Adds ManualOverride fields to AssetFindings table to protect manually verified findings from scan overwrites
-- Date: 2025-12-17

-- Add ManualOverride column
ALTER TABLE AssetFindings ADD COLUMN ManualOverride INTEGER NOT NULL DEFAULT 0;

-- Add ManualOverrideDate column
ALTER TABLE AssetFindings ADD COLUMN ManualOverrideDate TEXT NULL;

-- Add ManualOverrideBy column
ALTER TABLE AssetFindings ADD COLUMN ManualOverrideBy TEXT NULL;

-- Add ManualOverrideReason column
ALTER TABLE AssetFindings ADD COLUMN ManualOverrideReason TEXT NULL;

-- Add STPTestCaseId column
ALTER TABLE AssetFindings ADD COLUMN STPTestCaseId INTEGER NULL;

-- Create index for faster lookups of manually overridden findings
CREATE INDEX IF NOT EXISTS IX_AssetFindings_ManualOverride ON AssetFindings (ManualOverride);

-- Create index for STP test case lookups
CREATE INDEX IF NOT EXISTS IX_AssetFindings_STPTestCaseId ON AssetFindings (STPTestCaseId);
