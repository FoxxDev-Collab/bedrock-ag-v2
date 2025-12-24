-- =============================================
-- Migration: 014_FixDateTimeColumnTypes
-- Description: Fixes DateTime column types that may have been created as strings
-- Date: 2025-01-23
-- =============================================

BEGIN TRANSACTION;

-- Check and fix ScanImportHistory table DateTime columns
IF EXISTS (
    SELECT * FROM sys.columns
    WHERE object_id = OBJECT_ID('ScanImportHistory')
    AND name = 'ScanStartTime'
    AND system_type_id IN (SELECT system_type_id FROM sys.types WHERE name IN ('nvarchar', 'varchar', 'char', 'nchar'))
)
BEGIN
    -- Use dynamic SQL to avoid compile-time column validation
    EXEC sp_executesql N'
        ALTER TABLE ScanImportHistory ADD ScanStartTime_New DATETIME2(7) NULL;

        UPDATE ScanImportHistory
        SET ScanStartTime_New = CASE
            WHEN TRY_CAST(ScanStartTime AS DATETIME2) IS NOT NULL
            THEN CAST(ScanStartTime AS DATETIME2)
            ELSE GETUTCDATE()
        END;

        ALTER TABLE ScanImportHistory DROP COLUMN ScanStartTime;
        EXEC sp_rename ''ScanImportHistory.ScanStartTime_New'', ''ScanStartTime'', ''COLUMN'';
        ALTER TABLE ScanImportHistory ALTER COLUMN ScanStartTime DATETIME2(7) NOT NULL;
    ';
    PRINT 'Fixed ScanImportHistory.ScanStartTime column type';
END
ELSE
BEGIN
    PRINT 'ScanImportHistory.ScanStartTime already has correct type';
END

-- Check and fix ScanEndTime
IF EXISTS (
    SELECT * FROM sys.columns
    WHERE object_id = OBJECT_ID('ScanImportHistory')
    AND name = 'ScanEndTime'
    AND system_type_id IN (SELECT system_type_id FROM sys.types WHERE name IN ('nvarchar', 'varchar', 'char', 'nchar'))
)
BEGIN
    EXEC sp_executesql N'
        ALTER TABLE ScanImportHistory ADD ScanEndTime_New DATETIME2(7) NULL;

        UPDATE ScanImportHistory
        SET ScanEndTime_New = CASE
            WHEN ScanEndTime IS NOT NULL AND TRY_CAST(ScanEndTime AS DATETIME2) IS NOT NULL
            THEN CAST(ScanEndTime AS DATETIME2)
            ELSE NULL
        END;

        ALTER TABLE ScanImportHistory DROP COLUMN ScanEndTime;
        EXEC sp_rename ''ScanImportHistory.ScanEndTime_New'', ''ScanEndTime'', ''COLUMN'';
    ';
    PRINT 'Fixed ScanImportHistory.ScanEndTime column type';
END
ELSE
BEGIN
    PRINT 'ScanImportHistory.ScanEndTime already has correct type';
END

-- Check and fix AssetFindings table DateTime columns
IF EXISTS (
    SELECT * FROM sys.columns
    WHERE object_id = OBJECT_ID('AssetFindings')
    AND name = 'FirstDetectedDate'
    AND system_type_id IN (SELECT system_type_id FROM sys.types WHERE name IN ('nvarchar', 'varchar', 'char', 'nchar'))
)
BEGIN
    EXEC sp_executesql N'
        ALTER TABLE AssetFindings ADD FirstDetectedDate_New DATETIME2(7) NULL;

        UPDATE AssetFindings
        SET FirstDetectedDate_New = CASE
            WHEN TRY_CAST(FirstDetectedDate AS DATETIME2) IS NOT NULL
            THEN CAST(FirstDetectedDate AS DATETIME2)
            ELSE GETUTCDATE()
        END;

        ALTER TABLE AssetFindings DROP COLUMN FirstDetectedDate;
        EXEC sp_rename ''AssetFindings.FirstDetectedDate_New'', ''FirstDetectedDate'', ''COLUMN'';
        ALTER TABLE AssetFindings ALTER COLUMN FirstDetectedDate DATETIME2(7) NOT NULL;
    ';
    PRINT 'Fixed AssetFindings.FirstDetectedDate column type';
END
ELSE
BEGIN
    PRINT 'AssetFindings.FirstDetectedDate already has correct type';
END

IF EXISTS (
    SELECT * FROM sys.columns
    WHERE object_id = OBJECT_ID('AssetFindings')
    AND name = 'LastScanDate'
    AND system_type_id IN (SELECT system_type_id FROM sys.types WHERE name IN ('nvarchar', 'varchar', 'char', 'nchar'))
)
BEGIN
    EXEC sp_executesql N'
        ALTER TABLE AssetFindings ADD LastScanDate_New DATETIME2(7) NULL;

        UPDATE AssetFindings
        SET LastScanDate_New = CASE
            WHEN TRY_CAST(LastScanDate AS DATETIME2) IS NOT NULL
            THEN CAST(LastScanDate AS DATETIME2)
            ELSE GETUTCDATE()
        END;

        ALTER TABLE AssetFindings DROP COLUMN LastScanDate;
        EXEC sp_rename ''AssetFindings.LastScanDate_New'', ''LastScanDate'', ''COLUMN'';
        ALTER TABLE AssetFindings ALTER COLUMN LastScanDate DATETIME2(7) NOT NULL;
    ';
    PRINT 'Fixed AssetFindings.LastScanDate column type';
END
ELSE
BEGIN
    PRINT 'AssetFindings.LastScanDate already has correct type';
END

-- Check and fix CheckTime (was incorrectly defined as NVARCHAR(MAX))
IF EXISTS (
    SELECT * FROM sys.columns
    WHERE object_id = OBJECT_ID('AssetFindings')
    AND name = 'CheckTime'
    AND system_type_id IN (SELECT system_type_id FROM sys.types WHERE name IN ('nvarchar', 'varchar', 'char', 'nchar'))
)
BEGIN
    EXEC sp_executesql N'
        ALTER TABLE AssetFindings ADD CheckTime_New DATETIME2(7) NULL;

        UPDATE AssetFindings
        SET CheckTime_New = CASE
            WHEN CheckTime IS NOT NULL AND TRY_CAST(CheckTime AS DATETIME2) IS NOT NULL
            THEN CAST(CheckTime AS DATETIME2)
            ELSE NULL
        END;

        ALTER TABLE AssetFindings DROP COLUMN CheckTime;
        EXEC sp_rename ''AssetFindings.CheckTime_New'', ''CheckTime'', ''COLUMN'';
    ';
    PRINT 'Fixed AssetFindings.CheckTime column type';
END
ELSE
BEGIN
    PRINT 'AssetFindings.CheckTime already has correct type';
END

-- Fix AssetScans table if it exists
IF OBJECT_ID('AssetScans', 'U') IS NOT NULL
BEGIN
    IF EXISTS (
        SELECT * FROM sys.columns
        WHERE object_id = OBJECT_ID('AssetScans')
        AND name = 'ScanStartTime'
        AND system_type_id IN (SELECT system_type_id FROM sys.types WHERE name IN ('nvarchar', 'varchar', 'char', 'nchar'))
    )
    BEGIN
        EXEC sp_executesql N'
            ALTER TABLE AssetScans ADD ScanStartTime_New DATETIME2(7) NULL;

            UPDATE AssetScans
            SET ScanStartTime_New = CASE
                WHEN TRY_CAST(ScanStartTime AS DATETIME2) IS NOT NULL
                THEN CAST(ScanStartTime AS DATETIME2)
                ELSE GETUTCDATE()
            END;

            ALTER TABLE AssetScans DROP COLUMN ScanStartTime;
            EXEC sp_rename ''AssetScans.ScanStartTime_New'', ''ScanStartTime'', ''COLUMN'';
            ALTER TABLE AssetScans ALTER COLUMN ScanStartTime DATETIME2(7) NOT NULL;
        ';
        PRINT 'Fixed AssetScans.ScanStartTime column type';
    END
    ELSE
    BEGIN
        PRINT 'AssetScans.ScanStartTime already has correct type';
    END

    IF EXISTS (
        SELECT * FROM sys.columns
        WHERE object_id = OBJECT_ID('AssetScans')
        AND name = 'ScanEndTime'
        AND system_type_id IN (SELECT system_type_id FROM sys.types WHERE name IN ('nvarchar', 'varchar', 'char', 'nchar'))
    )
    BEGIN
        EXEC sp_executesql N'
            ALTER TABLE AssetScans ADD ScanEndTime_New DATETIME2(7) NULL;

            UPDATE AssetScans
            SET ScanEndTime_New = CASE
                WHEN ScanEndTime IS NOT NULL AND TRY_CAST(ScanEndTime AS DATETIME2) IS NOT NULL
                THEN CAST(ScanEndTime AS DATETIME2)
                ELSE NULL
            END;

            ALTER TABLE AssetScans DROP COLUMN ScanEndTime;
            EXEC sp_rename ''AssetScans.ScanEndTime_New'', ''ScanEndTime'', ''COLUMN'';
        ';
        PRINT 'Fixed AssetScans.ScanEndTime column type';
    END
    ELSE
    BEGIN
        PRINT 'AssetScans.ScanEndTime already has correct type';
    END
END

COMMIT TRANSACTION;

PRINT 'Migration 014_FixDateTimeColumnTypes completed successfully';
GO
