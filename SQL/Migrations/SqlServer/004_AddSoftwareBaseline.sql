-- =============================================
-- Migration: 004_AddSoftwareBaseline
-- Description: Add SoftwareBaseline and AssetSoftwareBaseline tables
--              for managing shared software definitions across multiple assets
-- Author: Claude Code
-- Date: 2025-12-17
-- =============================================

BEGIN TRANSACTION;

-- =============================================
-- TABLES
-- =============================================

-- Table: SoftwareBaselines
-- Master software definition that can be shared across multiple assets
CREATE TABLE SoftwareBaselines (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Vendor NVARCHAR(200) NOT NULL,
    Version NVARCHAR(100) NOT NULL,
    BuildNumber NVARCHAR(100),
    Category INT NOT NULL DEFAULT 1,
    Type INT NOT NULL DEFAULT 0,
    Description NVARCHAR(2000),

    -- Licensing and Compliance
    LicenseType INT NOT NULL DEFAULT 0,
    LicenseKey NVARCHAR(500),
    LicenseExpiration DATETIME2(7),
    LicenseCount INT,
    LicenseCostPerInstall DECIMAL(18,2),
    IsLicensed BIT NOT NULL DEFAULT 1,

    -- Security and Compliance
    SecurityStatus INT NOT NULL DEFAULT 0,
    ComplianceStatus INT NOT NULL DEFAULT 0,
    HasKnownVulnerabilities BIT NOT NULL DEFAULT 0,
    VulnerabilityDetails NVARCHAR(2000),
    CVEReferences NVARCHAR(1000),
    IsSTIGCompliant BIT,
    IsFISMAApproved BIT,
    ATOStatus INT,

    -- Support and Maintenance
    SupportEndDate DATETIME2(7),
    ExtendedSupportEndDate DATETIME2(7),
    SupportContact NVARCHAR(200),
    SupportWebsite NVARCHAR(500),

    -- Configuration Management
    IsApproved BIT NOT NULL DEFAULT 0,
    ApprovalDate DATETIME2(7),
    ApprovedBy NVARCHAR(256),
    ApprovalJustification NVARCHAR(2000),
    Notes NVARCHAR(2000),
    DocumentationURL NVARCHAR(500),

    -- Status
    IsActive BIT NOT NULL DEFAULT 1,

    -- Audit Fields
    CreatedDate DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
    LastModifiedDate DATETIME2(7),
    CreatedBy NVARCHAR(256),
    ModifiedBy NVARCHAR(256)
);
GO

-- Table: AssetSoftwareBaselines
-- Junction table linking Assets to Software Baselines
CREATE TABLE AssetSoftwareBaselines (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    AssetId INT NOT NULL,
    SoftwareBaselineId INT NOT NULL,

    -- Asset-specific overrides (optional)
    InstallationDate DATETIME2(7),
    InstallationPath NVARCHAR(500),
    InstallSizeMB DECIMAL(18,2),
    Notes NVARCHAR(2000),

    -- Audit Fields
    LinkedDate DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
    LinkedBy NVARCHAR(256),
    LastModifiedDate DATETIME2(7),
    ModifiedBy NVARCHAR(256),

    -- Foreign Keys
    CONSTRAINT FK_AssetSoftwareBaselines_Assets_AssetId
        FOREIGN KEY (AssetId) REFERENCES Assets(Id) ON DELETE CASCADE,
    CONSTRAINT FK_AssetSoftwareBaselines_SoftwareBaselines_SoftwareBaselineId
        FOREIGN KEY (SoftwareBaselineId) REFERENCES SoftwareBaselines(Id) ON DELETE CASCADE,

    -- Ensure an asset can only be linked to a baseline once
    CONSTRAINT UQ_AssetSoftwareBaselines_Asset_Baseline UNIQUE (AssetId, SoftwareBaselineId)
);
GO

-- =============================================
-- INDEXES
-- =============================================

-- SoftwareBaselines indexes
CREATE NONCLUSTERED INDEX IX_SoftwareBaselines_Name ON SoftwareBaselines(Name);
GO

CREATE NONCLUSTERED INDEX IX_SoftwareBaselines_Vendor ON SoftwareBaselines(Vendor);
GO

CREATE NONCLUSTERED INDEX IX_SoftwareBaselines_Category ON SoftwareBaselines(Category);
GO

CREATE NONCLUSTERED INDEX IX_SoftwareBaselines_SecurityStatus ON SoftwareBaselines(SecurityStatus);
GO

CREATE NONCLUSTERED INDEX IX_SoftwareBaselines_ComplianceStatus ON SoftwareBaselines(ComplianceStatus);
GO

CREATE NONCLUSTERED INDEX IX_SoftwareBaselines_IsApproved ON SoftwareBaselines(IsApproved);
GO

CREATE NONCLUSTERED INDEX IX_SoftwareBaselines_IsActive ON SoftwareBaselines(IsActive);
GO

CREATE NONCLUSTERED INDEX IX_SoftwareBaselines_LicenseExpiration ON SoftwareBaselines(LicenseExpiration);
GO

CREATE NONCLUSTERED INDEX IX_SoftwareBaselines_SupportEndDate ON SoftwareBaselines(SupportEndDate);
GO

-- AssetSoftwareBaselines indexes
CREATE NONCLUSTERED INDEX IX_AssetSoftwareBaselines_AssetId ON AssetSoftwareBaselines(AssetId);
GO

CREATE NONCLUSTERED INDEX IX_AssetSoftwareBaselines_SoftwareBaselineId ON AssetSoftwareBaselines(SoftwareBaselineId);
GO

COMMIT TRANSACTION;
GO
