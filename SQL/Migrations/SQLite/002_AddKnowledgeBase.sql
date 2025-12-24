-- Migration: 001_AddKnowledgeBase
-- Description: Creates Knowledge Base tables for team-based wiki and knowledge management
-- Author: System
-- Date: 2025-01-21

-- =====================================================================
-- KnowledgeCategories Table
-- =====================================================================
CREATE TABLE IF NOT EXISTS KnowledgeCategories (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name VARCHAR(100) NOT NULL,
    Description VARCHAR(500),
    Color VARCHAR(50),
    Icon VARCHAR(50),
    TeamId INTEGER NOT NULL,
    ParentCategoryId INTEGER,
    DisplayOrder INTEGER NOT NULL DEFAULT 0,
    IsActive INTEGER NOT NULL DEFAULT 1,
    CreatedDate DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CreatedBy VARCHAR(256) NOT NULL,
    ModifiedDate DATETIME,
    ModifiedBy VARCHAR(256),

    FOREIGN KEY (TeamId) REFERENCES Teams(Id) ON DELETE RESTRICT,
    FOREIGN KEY (ParentCategoryId) REFERENCES KnowledgeCategories(Id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS IX_KnowledgeCategories_Name ON KnowledgeCategories(Name);
CREATE INDEX IF NOT EXISTS IX_KnowledgeCategories_TeamId ON KnowledgeCategories(TeamId);
CREATE INDEX IF NOT EXISTS IX_KnowledgeCategories_ParentCategoryId ON KnowledgeCategories(ParentCategoryId);
CREATE INDEX IF NOT EXISTS IX_KnowledgeCategories_IsActive ON KnowledgeCategories(IsActive);
CREATE INDEX IF NOT EXISTS IX_KnowledgeCategories_DisplayOrder ON KnowledgeCategories(DisplayOrder);
CREATE INDEX IF NOT EXISTS IX_KnowledgeCategories_TeamId_IsActive ON KnowledgeCategories(TeamId, IsActive);

-- =====================================================================
-- KnowledgeArticles Table
-- =====================================================================
CREATE TABLE IF NOT EXISTS KnowledgeArticles (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Title VARCHAR(200) NOT NULL,
    Content TEXT NOT NULL,
    Summary VARCHAR(500),
    Status VARCHAR(50) NOT NULL,
    Tags VARCHAR(500),
    TeamId INTEGER NOT NULL,
    CategoryId INTEGER,
    AuthorId VARCHAR(256),
    ViewCount INTEGER NOT NULL DEFAULT 0,
    CurrentVersionNumber INTEGER NOT NULL DEFAULT 1,
    IsPinned INTEGER NOT NULL DEFAULT 0,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    CreatedDate DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CreatedBy VARCHAR(256) NOT NULL,
    ModifiedDate DATETIME,
    ModifiedBy VARCHAR(256),
    DeletedDate DATETIME,
    DeletedBy VARCHAR(256),

    FOREIGN KEY (TeamId) REFERENCES Teams(Id) ON DELETE RESTRICT,
    FOREIGN KEY (CategoryId) REFERENCES KnowledgeCategories(Id) ON DELETE SET NULL,
    FOREIGN KEY (AuthorId) REFERENCES AspNetUsers(Id) ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS IX_KnowledgeArticles_Title ON KnowledgeArticles(Title);
CREATE INDEX IF NOT EXISTS IX_KnowledgeArticles_Status ON KnowledgeArticles(Status);
CREATE INDEX IF NOT EXISTS IX_KnowledgeArticles_TeamId ON KnowledgeArticles(TeamId);
CREATE INDEX IF NOT EXISTS IX_KnowledgeArticles_CategoryId ON KnowledgeArticles(CategoryId);
CREATE INDEX IF NOT EXISTS IX_KnowledgeArticles_AuthorId ON KnowledgeArticles(AuthorId);
CREATE INDEX IF NOT EXISTS IX_KnowledgeArticles_CreatedDate ON KnowledgeArticles(CreatedDate);
CREATE INDEX IF NOT EXISTS IX_KnowledgeArticles_IsDeleted ON KnowledgeArticles(IsDeleted);
CREATE INDEX IF NOT EXISTS IX_KnowledgeArticles_IsPinned ON KnowledgeArticles(IsPinned);
CREATE INDEX IF NOT EXISTS IX_KnowledgeArticles_TeamId_Status_IsDeleted ON KnowledgeArticles(TeamId, Status, IsDeleted);
CREATE INDEX IF NOT EXISTS IX_KnowledgeArticles_CategoryId_Status ON KnowledgeArticles(CategoryId, Status);

-- =====================================================================
-- ArticleVersions Table
-- =====================================================================
CREATE TABLE IF NOT EXISTS ArticleVersions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ArticleId INTEGER NOT NULL,
    VersionNumber INTEGER NOT NULL,
    Title VARCHAR(200) NOT NULL,
    Content TEXT NOT NULL,
    Summary VARCHAR(500),
    ChangeNotes VARCHAR(500),
    IsCurrentVersion INTEGER NOT NULL DEFAULT 0,
    CreatedDate DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CreatedBy VARCHAR(256),

    FOREIGN KEY (ArticleId) REFERENCES KnowledgeArticles(Id) ON DELETE CASCADE,
    FOREIGN KEY (CreatedBy) REFERENCES AspNetUsers(Id) ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS IX_ArticleVersions_ArticleId ON ArticleVersions(ArticleId);
CREATE INDEX IF NOT EXISTS IX_ArticleVersions_VersionNumber ON ArticleVersions(VersionNumber);
CREATE INDEX IF NOT EXISTS IX_ArticleVersions_CreatedDate ON ArticleVersions(CreatedDate);
CREATE INDEX IF NOT EXISTS IX_ArticleVersions_IsCurrentVersion ON ArticleVersions(IsCurrentVersion);
CREATE INDEX IF NOT EXISTS IX_ArticleVersions_ArticleId_VersionNumber ON ArticleVersions(ArticleId, VersionNumber);
CREATE INDEX IF NOT EXISTS IX_ArticleVersions_ArticleId_IsCurrentVersion ON ArticleVersions(ArticleId, IsCurrentVersion);

-- =====================================================================
-- ArticlePermissions Table
-- =====================================================================
CREATE TABLE IF NOT EXISTS ArticlePermissions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ArticleId INTEGER NOT NULL,
    UserId VARCHAR(256),
    TeamId INTEGER,
    PermissionLevel VARCHAR(50) NOT NULL,
    GrantedDate DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    GrantedBy VARCHAR(256) NOT NULL,
    ModifiedDate DATETIME,
    ModifiedBy VARCHAR(256),

    FOREIGN KEY (ArticleId) REFERENCES KnowledgeArticles(Id) ON DELETE CASCADE,
    FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    FOREIGN KEY (TeamId) REFERENCES Teams(Id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS IX_ArticlePermissions_ArticleId ON ArticlePermissions(ArticleId);
CREATE INDEX IF NOT EXISTS IX_ArticlePermissions_UserId ON ArticlePermissions(UserId);
CREATE INDEX IF NOT EXISTS IX_ArticlePermissions_TeamId ON ArticlePermissions(TeamId);
CREATE INDEX IF NOT EXISTS IX_ArticlePermissions_PermissionLevel ON ArticlePermissions(PermissionLevel);
CREATE INDEX IF NOT EXISTS IX_ArticlePermissions_ArticleId_UserId ON ArticlePermissions(ArticleId, UserId);
CREATE INDEX IF NOT EXISTS IX_ArticlePermissions_ArticleId_TeamId ON ArticlePermissions(ArticleId, TeamId);

-- =====================================================================
-- ArticleComments Table
-- =====================================================================
CREATE TABLE IF NOT EXISTS ArticleComments (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ArticleId INTEGER NOT NULL,
    ParentCommentId INTEGER,
    Content VARCHAR(2000) NOT NULL,
    UserId VARCHAR(256),
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    CreatedDate DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ModifiedDate DATETIME,
    ModifiedBy VARCHAR(256),
    DeletedDate DATETIME,
    DeletedBy VARCHAR(256),

    FOREIGN KEY (ArticleId) REFERENCES KnowledgeArticles(Id) ON DELETE CASCADE,
    FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE SET NULL,
    FOREIGN KEY (ParentCommentId) REFERENCES ArticleComments(Id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS IX_ArticleComments_ArticleId ON ArticleComments(ArticleId);
CREATE INDEX IF NOT EXISTS IX_ArticleComments_UserId ON ArticleComments(UserId);
CREATE INDEX IF NOT EXISTS IX_ArticleComments_ParentCommentId ON ArticleComments(ParentCommentId);
CREATE INDEX IF NOT EXISTS IX_ArticleComments_CreatedDate ON ArticleComments(CreatedDate);
CREATE INDEX IF NOT EXISTS IX_ArticleComments_IsDeleted ON ArticleComments(IsDeleted);
CREATE INDEX IF NOT EXISTS IX_ArticleComments_ArticleId_CreatedDate ON ArticleComments(ArticleId, CreatedDate);
CREATE INDEX IF NOT EXISTS IX_ArticleComments_ArticleId_IsDeleted ON ArticleComments(ArticleId, IsDeleted);

-- =====================================================================
-- ArticleLinks Table
-- =====================================================================
CREATE TABLE IF NOT EXISTS ArticleLinks (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ArticleId INTEGER NOT NULL,
    EntityType VARCHAR(50) NOT NULL,
    EntityId INTEGER NOT NULL,
    DisplayText VARCHAR(200),
    Description VARCHAR(500),
    DisplayOrder INTEGER NOT NULL DEFAULT 0,
    CreatedDate DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CreatedBy VARCHAR(256) NOT NULL,

    FOREIGN KEY (ArticleId) REFERENCES KnowledgeArticles(Id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS IX_ArticleLinks_ArticleId ON ArticleLinks(ArticleId);
CREATE INDEX IF NOT EXISTS IX_ArticleLinks_EntityType ON ArticleLinks(EntityType);
CREATE INDEX IF NOT EXISTS IX_ArticleLinks_EntityId ON ArticleLinks(EntityId);
CREATE INDEX IF NOT EXISTS IX_ArticleLinks_DisplayOrder ON ArticleLinks(DisplayOrder);
CREATE INDEX IF NOT EXISTS IX_ArticleLinks_ArticleId_EntityType ON ArticleLinks(ArticleId, EntityType);
CREATE INDEX IF NOT EXISTS IX_ArticleLinks_EntityType_EntityId ON ArticleLinks(EntityType, EntityId);

-- =====================================================================
-- ArticleTemplates Table
-- =====================================================================
CREATE TABLE IF NOT EXISTS ArticleTemplates (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name VARCHAR(100) NOT NULL,
    Description VARCHAR(500),
    Content TEXT NOT NULL,
    Icon VARCHAR(50),
    TeamId INTEGER,
    CategoryId INTEGER,
    IsActive INTEGER NOT NULL DEFAULT 1,
    UsageCount INTEGER NOT NULL DEFAULT 0,
    CreatedDate DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CreatedBy VARCHAR(256) NOT NULL,
    ModifiedDate DATETIME,
    ModifiedBy VARCHAR(256),

    FOREIGN KEY (TeamId) REFERENCES Teams(Id) ON DELETE SET NULL,
    FOREIGN KEY (CategoryId) REFERENCES KnowledgeCategories(Id) ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS IX_ArticleTemplates_Name ON ArticleTemplates(Name);
CREATE INDEX IF NOT EXISTS IX_ArticleTemplates_TeamId ON ArticleTemplates(TeamId);
CREATE INDEX IF NOT EXISTS IX_ArticleTemplates_CategoryId ON ArticleTemplates(CategoryId);
CREATE INDEX IF NOT EXISTS IX_ArticleTemplates_IsActive ON ArticleTemplates(IsActive);
CREATE INDEX IF NOT EXISTS IX_ArticleTemplates_UsageCount ON ArticleTemplates(UsageCount);
CREATE INDEX IF NOT EXISTS IX_ArticleTemplates_TeamId_IsActive ON ArticleTemplates(TeamId, IsActive);
