-- =============================================
-- Migration: 009_AddBannerSystem
-- Description: Creates tables for Data Classification and Warning Banner system
--              Allows admin to configure system classification level and warning banners
-- Author: Claude Code
-- Date: 2025-12-18
-- Provider: SQL Server
-- =============================================

BEGIN TRANSACTION;

-- =============================================
-- SystemSettings Table
-- Stores global system configuration as key/value pairs
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'SystemSettings')
BEGIN
    CREATE TABLE SystemSettings (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        SettingKey NVARCHAR(100) NOT NULL,
        SettingValue NVARCHAR(MAX),
        SettingType NVARCHAR(50) NOT NULL DEFAULT 'String',
        Description NVARCHAR(500),
        LastModifiedDate DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
        LastModifiedBy NVARCHAR(256) NOT NULL,

        CONSTRAINT UQ_SystemSettings_SettingKey UNIQUE (SettingKey)
    );

    PRINT 'Created SystemSettings table';
END
GO

-- Create index on SettingKey for fast lookups
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_SystemSettings_SettingKey' AND object_id = OBJECT_ID('SystemSettings'))
BEGIN
    CREATE INDEX IX_SystemSettings_SettingKey ON SystemSettings(SettingKey);
    PRINT 'Created index IX_SystemSettings_SettingKey';
END
GO

-- =============================================
-- WarningBanners Table
-- Stores configurable warning banner definitions
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'WarningBanners')
BEGIN
    CREATE TABLE WarningBanners (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Title NVARCHAR(200) NOT NULL,
        Message NVARCHAR(MAX) NOT NULL,
        BannerType NVARCHAR(50) NOT NULL,
        DisplayOrder INT NOT NULL DEFAULT 0,
        IsActive BIT NOT NULL DEFAULT 1,
        ExpirationDate DATETIME2(7),
        ShowOnAllPages BIT NOT NULL DEFAULT 1,
        ShowOnSplashOnly BIT NOT NULL DEFAULT 0,
        IsDismissible BIT NOT NULL DEFAULT 0,
        CreatedDate DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
        CreatedBy NVARCHAR(256) NOT NULL,
        ModifiedDate DATETIME2(7),
        ModifiedBy NVARCHAR(256)
    );

    PRINT 'Created WarningBanners table';
END
GO

-- Create indexes for efficient querying
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_WarningBanners_IsActive' AND object_id = OBJECT_ID('WarningBanners'))
BEGIN
    CREATE INDEX IX_WarningBanners_IsActive ON WarningBanners(IsActive);
    PRINT 'Created index IX_WarningBanners_IsActive';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_WarningBanners_DisplayOrder' AND object_id = OBJECT_ID('WarningBanners'))
BEGIN
    CREATE INDEX IX_WarningBanners_DisplayOrder ON WarningBanners(DisplayOrder);
    PRINT 'Created index IX_WarningBanners_DisplayOrder';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_WarningBanners_ExpirationDate' AND object_id = OBJECT_ID('WarningBanners'))
BEGIN
    CREATE INDEX IX_WarningBanners_ExpirationDate ON WarningBanners(ExpirationDate);
    PRINT 'Created index IX_WarningBanners_ExpirationDate';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_WarningBanners_BannerType' AND object_id = OBJECT_ID('WarningBanners'))
BEGIN
    CREATE INDEX IX_WarningBanners_BannerType ON WarningBanners(BannerType);
    PRINT 'Created index IX_WarningBanners_BannerType';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_WarningBanners_IsActive_DisplayOrder' AND object_id = OBJECT_ID('WarningBanners'))
BEGIN
    CREATE INDEX IX_WarningBanners_IsActive_DisplayOrder ON WarningBanners(IsActive, DisplayOrder);
    PRINT 'Created index IX_WarningBanners_IsActive_DisplayOrder';
END
GO

-- =============================================
-- Seed Default Classification Settings
-- DataClassificationLevel: 0=Unclassified, 1=CUI, 2=Confidential, 3=Secret, 4=TopSecret, 5=TSSCI
-- ClassificationBannerDisplayMode: 0=Everywhere, 1=SplashOnly, 2=Both
-- =============================================
IF NOT EXISTS (SELECT * FROM SystemSettings WHERE SettingKey = 'DataClassificationLevel')
BEGIN
    INSERT INTO SystemSettings (SettingKey, SettingValue, SettingType, Description, LastModifiedBy)
    VALUES ('DataClassificationLevel', '1', 'Int',
            'DoD data classification level (0=Unclassified, 1=CUI, 2=Confidential, 3=Secret, 4=TopSecret, 5=TSSCI)',
            'System');
    PRINT 'Seeded DataClassificationLevel setting (default: CUI)';
END
GO

IF NOT EXISTS (SELECT * FROM SystemSettings WHERE SettingKey = 'ClassificationBannerDisplayMode')
BEGIN
    INSERT INTO SystemSettings (SettingKey, SettingValue, SettingType, Description, LastModifiedBy)
    VALUES ('ClassificationBannerDisplayMode', '2', 'Int',
            'Where to show classification banner (0=Everywhere, 1=SplashOnly, 2=Both)',
            'System');
    PRINT 'Seeded ClassificationBannerDisplayMode setting (default: Both)';
END
GO

IF NOT EXISTS (SELECT * FROM SystemSettings WHERE SettingKey = 'ShowClassificationBanner')
BEGIN
    INSERT INTO SystemSettings (SettingKey, SettingValue, SettingType, Description, LastModifiedBy)
    VALUES ('ShowClassificationBanner', 'true', 'Bool',
            'Enable/disable classification banner display',
            'System');
    PRINT 'Seeded ShowClassificationBanner setting (default: true)';
END
GO

COMMIT TRANSACTION;
GO

PRINT 'Migration 009_AddBannerSystem completed successfully';
GO
