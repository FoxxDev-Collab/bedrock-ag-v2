-- Migration: 002_AddKnowledgeBase
-- Description: Creates Knowledge Base tables for team-based wiki and knowledge management
-- Author: System
-- Date: 2025-01-21
-- Provider: SQL Server

-- =====================================================================
-- KnowledgeCategories Table
-- =====================================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'KnowledgeCategories')
BEGIN
    CREATE TABLE KnowledgeCategories (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500),
        Color NVARCHAR(50),
        Icon NVARCHAR(50),
        TeamId INT NOT NULL,
        ParentCategoryId INT,
        DisplayOrder INT NOT NULL DEFAULT 0,
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedDate DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
        CreatedBy NVARCHAR(256) NOT NULL,
        ModifiedDate DATETIME2(7),
        ModifiedBy NVARCHAR(256),

        CONSTRAINT FK_KnowledgeCategories_Teams_TeamId FOREIGN KEY (TeamId) REFERENCES Teams(Id),
        CONSTRAINT FK_KnowledgeCategories_KnowledgeCategories_ParentCategoryId FOREIGN KEY (ParentCategoryId) REFERENCES KnowledgeCategories(Id)
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeCategories_Name')
    CREATE INDEX IX_KnowledgeCategories_Name ON KnowledgeCategories(Name);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeCategories_TeamId')
    CREATE INDEX IX_KnowledgeCategories_TeamId ON KnowledgeCategories(TeamId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeCategories_ParentCategoryId')
    CREATE INDEX IX_KnowledgeCategories_ParentCategoryId ON KnowledgeCategories(ParentCategoryId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeCategories_IsActive')
    CREATE INDEX IX_KnowledgeCategories_IsActive ON KnowledgeCategories(IsActive);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeCategories_DisplayOrder')
    CREATE INDEX IX_KnowledgeCategories_DisplayOrder ON KnowledgeCategories(DisplayOrder);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeCategories_TeamId_IsActive')
    CREATE INDEX IX_KnowledgeCategories_TeamId_IsActive ON KnowledgeCategories(TeamId, IsActive);
GO

-- =====================================================================
-- KnowledgeArticles Table
-- =====================================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'KnowledgeArticles')
BEGIN
    CREATE TABLE KnowledgeArticles (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Title NVARCHAR(200) NOT NULL,
        Content NVARCHAR(MAX) NOT NULL,
        Summary NVARCHAR(500),
        Status NVARCHAR(50) NOT NULL,
        Tags NVARCHAR(500),
        TeamId INT NOT NULL,
        CategoryId INT,
        AuthorId NVARCHAR(450),
        ViewCount INT NOT NULL DEFAULT 0,
        CurrentVersionNumber INT NOT NULL DEFAULT 1,
        IsPinned BIT NOT NULL DEFAULT 0,
        IsDeleted BIT NOT NULL DEFAULT 0,
        CreatedDate DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
        CreatedBy NVARCHAR(256) NOT NULL,
        ModifiedDate DATETIME2(7),
        ModifiedBy NVARCHAR(256),
        DeletedDate DATETIME2(7),
        DeletedBy NVARCHAR(256),

        CONSTRAINT FK_KnowledgeArticles_Teams_TeamId FOREIGN KEY (TeamId) REFERENCES Teams(Id),
        CONSTRAINT FK_KnowledgeArticles_KnowledgeCategories_CategoryId FOREIGN KEY (CategoryId) REFERENCES KnowledgeCategories(Id) ON DELETE SET NULL,
        CONSTRAINT FK_KnowledgeArticles_AspNetUsers_AuthorId FOREIGN KEY (AuthorId) REFERENCES AspNetUsers(Id) ON DELETE NO ACTION
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeArticles_Title')
    CREATE INDEX IX_KnowledgeArticles_Title ON KnowledgeArticles(Title);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeArticles_Status')
    CREATE INDEX IX_KnowledgeArticles_Status ON KnowledgeArticles(Status);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeArticles_TeamId')
    CREATE INDEX IX_KnowledgeArticles_TeamId ON KnowledgeArticles(TeamId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeArticles_CategoryId')
    CREATE INDEX IX_KnowledgeArticles_CategoryId ON KnowledgeArticles(CategoryId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeArticles_AuthorId')
    CREATE INDEX IX_KnowledgeArticles_AuthorId ON KnowledgeArticles(AuthorId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeArticles_CreatedDate')
    CREATE INDEX IX_KnowledgeArticles_CreatedDate ON KnowledgeArticles(CreatedDate);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeArticles_IsDeleted')
    CREATE INDEX IX_KnowledgeArticles_IsDeleted ON KnowledgeArticles(IsDeleted);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeArticles_IsPinned')
    CREATE INDEX IX_KnowledgeArticles_IsPinned ON KnowledgeArticles(IsPinned);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeArticles_TeamId_Status_IsDeleted')
    CREATE INDEX IX_KnowledgeArticles_TeamId_Status_IsDeleted ON KnowledgeArticles(TeamId, Status, IsDeleted);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_KnowledgeArticles_CategoryId_Status')
    CREATE INDEX IX_KnowledgeArticles_CategoryId_Status ON KnowledgeArticles(CategoryId, Status);
GO

-- =====================================================================
-- ArticleVersions Table
-- =====================================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ArticleVersions')
BEGIN
    CREATE TABLE ArticleVersions (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ArticleId INT NOT NULL,
        VersionNumber INT NOT NULL,
        Title NVARCHAR(200) NOT NULL,
        Content NVARCHAR(MAX) NOT NULL,
        Summary NVARCHAR(500),
        ChangeNotes NVARCHAR(500),
        IsCurrentVersion BIT NOT NULL DEFAULT 0,
        CreatedDate DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
        CreatedBy NVARCHAR(450),

        CONSTRAINT FK_ArticleVersions_KnowledgeArticles_ArticleId FOREIGN KEY (ArticleId) REFERENCES KnowledgeArticles(Id) ON DELETE CASCADE,
        CONSTRAINT FK_ArticleVersions_AspNetUsers_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES AspNetUsers(Id) ON DELETE NO ACTION
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleVersions_ArticleId')
    CREATE INDEX IX_ArticleVersions_ArticleId ON ArticleVersions(ArticleId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleVersions_VersionNumber')
    CREATE INDEX IX_ArticleVersions_VersionNumber ON ArticleVersions(VersionNumber);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleVersions_CreatedDate')
    CREATE INDEX IX_ArticleVersions_CreatedDate ON ArticleVersions(CreatedDate);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleVersions_IsCurrentVersion')
    CREATE INDEX IX_ArticleVersions_IsCurrentVersion ON ArticleVersions(IsCurrentVersion);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleVersions_ArticleId_VersionNumber')
    CREATE INDEX IX_ArticleVersions_ArticleId_VersionNumber ON ArticleVersions(ArticleId, VersionNumber);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleVersions_ArticleId_IsCurrentVersion')
    CREATE INDEX IX_ArticleVersions_ArticleId_IsCurrentVersion ON ArticleVersions(ArticleId, IsCurrentVersion);
GO

-- =====================================================================
-- ArticlePermissions Table
-- =====================================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ArticlePermissions')
BEGIN
    CREATE TABLE ArticlePermissions (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ArticleId INT NOT NULL,
        UserId NVARCHAR(450),
        TeamId INT,
        PermissionLevel NVARCHAR(50) NOT NULL,
        GrantedDate DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
        GrantedBy NVARCHAR(256) NOT NULL,
        ModifiedDate DATETIME2(7),
        ModifiedBy NVARCHAR(256),

        CONSTRAINT FK_ArticlePermissions_KnowledgeArticles_ArticleId FOREIGN KEY (ArticleId) REFERENCES KnowledgeArticles(Id) ON DELETE CASCADE,
        CONSTRAINT FK_ArticlePermissions_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_ArticlePermissions_Teams_TeamId FOREIGN KEY (TeamId) REFERENCES Teams(Id) ON DELETE NO ACTION
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticlePermissions_ArticleId')
    CREATE INDEX IX_ArticlePermissions_ArticleId ON ArticlePermissions(ArticleId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticlePermissions_UserId')
    CREATE INDEX IX_ArticlePermissions_UserId ON ArticlePermissions(UserId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticlePermissions_TeamId')
    CREATE INDEX IX_ArticlePermissions_TeamId ON ArticlePermissions(TeamId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticlePermissions_PermissionLevel')
    CREATE INDEX IX_ArticlePermissions_PermissionLevel ON ArticlePermissions(PermissionLevel);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticlePermissions_ArticleId_UserId')
    CREATE INDEX IX_ArticlePermissions_ArticleId_UserId ON ArticlePermissions(ArticleId, UserId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticlePermissions_ArticleId_TeamId')
    CREATE INDEX IX_ArticlePermissions_ArticleId_TeamId ON ArticlePermissions(ArticleId, TeamId);
GO

-- =====================================================================
-- ArticleComments Table
-- =====================================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ArticleComments')
BEGIN
    CREATE TABLE ArticleComments (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ArticleId INT NOT NULL,
        ParentCommentId INT,
        Content NVARCHAR(2000) NOT NULL,
        UserId NVARCHAR(450),
        IsDeleted BIT NOT NULL DEFAULT 0,
        CreatedDate DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
        ModifiedDate DATETIME2(7),
        ModifiedBy NVARCHAR(256),
        DeletedDate DATETIME2(7),
        DeletedBy NVARCHAR(256),

        CONSTRAINT FK_ArticleComments_KnowledgeArticles_ArticleId FOREIGN KEY (ArticleId) REFERENCES KnowledgeArticles(Id) ON DELETE CASCADE,
        CONSTRAINT FK_ArticleComments_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_ArticleComments_ArticleComments_ParentCommentId FOREIGN KEY (ParentCommentId) REFERENCES ArticleComments(Id)
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleComments_ArticleId')
    CREATE INDEX IX_ArticleComments_ArticleId ON ArticleComments(ArticleId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleComments_UserId')
    CREATE INDEX IX_ArticleComments_UserId ON ArticleComments(UserId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleComments_ParentCommentId')
    CREATE INDEX IX_ArticleComments_ParentCommentId ON ArticleComments(ParentCommentId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleComments_CreatedDate')
    CREATE INDEX IX_ArticleComments_CreatedDate ON ArticleComments(CreatedDate);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleComments_IsDeleted')
    CREATE INDEX IX_ArticleComments_IsDeleted ON ArticleComments(IsDeleted);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleComments_ArticleId_CreatedDate')
    CREATE INDEX IX_ArticleComments_ArticleId_CreatedDate ON ArticleComments(ArticleId, CreatedDate);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleComments_ArticleId_IsDeleted')
    CREATE INDEX IX_ArticleComments_ArticleId_IsDeleted ON ArticleComments(ArticleId, IsDeleted);
GO

-- =====================================================================
-- ArticleLinks Table
-- =====================================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ArticleLinks')
BEGIN
    CREATE TABLE ArticleLinks (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ArticleId INT NOT NULL,
        EntityType NVARCHAR(50) NOT NULL,
        EntityId INT NOT NULL,
        DisplayText NVARCHAR(200),
        Description NVARCHAR(500),
        DisplayOrder INT NOT NULL DEFAULT 0,
        CreatedDate DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
        CreatedBy NVARCHAR(256) NOT NULL,

        CONSTRAINT FK_ArticleLinks_KnowledgeArticles_ArticleId FOREIGN KEY (ArticleId) REFERENCES KnowledgeArticles(Id) ON DELETE CASCADE
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleLinks_ArticleId')
    CREATE INDEX IX_ArticleLinks_ArticleId ON ArticleLinks(ArticleId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleLinks_EntityType')
    CREATE INDEX IX_ArticleLinks_EntityType ON ArticleLinks(EntityType);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleLinks_EntityId')
    CREATE INDEX IX_ArticleLinks_EntityId ON ArticleLinks(EntityId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleLinks_DisplayOrder')
    CREATE INDEX IX_ArticleLinks_DisplayOrder ON ArticleLinks(DisplayOrder);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleLinks_ArticleId_EntityType')
    CREATE INDEX IX_ArticleLinks_ArticleId_EntityType ON ArticleLinks(ArticleId, EntityType);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleLinks_EntityType_EntityId')
    CREATE INDEX IX_ArticleLinks_EntityType_EntityId ON ArticleLinks(EntityType, EntityId);
GO

-- =====================================================================
-- ArticleTemplates Table
-- =====================================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ArticleTemplates')
BEGIN
    CREATE TABLE ArticleTemplates (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500),
        Content NVARCHAR(MAX) NOT NULL,
        Icon NVARCHAR(50),
        TeamId INT,
        CategoryId INT,
        IsActive BIT NOT NULL DEFAULT 1,
        UsageCount INT NOT NULL DEFAULT 0,
        CreatedDate DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
        CreatedBy NVARCHAR(256) NOT NULL,
        ModifiedDate DATETIME2(7),
        ModifiedBy NVARCHAR(256),

        CONSTRAINT FK_ArticleTemplates_Teams_TeamId FOREIGN KEY (TeamId) REFERENCES Teams(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_ArticleTemplates_KnowledgeCategories_CategoryId FOREIGN KEY (CategoryId) REFERENCES KnowledgeCategories(Id) ON DELETE NO ACTION
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleTemplates_Name')
    CREATE INDEX IX_ArticleTemplates_Name ON ArticleTemplates(Name);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleTemplates_TeamId')
    CREATE INDEX IX_ArticleTemplates_TeamId ON ArticleTemplates(TeamId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleTemplates_CategoryId')
    CREATE INDEX IX_ArticleTemplates_CategoryId ON ArticleTemplates(CategoryId);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleTemplates_IsActive')
    CREATE INDEX IX_ArticleTemplates_IsActive ON ArticleTemplates(IsActive);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleTemplates_UsageCount')
    CREATE INDEX IX_ArticleTemplates_UsageCount ON ArticleTemplates(UsageCount);
GO
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_ArticleTemplates_TeamId_IsActive')
    CREATE INDEX IX_ArticleTemplates_TeamId_IsActive ON ArticleTemplates(TeamId, IsActive);
GO
