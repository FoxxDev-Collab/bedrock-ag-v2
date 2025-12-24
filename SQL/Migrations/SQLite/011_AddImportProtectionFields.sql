-- Migration: 011_AddImportProtectionFields
-- Description: Adds protection tracking fields to ScanImportHistory for import protection feature
-- Date: 2025-12-22

-- Add ProtectedRulesSkipped column
ALTER TABLE ScanImportHistory ADD COLUMN ProtectedRulesSkipped INTEGER NOT NULL DEFAULT 0;

-- Add SkipReasons column
ALTER TABLE ScanImportHistory ADD COLUMN SkipReasons TEXT NULL;

-- Add AdminOverrideUsed column
ALTER TABLE ScanImportHistory ADD COLUMN AdminOverrideUsed INTEGER NOT NULL DEFAULT 0;

-- Add AdminOverrideBy column
ALTER TABLE ScanImportHistory ADD COLUMN AdminOverrideBy TEXT NULL;

-- Add AdminOverrideReason column
ALTER TABLE ScanImportHistory ADD COLUMN AdminOverrideReason TEXT NULL;
