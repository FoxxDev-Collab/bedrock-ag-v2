-- =============================================
-- Migration: 009_AddBannerSystem
-- Description: Creates tables for Data Classification and Warning Banner system
--              Allows admin to configure system classification level and warning banners
-- Author: Claude Code
-- Date: 2025-12-18
-- Provider: SQLite
-- =============================================

-- =============================================
-- SystemSettings Table
-- Stores global system configuration as key/value pairs
-- =============================================
CREATE TABLE IF NOT EXISTS SystemSettings (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SettingKey TEXT NOT NULL UNIQUE,
    SettingValue TEXT,
    SettingType TEXT NOT NULL DEFAULT 'String',
    Description TEXT,
    LastModifiedDate TEXT NOT NULL DEFAULT (datetime('now')),
    LastModifiedBy TEXT NOT NULL
);

-- Create index on SettingKey for fast lookups
CREATE INDEX IF NOT EXISTS IX_SystemSettings_SettingKey ON SystemSettings(SettingKey);

-- =============================================
-- WarningBanners Table
-- Stores configurable warning banner definitions
-- =============================================
CREATE TABLE IF NOT EXISTS WarningBanners (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Title TEXT NOT NULL,
    Message TEXT NOT NULL,
    BannerType TEXT NOT NULL,
    DisplayOrder INTEGER NOT NULL DEFAULT 0,
    IsActive INTEGER NOT NULL DEFAULT 1,
    ExpirationDate TEXT,
    ShowOnAllPages INTEGER NOT NULL DEFAULT 1,
    ShowOnSplashOnly INTEGER NOT NULL DEFAULT 0,
    IsDismissible INTEGER NOT NULL DEFAULT 0,
    CreatedDate TEXT NOT NULL DEFAULT (datetime('now')),
    CreatedBy TEXT NOT NULL,
    ModifiedDate TEXT,
    ModifiedBy TEXT
);

-- Create indexes for efficient querying
CREATE INDEX IF NOT EXISTS IX_WarningBanners_IsActive ON WarningBanners(IsActive);
CREATE INDEX IF NOT EXISTS IX_WarningBanners_DisplayOrder ON WarningBanners(DisplayOrder);
CREATE INDEX IF NOT EXISTS IX_WarningBanners_ExpirationDate ON WarningBanners(ExpirationDate);
CREATE INDEX IF NOT EXISTS IX_WarningBanners_BannerType ON WarningBanners(BannerType);
CREATE INDEX IF NOT EXISTS IX_WarningBanners_IsActive_DisplayOrder ON WarningBanners(IsActive, DisplayOrder);

-- =============================================
-- Seed Default Classification Settings
-- DataClassificationLevel: 0=Unclassified, 1=CUI, 2=Confidential, 3=Secret, 4=TopSecret, 5=TSSCI
-- ClassificationBannerDisplayMode: 0=Everywhere, 1=SplashOnly, 2=Both
-- =============================================
INSERT OR IGNORE INTO SystemSettings (SettingKey, SettingValue, SettingType, Description, LastModifiedBy)
VALUES ('DataClassificationLevel', '1', 'Int',
        'DoD data classification level (0=Unclassified, 1=CUI, 2=Confidential, 3=Secret, 4=TopSecret, 5=TSSCI)',
        'System');

INSERT OR IGNORE INTO SystemSettings (SettingKey, SettingValue, SettingType, Description, LastModifiedBy)
VALUES ('ClassificationBannerDisplayMode', '2', 'Int',
        'Where to show classification banner (0=Everywhere, 1=SplashOnly, 2=Both)',
        'System');

INSERT OR IGNORE INTO SystemSettings (SettingKey, SettingValue, SettingType, Description, LastModifiedBy)
VALUES ('ShowClassificationBanner', 'true', 'Bool',
        'Enable/disable classification banner display',
        'System');
