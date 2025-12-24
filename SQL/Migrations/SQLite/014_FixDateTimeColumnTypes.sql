-- =============================================
-- Migration: 014_FixDateTimeColumnTypes
-- Description: Fixes DateTime column types that may have been created as strings (SQLite)
-- Date: 2025-01-23
-- =============================================

BEGIN TRANSACTION;

-- SQLite doesn't have strong typing, but we need to ensure datetime values are stored correctly
-- Check if we need to recreate tables with proper constraints

-- For ScanImportHistory
-- SQLite approach: Create new table with correct schema, copy data, drop old, rename new
CREATE TABLE IF NOT EXISTS ScanImportHistory_New (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AssetId INTEGER NOT NULL,
    ImportDate TEXT NOT NULL,
    ImportedBy TEXT,
    SourceFileName TEXT NOT NULL,
    SourceFilePath TEXT,
    ScanStartTime TEXT NOT NULL,
    ScanEndTime TEXT,
    Hostname TEXT,
    IPAddresses TEXT,
    MACAddress TEXT,
    BenchmarkId TEXT NOT NULL,
    BenchmarkTitle TEXT,
    BenchmarkVersion TEXT,
    STIGId TEXT,
    ReleaseInfo TEXT,
    ProfileId TEXT,
    ProfileTitle TEXT,
    TestSystem TEXT,
    ToolName TEXT,
    ToolVersion TEXT,
    TotalRulesProcessed INTEGER NOT NULL DEFAULT 0,
    FindingsAdded INTEGER NOT NULL DEFAULT 0,
    FindingsUpdated INTEGER NOT NULL DEFAULT 0,
    ProtectedRulesSkipped INTEGER NOT NULL DEFAULT 0,
    SkipReasons TEXT,
    AdminOverrideUsed INTEGER NOT NULL DEFAULT 0,
    AdminOverrideBy TEXT,
    AdminOverrideReason TEXT,
    Notes TEXT,
    FOREIGN KEY (AssetId) REFERENCES Assets(Id) ON DELETE CASCADE
);

-- Copy data from old table if it exists
INSERT OR IGNORE INTO ScanImportHistory_New 
SELECT * FROM ScanImportHistory WHERE EXISTS (SELECT 1 FROM ScanImportHistory LIMIT 1);

-- Drop old table and rename new one
DROP TABLE IF EXISTS ScanImportHistory;
ALTER TABLE ScanImportHistory_New RENAME TO ScanImportHistory;

-- For AssetFindings
CREATE TABLE IF NOT EXISTS AssetFindings_New (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AssetId INTEGER NOT NULL,
    RuleId TEXT NOT NULL,
    VulnId TEXT,
    GroupId TEXT,
    RuleVersion TEXT,
    StigId TEXT,
    LegacyIds TEXT,
    CCIReferences TEXT,
    Result TEXT NOT NULL,
    Severity TEXT,
    CAT TEXT,
    Weight REAL,
    CheckTime TEXT,
    Message TEXT,
    FindingDetails TEXT,
    Comments TEXT,
    SeverityOverride TEXT,
    SeverityJustification TEXT,
    CheckSystem TEXT,
    CheckContentRef TEXT,
    FixId TEXT,
    IsRemediated INTEGER NOT NULL DEFAULT 0,
    RemediatedDate TEXT,
    RemediatedBy TEXT,
    RemediationNotes TEXT,
    ManualOverride INTEGER NOT NULL DEFAULT 0,
    ManualOverrideDate TEXT,
    ManualOverrideBy TEXT,
    ManualOverrideReason TEXT,
    STPTestCaseId INTEGER,
    BenchmarkId TEXT,
    FirstDetectedDate TEXT NOT NULL,
    LastScanDate TEXT NOT NULL,
    LastScanFileName TEXT,
    LastStatusChangeDate TEXT,
    PreviousResult TEXT,
    LastModifiedDate TEXT,
    ModifiedBy TEXT,
    FOREIGN KEY (AssetId) REFERENCES Assets(Id) ON DELETE CASCADE
);

-- Copy data from old table if it exists
INSERT OR IGNORE INTO AssetFindings_New 
SELECT * FROM AssetFindings WHERE EXISTS (SELECT 1 FROM AssetFindings LIMIT 1);

-- Drop old table and rename new one
DROP TABLE IF EXISTS AssetFindings;
ALTER TABLE AssetFindings_New RENAME TO AssetFindings;

-- Recreate indexes
CREATE INDEX IF NOT EXISTS IX_ScanImportHistory_AssetId ON ScanImportHistory(AssetId);
CREATE INDEX IF NOT EXISTS IX_ScanImportHistory_ScanStartTime ON ScanImportHistory(ScanStartTime);
CREATE INDEX IF NOT EXISTS IX_ScanImportHistory_BenchmarkId ON ScanImportHistory(BenchmarkId);

CREATE INDEX IF NOT EXISTS IX_AssetFindings_AssetId ON AssetFindings(AssetId);
CREATE INDEX IF NOT EXISTS IX_AssetFindings_VulnId ON AssetFindings(VulnId);
CREATE INDEX IF NOT EXISTS IX_AssetFindings_Result ON AssetFindings(Result);
CREATE INDEX IF NOT EXISTS IX_AssetFindings_Severity ON AssetFindings(Severity);
CREATE INDEX IF NOT EXISTS IX_AssetFindings_BenchmarkId ON AssetFindings(BenchmarkId);
CREATE INDEX IF NOT EXISTS IX_AssetFindings_LastScanDate ON AssetFindings(LastScanDate);
CREATE UNIQUE INDEX IF NOT EXISTS IX_AssetFindings_AssetId_RuleId ON AssetFindings(AssetId, RuleId);

-- For AssetScans if it exists
CREATE TABLE IF NOT EXISTS AssetScans_New (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AssetId INTEGER NOT NULL,
    Hostname TEXT,
    IPAddresses TEXT,
    MACAddress TEXT,
    TargetIdRef TEXT,
    ScanStartTime TEXT NOT NULL,
    ScanEndTime TEXT,
    TestSystem TEXT,
    ToolName TEXT,
    ToolVersion TEXT,
    BenchmarkId TEXT NOT NULL,
    BenchmarkTitle TEXT,
    BenchmarkVersion TEXT,
    STIGId TEXT,
    ReleaseInfo TEXT,
    ProfileId TEXT,
    ProfileTitle TEXT,
    TotalRules INTEGER NOT NULL DEFAULT 0,
    PassCount INTEGER NOT NULL DEFAULT 0,
    FailCount INTEGER NOT NULL DEFAULT 0,
    NotCheckedCount INTEGER NOT NULL DEFAULT 0,
    NotApplicableCount INTEGER NOT NULL DEFAULT 0,
    ErrorCount INTEGER NOT NULL DEFAULT 0,
    UnknownCount INTEGER NOT NULL DEFAULT 0,
    DefaultScore REAL,
    FlatScore REAL,
    AbsoluteScore REAL,
    ImportDate TEXT NOT NULL,
    ImportedBy TEXT,
    SourceFileName TEXT NOT NULL,
    SourceFilePath TEXT,
    Classification TEXT,
    Notes TEXT,
    LastModifiedDate TEXT,
    ModifiedBy TEXT,
    FOREIGN KEY (AssetId) REFERENCES Assets(Id) ON DELETE CASCADE
);

-- Copy data from old table if it exists
INSERT OR IGNORE INTO AssetScans_New 
SELECT * FROM AssetScans WHERE EXISTS (SELECT 1 FROM AssetScans LIMIT 1);

-- Drop old table and rename new one
DROP TABLE IF EXISTS AssetScans;
ALTER TABLE AssetScans_New RENAME TO AssetScans;

-- Recreate indexes
CREATE INDEX IF NOT EXISTS IX_AssetScans_AssetId ON AssetScans(AssetId);
CREATE INDEX IF NOT EXISTS IX_AssetScans_ScanStartTime ON AssetScans(ScanStartTime);
CREATE INDEX IF NOT EXISTS IX_AssetScans_BenchmarkId ON AssetScans(BenchmarkId);

COMMIT;

SELECT 'Migration 014_FixDateTimeColumnTypes completed successfully' AS Result;
