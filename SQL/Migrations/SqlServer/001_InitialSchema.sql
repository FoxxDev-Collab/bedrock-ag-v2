-- =============================================
-- Migration: 001_InitialSchema
-- Description: Initial database schema with all tables
-- Author: Converted from EF Migration 20251116021842_InitialWithReports
-- Date: 2025-11-21 14:33:50
-- =============================================
-- SQL Server Schema for BedrockAG Application
-- Tables: 57
-- Indexes: 306
-- =============================================

BEGIN TRANSACTION;

-- =============================================
-- TABLES
-- =============================================

-- Table: ApplicationVersions
CREATE TABLE ApplicationVersions (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Version NVARCHAR(50) NOT NULL,
    DeployedDate DATETIME2(7) NOT NULL,
    DeployedBy NVARCHAR(256),
    MigrationVersion NVARCHAR(255),
    ReleaseNotes NVARCHAR(2000),
    IsCurrent BIT NOT NULL,
    BuildNumber NVARCHAR(100),
    InstallationType INT NOT NULL
);
GO

-- Table: AspNetRoles
CREATE TABLE AspNetRoles (
    Id NVARCHAR(450) NOT NULL PRIMARY KEY,
    Name NVARCHAR(256),
    NormalizedName NVARCHAR(256),
    ConcurrencyStamp NVARCHAR(MAX)
);
GO

-- Table: AspNetUsers
CREATE TABLE AspNetUsers (
    Id NVARCHAR(450) NOT NULL PRIMARY KEY,
    FirstName NVARCHAR(MAX),
    LastName NVARCHAR(MAX),
    CreatedDate DATETIME2(7) NOT NULL,
    LastLoginDate DATETIME2(7),
    IsActive BIT NOT NULL,
    AvatarColor NVARCHAR(MAX) NOT NULL,
    IsActiveDirectoryUser BIT NOT NULL,
    ActiveDirectoryDomain NVARCHAR(MAX),
    ActiveDirectorySid NVARCHAR(MAX),
    DistinguishedName NVARCHAR(MAX),
    LastActiveDirectorySync DATETIME2(7),
    PasswordLastChanged DATETIME2(7),
    PasswordExpirationDate DATETIME2(7),
    MustChangePassword BIT NOT NULL,
    PasswordExpirationWarningDays INT NOT NULL,
    IsPasswordExpirationExempt BIT NOT NULL,
    UserName NVARCHAR(256),
    NormalizedUserName NVARCHAR(256),
    Email NVARCHAR(256),
    NormalizedEmail NVARCHAR(256),
    EmailConfirmed BIT NOT NULL,
    PasswordHash NVARCHAR(MAX),
    SecurityStamp NVARCHAR(MAX),
    ConcurrencyStamp NVARCHAR(MAX),
    PhoneNumber NVARCHAR(MAX),
    PhoneNumberConfirmed BIT NOT NULL,
    TwoFactorEnabled BIT NOT NULL,
    LockoutEnd DATETIMEOFFSET,
    LockoutEnabled BIT NOT NULL,
    AccessFailedCount INT NOT NULL
);
GO

-- Table: AuditEvents
CREATE TABLE AuditEvents (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Category INT NOT NULL,
    EventDate DATETIME2(7) NOT NULL,
    Source NVARCHAR(100) NOT NULL,
    Description NVARCHAR(2000) NOT NULL,
    [User] NVARCHAR(256) NOT NULL,
    Resource NVARCHAR(500),
    IsSuccess BIT NOT NULL,
    Severity INT NOT NULL,
    IpAddress NVARCHAR(50),
    HostName NVARCHAR(256),
    Command NVARCHAR(1000),
    OldValue NVARCHAR(1000),
    NewValue NVARCHAR(1000),
    ImpactNotes NVARCHAR(2000),
    RemediationNotes NVARCHAR(2000),
    FollowUpRequired NVARCHAR(500),
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256) NOT NULL
);
GO

-- Table: Benchmarks
CREATE TABLE Benchmarks (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    BenchmarkId NVARCHAR(200) NOT NULL,
    Title NVARCHAR(500) NOT NULL,
    Description NVARCHAR(2000),
    Version NVARCHAR(50),
    Release NVARCHAR(100),
    BenchmarkDate DATETIME2(7),
    StatusDate DATETIME2(7),
    Status NVARCHAR(50),
    Publisher NVARCHAR(200),
    Source NVARCHAR(200),
    IsCurrentVersion BIT NOT NULL,
    PreviousVersionId INT,
    VersionNotes NVARCHAR(500),
    TotalRules INT NOT NULL,
    HighSeverityCount INT NOT NULL,
    MediumSeverityCount INT NOT NULL,
    LowSeverityCount INT NOT NULL,
    ImplementedCount INT NOT NULL,
    NotImplementedCount INT NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    LastModifiedDate DATETIME2(7),
    CreatedBy NVARCHAR(100),
    ModifiedBy NVARCHAR(100),
    CONSTRAINT FK_Benchmarks_Benchmarks_PreviousVersionId FOREIGN KEY (PreviousVersionId) REFERENCES Benchmarks(Id)
);
GO

-- Table: CCIControls
CREATE TABLE CCIControls (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    CCINumber NVARCHAR(20) NOT NULL,
    Status NVARCHAR(20),
    PublishDate DATETIME2(7),
    Contributor NVARCHAR(100),
    Definition NVARCHAR(MAX) NOT NULL,
    Type NVARCHAR(50),
    CCIListVersion NVARCHAR(50),
    CCIListPublishDate DATETIME2(7),
    ImportDate DATETIME2(7),
    ImportedBy NVARCHAR(100),
    SourceFileName NVARCHAR(500),
    CreatedDate DATETIME2(7) NOT NULL,
    LastModifiedDate DATETIME2(7),
    CreatedBy NVARCHAR(100),
    ModifiedBy NVARCHAR(100),
    SearchableText NVARCHAR(MAX)
);
GO

-- Table: DocumentFolders
CREATE TABLE DocumentFolders (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    FolderName NVARCHAR(200) NOT NULL,
    Description NVARCHAR(1000),
    FolderPath NVARCHAR(1000) NOT NULL,
    ParentFolderId INT,
    DefaultAccessLevel NVARCHAR(50),
    Icon NVARCHAR(50),
    SortOrder INT NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_DocumentFolders_DocumentFolders_ParentFolderId FOREIGN KEY (ParentFolderId) REFERENCES DocumentFolders(Id)
);
GO

-- Table: EvidenceFiles
CREATE TABLE EvidenceFiles (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    OriginalFileName NVARCHAR(500) NOT NULL,
    StoredFileName NVARCHAR(500) NOT NULL,
    FilePath NVARCHAR(1000) NOT NULL,
    Description NVARCHAR(2000) NOT NULL,
    FileSize BIGINT NOT NULL,
    MimeType NVARCHAR(200) NOT NULL,
    FileExtension NVARCHAR(50) NOT NULL,
    FileHash NVARCHAR(128) NOT NULL,
    Category NVARCHAR(100),
    Tags NVARCHAR(1000),
    IsDeleted BIT NOT NULL,
    DeletedDate DATETIME2(7),
    DeletedBy NVARCHAR(256),
    DeletedReason NVARCHAR(1000),
    UploadedDate DATETIME2(7) NOT NULL,
    UploadedBy NVARCHAR(256) NOT NULL,
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256) NOT NULL,
    VersionNumber INT NOT NULL,
    PreviousVersionId INT,
    VersionNotes NVARCHAR(MAX),
    DownloadCount INT NOT NULL,
    LastDownloadDate DATETIME2(7),
    CONSTRAINT FK_EvidenceFiles_EvidenceFiles_PreviousVersionId FOREIGN KEY (PreviousVersionId) REFERENCES EvidenceFiles(Id)
);
GO

-- Table: Reports
CREATE TABLE Reports (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ReportName NVARCHAR(200) NOT NULL,
    Description NVARCHAR(500),
    ReportType INT NOT NULL,
    ReportCategory NVARCHAR(100) NOT NULL,
    ReportDefinition NVARCHAR(MAX),
    IsScheduled BIT NOT NULL,
    ScheduleFrequency NVARCHAR(50),
    NextRunDate DATETIME2(7),
    LastRunDate DATETIME2(7),
    OutputFormat NVARCHAR(50) NOT NULL,
    AutoSave BIT NOT NULL,
    AccessLevel NVARCHAR(50) NOT NULL,
    IsPublic BIT NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256) NOT NULL,
    IsDeleted BIT NOT NULL,
    DeletedDate DATETIME2(7),
    DeletedBy NVARCHAR(256)
);
GO

-- Table: Sites
CREATE TABLE Sites (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Location NVARCHAR(200) NOT NULL,
    Description NVARCHAR(1000),
    CreatedDate DATETIME2(7) NOT NULL,
    LastModifiedDate DATETIME2(7),
    CreatedBy NVARCHAR(256),
    ModifiedBy NVARCHAR(256)
);
GO

-- Table: STIGLibrary
CREATE TABLE STIGLibrary (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    BenchmarkId NVARCHAR(200) NOT NULL,
    Title NVARCHAR(500) NOT NULL,
    Description NVARCHAR(MAX),
    Version NVARCHAR(50),
    Release NVARCHAR(100),
    BenchmarkDate DATETIME2(7),
    StatusDate DATETIME2(7),
    Status NVARCHAR(50),
    VulnId NVARCHAR(50) NOT NULL,
    RuleId NVARCHAR(100) NOT NULL,
    GroupId NVARCHAR(50),
    RuleVersion NVARCHAR(50),
    SRGTitle NVARCHAR(100),
    Severity NVARCHAR(20) NOT NULL,
    Weight DECIMAL(18,2) NOT NULL,
    CAT NVARCHAR(50),
    RuleTitle NVARCHAR(MAX) NOT NULL,
    VulnDiscussion NVARCHAR(MAX),
    FalsePositives NVARCHAR(MAX),
    FalseNegatives NVARCHAR(MAX),
    Documentable NVARCHAR(MAX),
    Mitigations NVARCHAR(MAX),
    SeverityOverrideGuidance NVARCHAR(MAX),
    PotentialImpacts NVARCHAR(MAX),
    ThirdPartyTools NVARCHAR(MAX),
    MitigationControl NVARCHAR(MAX),
    Responsibility NVARCHAR(MAX),
    IAControls NVARCHAR(MAX),
    FixId NVARCHAR(100),
    FixText NVARCHAR(MAX),
    CheckId NVARCHAR(100),
    CheckContent NVARCHAR(MAX),
    CheckContentRef NVARCHAR(200),
    CCIReferences NVARCHAR(500),
    LegacyIds NVARCHAR(500),
    DCPublisher NVARCHAR(200),
    DCSource NVARCHAR(200),
    DCType NVARCHAR(200),
    DCSubject NVARCHAR(200),
    DCIdentifier NVARCHAR(100),
    IsApplicable BIT NOT NULL,
    IsImplemented BIT NOT NULL,
    ImplementationDate DATETIME2(7),
    ImplementationNotes NVARCHAR(1000),
    ComplianceStatus NVARCHAR(500),
    SourceFileName NVARCHAR(500),
    ImportDate DATETIME2(7),
    ImportedBy NVARCHAR(100),
    CreatedDate DATETIME2(7) NOT NULL,
    LastModifiedDate DATETIME2(7),
    CreatedBy NVARCHAR(100),
    ModifiedBy NVARCHAR(100),
    SearchableText NVARCHAR(MAX)
);
GO

-- Table: AspNetRoleClaims
CREATE TABLE AspNetRoleClaims (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    RoleId NVARCHAR(450) NOT NULL,
    ClaimType NVARCHAR(MAX),
    ClaimValue NVARCHAR(MAX),
    CONSTRAINT FK_AspNetRoleClaims_AspNetRoles_RoleId FOREIGN KEY (RoleId) REFERENCES AspNetRoles(Id) ON DELETE CASCADE
);
GO

-- Table: AspNetUserClaims
CREATE TABLE AspNetUserClaims (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId NVARCHAR(450) NOT NULL,
    ClaimType NVARCHAR(MAX),
    ClaimValue NVARCHAR(MAX),
    CONSTRAINT FK_AspNetUserClaims_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE CASCADE
);
GO

-- Table: AspNetUserLogins
CREATE TABLE AspNetUserLogins (
    LoginProvider NVARCHAR(450) NOT NULL,
    ProviderKey NVARCHAR(450) NOT NULL,
    ProviderDisplayName NVARCHAR(MAX),
    UserId NVARCHAR(450) NOT NULL,
    CONSTRAINT PK_AspNetUserLogins PRIMARY KEY (LoginProvider, ProviderKey),
    CONSTRAINT FK_AspNetUserLogins_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE CASCADE
);
GO

-- Table: AspNetUserRoles
CREATE TABLE AspNetUserRoles (
    UserId NVARCHAR(450) NOT NULL,
    RoleId NVARCHAR(450) NOT NULL,
    CONSTRAINT PK_AspNetUserRoles PRIMARY KEY (UserId, RoleId),
    CONSTRAINT FK_AspNetUserRoles_AspNetRoles_RoleId FOREIGN KEY (RoleId) REFERENCES AspNetRoles(Id) ON DELETE CASCADE,
    CONSTRAINT FK_AspNetUserRoles_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE CASCADE
);
GO

-- Table: AspNetUserTokens
CREATE TABLE AspNetUserTokens (
    UserId NVARCHAR(450) NOT NULL,
    LoginProvider NVARCHAR(450) NOT NULL,
    Name NVARCHAR(450) NOT NULL,
    Value NVARCHAR(MAX),
    CONSTRAINT PK_AspNetUserTokens PRIMARY KEY (UserId, LoginProvider, Name),
    CONSTRAINT FK_AspNetUserTokens_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE CASCADE
);
GO

-- Table: PasswordHistories
CREATE TABLE PasswordHistories (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId NVARCHAR(450) NOT NULL,
    PasswordHash NVARCHAR(MAX) NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    ChangedBy NVARCHAR(256),
    ChangeIpAddress NVARCHAR(45),
    CONSTRAINT FK_PasswordHistories_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE CASCADE
);
GO

-- Table: Teams
CREATE TABLE Teams (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500),
    TeamLeadId NVARCHAR(450),
    IsActive BIT NOT NULL,
    Color NVARCHAR(50),
    CreatedBy NVARCHAR(256) NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256),
    ModifiedDate DATETIME2(7),
    CONSTRAINT FK_Teams_AspNetUsers_TeamLeadId FOREIGN KEY (TeamLeadId) REFERENCES AspNetUsers(Id) ON DELETE SET NULL
);
GO

-- Table: CCIReferences
CREATE TABLE CCIReferences (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    CCIControlId INT NOT NULL,
    Creator NVARCHAR(100) NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    Version NVARCHAR(50),
    Location NVARCHAR(500),
    [Index] NVARCHAR(200) NOT NULL,
    ControlFamily NVARCHAR(50),
    ControlNumber NVARCHAR(50),
    ControlEnhancement NVARCHAR(50),
    ControlPart NVARCHAR(200),
    CreatedDate DATETIME2(7) NOT NULL,
    CONSTRAINT FK_CCIReferences_CCIControls_CCIControlId FOREIGN KEY (CCIControlId) REFERENCES CCIControls(Id) ON DELETE CASCADE
);
GO

-- Table: Documents
CREATE TABLE Documents (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    EvidenceFileId INT NOT NULL,
    FolderId INT,
    DocumentTitle NVARCHAR(500) NOT NULL,
    DocumentNumber NVARCHAR(100),
    DocumentType NVARCHAR(100) NOT NULL,
    DocumentOwner NVARCHAR(256),
    Status NVARCHAR(50) NOT NULL,
    PublishDate DATETIME2(7),
    ReviewDate DATETIME2(7),
    ExpirationDate DATETIME2(7),
    NextReviewer NVARCHAR(256),
    IsCheckedOut BIT NOT NULL,
    CheckedOutBy NVARCHAR(256),
    CheckedOutDate DATETIME2(7),
    CheckOutNotes NVARCHAR(1000),
    RequiresApproval BIT NOT NULL,
    ApprovedBy NVARCHAR(256),
    ApprovedDate DATETIME2(7),
    ApprovalNotes NVARCHAR(2000),
    AccessLevel NVARCHAR(50) NOT NULL,
    InheritPermissions BIT NOT NULL,
    RelatedDocuments NVARCHAR(1000),
    Keywords NVARCHAR(1000),
    Summary NVARCHAR(2000),
    ComplianceFramework NVARCHAR(200),
    ControlReferences NVARCHAR(1000),
    IsCritical BIT NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_Documents_DocumentFolders_FolderId FOREIGN KEY (FolderId) REFERENCES DocumentFolders(Id) ON DELETE SET NULL,
    CONSTRAINT FK_Documents_EvidenceFiles_EvidenceFileId FOREIGN KEY (EvidenceFileId) REFERENCES EvidenceFiles(Id)
);
GO

-- Table: GeneratedReports
CREATE TABLE GeneratedReports (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ReportId INT NOT NULL,
    EvidenceFileId INT NOT NULL,
    GeneratedDate DATETIME2(7) NOT NULL,
    GeneratedBy NVARCHAR(256) NOT NULL,
    Status NVARCHAR(50) NOT NULL,
    ErrorMessage NVARCHAR(MAX),
    Parameters NVARCHAR(MAX),
    CONSTRAINT FK_GeneratedReports_EvidenceFiles_EvidenceFileId FOREIGN KEY (EvidenceFileId) REFERENCES EvidenceFiles(Id),
    CONSTRAINT FK_GeneratedReports_Reports_ReportId FOREIGN KEY (ReportId) REFERENCES Reports(Id) ON DELETE CASCADE
);
GO

-- Table: Assets
CREATE TABLE Assets (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Type INT NOT NULL,
    DeviceCategory NVARCHAR(100),
    OperatingSystem NVARCHAR(100),
    Description NVARCHAR(500),
    Status INT NOT NULL,
    IPAddresses NVARCHAR(500),
    MACAddress NVARCHAR(17),
    Hostname NVARCHAR(100),
    SerialNumber NVARCHAR(100),
    AssetTag NVARCHAR(50),
    Manufacturer NVARCHAR(100),
    Model NVARCHAR(100),
    PurchaseDate DATETIME2(7),
    WarrantyExpiration DATETIME2(7),
    CreatedDate DATETIME2(7) NOT NULL,
    LastModifiedDate DATETIME2(7),
    CreatedBy NVARCHAR(256),
    ModifiedBy NVARCHAR(256),
    SiteId INT NOT NULL,
    CONSTRAINT FK_Assets_Sites_SiteId FOREIGN KEY (SiteId) REFERENCES Sites(Id)
);
GO

-- Table: CCIAssessments
CREATE TABLE CCIAssessments (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    CCINumber NVARCHAR(20) NOT NULL,
    ControlId NVARCHAR(50) NOT NULL,
    SiteId INT NOT NULL,
    Status NVARCHAR(50) NOT NULL,
    AffectsConfidentiality BIT NOT NULL,
    AffectsIntegrity BIT NOT NULL,
    AffectsAvailability BIT NOT NULL,
    RiskAssessmentNotes NVARCHAR(MAX),
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_CCIAssessments_Sites_SiteId FOREIGN KEY (SiteId) REFERENCES Sites(Id)
);
GO

-- Table: ConMonStrategies
CREATE TABLE ConMonStrategies (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    SiteId INT NOT NULL,
    StrategyName NVARCHAR(200) NOT NULL,
    Version NVARCHAR(50) NOT NULL,
    EffectiveDate DATETIME2(7) NOT NULL,
    ReviewDate DATETIME2(7),
    Status NVARCHAR(50) NOT NULL,
    Objective NVARCHAR(MAX),
    Scope NVARCHAR(MAX),
    Methodology NVARCHAR(MAX),
    Roles NVARCHAR(MAX),
    DefaultAssessmentFrequencyDays INT NOT NULL,
    DefaultVulnScanFrequencyDays INT NOT NULL,
    DefaultReviewFrequencyDays INT NOT NULL,
    DaysPriorToAlert INT NOT NULL,
    AutoCreateCalendarEvents BIT NOT NULL,
    ApprovedBy NVARCHAR(100),
    ApprovalDate DATETIME2(7),
    ApprovalComments NVARCHAR(MAX),
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(100) NOT NULL,
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(100) NOT NULL,
    IsDeleted BIT NOT NULL,
    DeletedDate DATETIME2(7),
    DeletedBy NVARCHAR(100),
    CONSTRAINT FK_ConMonStrategies_Sites_SiteId FOREIGN KEY (SiteId) REFERENCES Sites(Id)
);
GO

-- Table: ControlImplementations
CREATE TABLE ControlImplementations (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ControlId NVARCHAR(50) NOT NULL,
    SiteId INT NOT NULL,
    CategorizeStatus NVARCHAR(MAX) NOT NULL,
    SelectStatus NVARCHAR(MAX) NOT NULL,
    ImplementStatus NVARCHAR(MAX) NOT NULL,
    AssessStatus NVARCHAR(MAX) NOT NULL,
    AuthorizeStatus NVARCHAR(MAX) NOT NULL,
    MonitorStatus NVARCHAR(MAX) NOT NULL,
    ImplementationStatus NVARCHAR(50) NOT NULL,
    ComplianceStatus NVARCHAR(50) NOT NULL,
    ImplementationDescription NVARCHAR(MAX),
    ResponsibleParty NVARCHAR(MAX),
    TargetCompletionDate DATETIME2(7),
    ActualCompletionDate DATETIME2(7),
    AssessmentMethod NVARCHAR(MAX),
    LastAssessmentDate DATETIME2(7),
    AssessmentFindings NVARCHAR(MAX),
    Assessor NVARCHAR(MAX),
    HasPOAM BIT NOT NULL,
    POAMDescription NVARCHAR(MAX),
    POAMDueDate DATETIME2(7),
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256) NOT NULL,
    Notes NVARCHAR(MAX),
    CONSTRAINT FK_ControlImplementations_Sites_SiteId FOREIGN KEY (SiteId) REFERENCES Sites(Id)
);
GO

-- Table: ControlStatuses
CREATE TABLE ControlStatuses (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ControlId NVARCHAR(50) NOT NULL,
    SiteId INT NOT NULL,
    Status NVARCHAR(50) NOT NULL,
    IsManualOverride BIT NOT NULL,
    OverrideReason NVARCHAR(MAX),
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_ControlStatuses_Sites_SiteId FOREIGN KEY (SiteId) REFERENCES Sites(Id)
);
GO

-- Table: POAMs
CREATE TABLE POAMs (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    POAMNumber NVARCHAR(50) NOT NULL,
    Title NVARCHAR(500) NOT NULL,
    SiteId INT NOT NULL,
    ControlId NVARCHAR(50) NOT NULL,
    CCIReferences NVARCHAR(MAX),
    VulnerabilityIds NVARCHAR(MAX),
    WeaknessDescription NVARCHAR(MAX) NOT NULL,
    WeaknessSource NVARCHAR(100) NOT NULL,
    RiskLevel NVARCHAR(20) NOT NULL,
    Likelihood NVARCHAR(20) NOT NULL,
    Impact NVARCHAR(20) NOT NULL,
    RiskAssessment NVARCHAR(MAX) NOT NULL,
    AffectsConfidentiality BIT NOT NULL,
    AffectsIntegrity BIT NOT NULL,
    AffectsAvailability BIT NOT NULL,
    MitigationStrategy NVARCHAR(MAX) NOT NULL,
    MitigationType NVARCHAR(50) NOT NULL,
    TemporaryMitigations NVARCHAR(MAX),
    ResourcesRequired NVARCHAR(MAX),
    ScheduledStartDate DATETIME2(7),
    ScheduledCompletionDate DATETIME2(7),
    ActualStartDate DATETIME2(7),
    ActualCompletionDate DATETIME2(7),
    ExtensionRequestDate DATETIME2(7),
    ExtensionJustification NVARCHAR(MAX),
    Status NVARCHAR(50) NOT NULL,
    ResolutionType NVARCHAR(MAX),
    StatusComments NVARCHAR(MAX),
    LastReviewDate DATETIME2(7),
    ReviewedBy NVARCHAR(256),
    AssignedTo NVARCHAR(256),
    AssignedToUserId NVARCHAR(450),
    AssignedToTeamId INT,
    EstimatedCost DECIMAL(18,2),
    ActualCost DECIMAL(18,2),
    CostJustification NVARCHAR(MAX),
    Dependencies NVARCHAR(MAX),
    Blockers NVARCHAR(MAX),
    RelatedPOAMs NVARCHAR(MAX),
    EvidenceOfCompletion NVARCHAR(MAX),
    CompletionNotes NVARCHAR(MAX),
    ClosureJustification NVARCHAR(MAX),
    TestPlan NVARCHAR(MAX),
    TestResults NVARCHAR(MAX),
    TestDate DATETIME2(7),
    TestedBy NVARCHAR(256),
    ATOPackageVersion NVARCHAR(50),
    SubmittedToAO DATETIME2(7),
    ApprovedByAO DATETIME2(7),
    AOComments NVARCHAR(MAX),
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_POAMs_AspNetUsers_AssignedToUserId FOREIGN KEY (AssignedToUserId) REFERENCES AspNetUsers(Id) ON DELETE SET NULL,
    CONSTRAINT FK_POAMs_Sites_SiteId FOREIGN KEY (SiteId) REFERENCES Sites(Id),
    CONSTRAINT FK_POAMs_Teams_AssignedToTeamId FOREIGN KEY (AssignedToTeamId) REFERENCES Teams(Id) ON DELETE SET NULL
);
GO

-- Table: TeamChannels
CREATE TABLE TeamChannels (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TeamId INT NOT NULL,
    Name NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500),
    IsDefault BIT NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    ModifiedDate DATETIME2(7),
    ModifiedBy NVARCHAR(256),
    IsActive BIT NOT NULL,
    CONSTRAINT FK_TeamChannels_Teams_TeamId FOREIGN KEY (TeamId) REFERENCES Teams(Id) ON DELETE CASCADE
);
GO

-- Table: UserTeamMemberships
CREATE TABLE UserTeamMemberships (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId NVARCHAR(450) NOT NULL,
    TeamId INT NOT NULL,
    Role NVARCHAR(50),
    JoinedDate DATETIME2(7) NOT NULL,
    IsActive BIT NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256),
    ModifiedDate DATETIME2(7),
    CONSTRAINT FK_UserTeamMemberships_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    CONSTRAINT FK_UserTeamMemberships_Teams_TeamId FOREIGN KEY (TeamId) REFERENCES Teams(Id) ON DELETE CASCADE
);
GO

-- Table: DocumentComments
CREATE TABLE DocumentComments (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    DocumentId INT NOT NULL,
    CommentText NVARCHAR(4000) NOT NULL,
    CommentType NVARCHAR(50) NOT NULL,
    ParentCommentId INT,
    IsResolved BIT NOT NULL,
    ResolvedDate DATETIME2(7),
    ResolvedBy NVARCHAR(256),
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_DocumentComments_DocumentComments_ParentCommentId FOREIGN KEY (ParentCommentId) REFERENCES DocumentComments(Id),
    CONSTRAINT FK_DocumentComments_Documents_DocumentId FOREIGN KEY (DocumentId) REFERENCES Documents(Id) ON DELETE CASCADE
);
GO

-- Table: DocumentPermissions
CREATE TABLE DocumentPermissions (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    DocumentId INT,
    FolderId INT,
    UserId NVARCHAR(450),
    TeamId INT,
    RoleName NVARCHAR(100),
    PermissionType NVARCHAR(50) NOT NULL,
    AllowDownload BIT NOT NULL,
    AllowPrint BIT NOT NULL,
    GrantedDate DATETIME2(7) NOT NULL,
    GrantedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_DocumentPermissions_DocumentFolders_FolderId FOREIGN KEY (FolderId) REFERENCES DocumentFolders(Id) ON DELETE CASCADE,
    CONSTRAINT FK_DocumentPermissions_Documents_DocumentId FOREIGN KEY (DocumentId) REFERENCES Documents(Id) ON DELETE CASCADE
);
GO

-- Table: DocumentReviews
CREATE TABLE DocumentReviews (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    DocumentId INT NOT NULL,
    ReviewDate DATETIME2(7) NOT NULL,
    ReviewedBy NVARCHAR(256) NOT NULL,
    ReviewStatus NVARCHAR(50) NOT NULL,
    ReviewNotes NVARCHAR(2000),
    Outcome NVARCHAR(100),
    NextReviewDate DATETIME2(7),
    RecommendedActions NVARCHAR(2000),
    CreatedDate DATETIME2(7) NOT NULL,
    CONSTRAINT FK_DocumentReviews_Documents_DocumentId FOREIGN KEY (DocumentId) REFERENCES Documents(Id) ON DELETE CASCADE
);
GO

-- Table: AssetFindings
CREATE TABLE AssetFindings (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    AssetId INT NOT NULL,
    RuleId NVARCHAR(500) NOT NULL,
    VulnId NVARCHAR(50),
    GroupId NVARCHAR(50),
    RuleVersion NVARCHAR(100),
    StigId NVARCHAR(100),
    LegacyIds NVARCHAR(500),
    CCIReferences NVARCHAR(1000),
    Result NVARCHAR(50) NOT NULL,
    Severity NVARCHAR(50),
    CAT NVARCHAR(10),
    Weight DECIMAL(18,2),
    CheckTime DATETIME2(7),
    Message NVARCHAR(MAX),
    FindingDetails NVARCHAR(MAX),
    Comments NVARCHAR(MAX),
    SeverityOverride NVARCHAR(MAX),
    SeverityJustification NVARCHAR(MAX),
    CheckSystem NVARCHAR(500),
    CheckContentRef NVARCHAR(500),
    FixId NVARCHAR(500),
    IsRemediated BIT NOT NULL,
    RemediatedDate DATETIME2(7),
    RemediatedBy NVARCHAR(100),
    RemediationNotes NVARCHAR(MAX),
    BenchmarkId NVARCHAR(255),
    FirstDetectedDate DATETIME2(7) NOT NULL,
    LastScanDate DATETIME2(7) NOT NULL,
    LastScanFileName NVARCHAR(500),
    LastStatusChangeDate DATETIME2(7),
    PreviousResult NVARCHAR(50),
    LastModifiedDate DATETIME2(7),
    ModifiedBy NVARCHAR(100),
    CONSTRAINT FK_AssetFindings_Assets_AssetId FOREIGN KEY (AssetId) REFERENCES Assets(Id)
);
GO

-- Table: AssetScans
CREATE TABLE AssetScans (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    AssetId INT NOT NULL,
    Hostname NVARCHAR(255),
    IPAddresses NVARCHAR(500),
    MACAddress NVARCHAR(100),
    TargetIdRef NVARCHAR(100),
    ScanStartTime DATETIME2(7) NOT NULL,
    ScanEndTime DATETIME2(7),
    TestSystem NVARCHAR(200),
    ToolName NVARCHAR(100),
    ToolVersion NVARCHAR(50),
    BenchmarkId NVARCHAR(255) NOT NULL,
    BenchmarkTitle NVARCHAR(500),
    BenchmarkVersion NVARCHAR(100),
    STIGId NVARCHAR(100),
    ReleaseInfo NVARCHAR(500),
    ProfileId NVARCHAR(255),
    ProfileTitle NVARCHAR(200),
    TotalRules INT NOT NULL,
    PassCount INT NOT NULL,
    FailCount INT NOT NULL,
    NotCheckedCount INT NOT NULL,
    NotApplicableCount INT NOT NULL,
    ErrorCount INT NOT NULL,
    UnknownCount INT NOT NULL,
    DefaultScore DECIMAL(18,2),
    FlatScore DECIMAL(18,2),
    AbsoluteScore DECIMAL(18,2),
    ImportDate DATETIME2(7) NOT NULL,
    ImportedBy NVARCHAR(100),
    SourceFileName NVARCHAR(500) NOT NULL,
    SourceFilePath NVARCHAR(1000),
    Classification NVARCHAR(50),
    Notes NVARCHAR(MAX),
    LastModifiedDate DATETIME2(7),
    ModifiedBy NVARCHAR(100),
    CONSTRAINT FK_AssetScans_Assets_AssetId FOREIGN KEY (AssetId) REFERENCES Assets(Id)
);
GO

-- Table: Checklists
CREATE TABLE Checklists (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX),
    AssetId INT NOT NULL,
    BenchmarkId NVARCHAR(255),
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(100),
    LastModifiedDate DATETIME2(7),
    ModifiedBy NVARCHAR(100),
    Status NVARCHAR(50) NOT NULL,
    SubmittedDate DATETIME2(7),
    SubmittedBy NVARCHAR(100),
    ApprovedDate DATETIME2(7),
    ApprovedBy NVARCHAR(100),
    Notes NVARCHAR(MAX),
    TotalItems INT NOT NULL,
    CompletedItems INT NOT NULL,
    FailedItems INT NOT NULL,
    PassedItems INT NOT NULL,
    CONSTRAINT FK_Checklists_Assets_AssetId FOREIGN KEY (AssetId) REFERENCES Assets(Id)
);
GO

-- Table: PPSMEntries
CREATE TABLE PPSMEntries (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    PortNumber INT NOT NULL,
    Protocol NVARCHAR(10) NOT NULL,
    ServiceName NVARCHAR(200) NOT NULL,
    ServiceDescription NVARCHAR(1000),
    Status INT NOT NULL,
    Direction INT NOT NULL,
    IsApproved BIT NOT NULL,
    ApprovalDate DATETIME2(7),
    ApprovedBy NVARCHAR(256),
    Justification NVARCHAR(2000),
    RiskLevel INT NOT NULL,
    Source NVARCHAR(500),
    Destination NVARCHAR(500),
    Notes NVARCHAR(2000),
    AssetId INT NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    LastModifiedDate DATETIME2(7),
    CreatedBy NVARCHAR(256),
    ModifiedBy NVARCHAR(256),
    CONSTRAINT FK_PPSMEntries_Assets_AssetId FOREIGN KEY (AssetId) REFERENCES Assets(Id)
);
GO

-- Table: ScanImportHistory
CREATE TABLE ScanImportHistory (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    AssetId INT NOT NULL,
    ImportDate DATETIME2(7) NOT NULL,
    ImportedBy NVARCHAR(100),
    SourceFileName NVARCHAR(500) NOT NULL,
    SourceFilePath NVARCHAR(1000),
    ScanStartTime DATETIME2(7) NOT NULL,
    ScanEndTime DATETIME2(7),
    Hostname NVARCHAR(255),
    IPAddresses NVARCHAR(500),
    MACAddress NVARCHAR(100),
    BenchmarkId NVARCHAR(255) NOT NULL,
    BenchmarkTitle NVARCHAR(500),
    BenchmarkVersion NVARCHAR(100),
    STIGId NVARCHAR(100),
    ReleaseInfo NVARCHAR(500),
    ProfileId NVARCHAR(255),
    ProfileTitle NVARCHAR(200),
    TestSystem NVARCHAR(200),
    ToolName NVARCHAR(100),
    ToolVersion NVARCHAR(50),
    TotalRulesProcessed INT NOT NULL,
    FindingsAdded INT NOT NULL,
    FindingsUpdated INT NOT NULL,
    Notes NVARCHAR(MAX),
    CONSTRAINT FK_ScanImportHistory_Assets_AssetId FOREIGN KEY (AssetId) REFERENCES Assets(Id)
);
GO

-- Table: SecurityTestPlans
CREATE TABLE SecurityTestPlans (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    STPNumber NVARCHAR(50) NOT NULL,
    Title NVARCHAR(500) NOT NULL,
    SiteId INT NOT NULL,
    AssetId INT NOT NULL,
    TestObjective NVARCHAR(MAX) NOT NULL,
    TestEnvironment NVARCHAR(50) NOT NULL,
    TestingPeriodStart DATETIME2(7),
    TestingPeriodEnd DATETIME2(7),
    Status NVARCHAR(50) NOT NULL,
    ResolutionType NVARCHAR(MAX),
    PercentComplete INT NOT NULL,
    CreatedBy NVARCHAR(256),
    ReviewedBy NVARCHAR(256),
    ApprovedBy NVARCHAR(256),
    ReviewDate DATETIME2(7),
    ApprovalDate DATETIME2(7),
    Notes NVARCHAR(MAX),
    ReviewNotes NVARCHAR(MAX),
    CreatedDate DATETIME2(7) NOT NULL,
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_SecurityTestPlans_Assets_AssetId FOREIGN KEY (AssetId) REFERENCES Assets(Id),
    CONSTRAINT FK_SecurityTestPlans_Sites_SiteId FOREIGN KEY (SiteId) REFERENCES Sites(Id)
);
GO

-- Table: SoftwareInstallations
CREATE TABLE SoftwareInstallations (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Vendor NVARCHAR(200) NOT NULL,
    Version NVARCHAR(100) NOT NULL,
    BuildNumber NVARCHAR(100),
    Category INT NOT NULL,
    Type INT NOT NULL,
    Description NVARCHAR(2000),
    InstallationDate DATETIME2(7),
    InstallationPath NVARCHAR(500),
    InstallSizeMB DECIMAL(18,2),
    LicenseType INT NOT NULL,
    LicenseKey NVARCHAR(500),
    LicenseExpiration DATETIME2(7),
    LicenseCount INT,
    LicenseCost DECIMAL(18,2),
    PurchaseOrderNumber NVARCHAR(100),
    IsLicensed BIT NOT NULL,
    LatestVersion NVARCHAR(100),
    LastUpdateCheck DATETIME2(7),
    AutoUpdateEnabled BIT NOT NULL,
    LastPatchedDate DATETIME2(7),
    SecurityStatus INT NOT NULL,
    ComplianceStatus INT NOT NULL,
    HasKnownVulnerabilities BIT NOT NULL,
    VulnerabilityDetails NVARCHAR(2000),
    CVEReferences NVARCHAR(1000),
    IsSTIGCompliant BIT,
    IsFISMAApproved BIT,
    ATOStatus INT,
    ATOExpirationDate DATETIME2(7),
    SupportEndDate DATETIME2(7),
    ExtendedSupportEndDate DATETIME2(7),
    SupportContact NVARCHAR(200),
    SupportPhone NVARCHAR(100),
    SupportEmail NVARCHAR(200),
    SupportWebsite NVARCHAR(500),
    SHA256Hash NVARCHAR(128),
    MD5Hash NVARCHAR(64),
    DigitalSignatureVerified BIT,
    DigitalSignatureIssuer NVARCHAR(500),
    ConfigurationManagementID NVARCHAR(100),
    IsBaselineSoftware BIT NOT NULL,
    IsApproved BIT NOT NULL,
    ApprovalDate DATETIME2(7),
    ApprovedBy NVARCHAR(256),
    ApprovalJustification NVARCHAR(2000),
    Notes NVARCHAR(2000),
    DocumentationURL NVARCHAR(500),
    AssetId INT NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    LastModifiedDate DATETIME2(7),
    CreatedBy NVARCHAR(256),
    ModifiedBy NVARCHAR(256),
    CONSTRAINT FK_SoftwareInstallations_Assets_AssetId FOREIGN KEY (AssetId) REFERENCES Assets(Id)
);
GO

-- Table: ConMonRequirements
CREATE TABLE ConMonRequirements (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ConMonStrategyId INT NOT NULL,
    ControlId NVARCHAR(50) NOT NULL,
    CCINumber NVARCHAR(20),
    ControlImplementationId INT,
    RequirementName NVARCHAR(200) NOT NULL,
    RequirementDescription NVARCHAR(MAX),
    MonitoringType INT NOT NULL,
    AssessmentMethod INT NOT NULL,
    Frequency INT NOT NULL,
    FrequencyIntervalDays INT NOT NULL,
    StartDate DATETIME2(7),
    NextDueDate DATETIME2(7),
    IsContinuous BIT NOT NULL,
    IsEventTriggered BIT NOT NULL,
    TriggerConditions NVARCHAR(500),
    RequiredEvidenceTypes NVARCHAR(500),
    RequiresEvidence BIT NOT NULL,
    MinimumEvidenceCount INT,
    AssignedTo NVARCHAR(100),
    ResponsibleRole NVARCHAR(100),
    AutoCreateCalendarEvent BIT NOT NULL,
    CalendarEventType INT NOT NULL,
    CalendarEventColor NVARCHAR(20),
    ReminderDaysBefore INT,
    Priority NVARCHAR(20) NOT NULL,
    IsMandatory BIT NOT NULL,
    IsActive BIT NOT NULL,
    Status NVARCHAR(50) NOT NULL,
    SuspensionReason NVARCHAR(500),
    CompletionCount INT NOT NULL,
    LastCompletedDate DATETIME2(7),
    LastCompletedBy NVARCHAR(100),
    OverdueCount INT NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(100) NOT NULL,
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(100) NOT NULL,
    IsDeleted BIT NOT NULL,
    DeletedDate DATETIME2(7),
    DeletedBy NVARCHAR(100),
    CONSTRAINT FK_ConMonRequirements_ConMonStrategies_ConMonStrategyId FOREIGN KEY (ConMonStrategyId) REFERENCES ConMonStrategies(Id) ON DELETE CASCADE,
    CONSTRAINT FK_ConMonRequirements_ControlImplementations_ControlImplementationId FOREIGN KEY (ControlImplementationId) REFERENCES ControlImplementations(Id) ON DELETE SET NULL
);
GO

-- Table: ControlEvidence
CREATE TABLE ControlEvidence (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ControlImplementationId INT NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX),
    EvidenceType NVARCHAR(50) NOT NULL,
    FilePath NVARCHAR(MAX),
    URL NVARCHAR(MAX),
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_ControlEvidence_ControlImplementations_ControlImplementationId FOREIGN KEY (ControlImplementationId) REFERENCES ControlImplementations(Id) ON DELETE CASCADE
);
GO

-- Table: Milestones
CREATE TABLE Milestones (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    POAMId INT,
    ControlImplementationId INT,
    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX),
    Status NVARCHAR(50) NOT NULL,
    ResolutionType NVARCHAR(MAX),
    Priority INT NOT NULL,
    ScheduledStartDate DATETIME2(7),
    ScheduledCompletionDate DATETIME2(7),
    ActualStartDate DATETIME2(7),
    ActualCompletionDate DATETIME2(7),
    AssignedTo NVARCHAR(256),
    AssignedToUserId NVARCHAR(450),
    Team NVARCHAR(256),
    AssignedToTeamId INT,
    CompletionNotes NVARCHAR(MAX),
    DependsOn NVARCHAR(MAX),
    Blockers NVARCHAR(MAX),
    EstimatedCost DECIMAL(18,2),
    ActualCost DECIMAL(18,2),
    ResourcesRequired NVARCHAR(MAX),
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_Milestones_AspNetUsers_AssignedToUserId FOREIGN KEY (AssignedToUserId) REFERENCES AspNetUsers(Id) ON DELETE SET NULL,
    CONSTRAINT FK_Milestones_ControlImplementations_ControlImplementationId FOREIGN KEY (ControlImplementationId) REFERENCES ControlImplementations(Id) ON DELETE CASCADE,
    CONSTRAINT FK_Milestones_POAMs_POAMId FOREIGN KEY (POAMId) REFERENCES POAMs(Id) ON DELETE CASCADE,
    CONSTRAINT FK_Milestones_Teams_AssignedToTeamId FOREIGN KEY (AssignedToTeamId) REFERENCES Teams(Id) ON DELETE SET NULL
);
GO

-- Table: POAMAttachments
CREATE TABLE POAMAttachments (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    POAMId INT NOT NULL,
    FileName NVARCHAR(500) NOT NULL,
    FileDescription NVARCHAR(MAX),
    FilePath NVARCHAR(1000) NOT NULL,
    FileType NVARCHAR(100) NOT NULL,
    FileSize BIGINT NOT NULL,
    UploadedDate DATETIME2(7) NOT NULL,
    UploadedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_POAMAttachments_POAMs_POAMId FOREIGN KEY (POAMId) REFERENCES POAMs(Id) ON DELETE CASCADE
);
GO

-- Table: POAMComments
CREATE TABLE POAMComments (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    POAMId INT NOT NULL,
    CommentText NVARCHAR(MAX) NOT NULL,
    CommentType NVARCHAR(50) NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_POAMComments_POAMs_POAMId FOREIGN KEY (POAMId) REFERENCES POAMs(Id) ON DELETE CASCADE
);
GO

-- Table: POAMEvidences
CREATE TABLE POAMEvidences (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    POAMId INT NOT NULL,
    EvidenceFileId INT NOT NULL,
    LinkType NVARCHAR(100) NOT NULL,
    Notes NVARCHAR(2000),
    LinkedDate DATETIME2(7) NOT NULL,
    LinkedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_POAMEvidences_EvidenceFiles_EvidenceFileId FOREIGN KEY (EvidenceFileId) REFERENCES EvidenceFiles(Id),
    CONSTRAINT FK_POAMEvidences_POAMs_POAMId FOREIGN KEY (POAMId) REFERENCES POAMs(Id) ON DELETE CASCADE
);
GO

-- Table: TeamMessages
CREATE TABLE TeamMessages (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TeamId INT NOT NULL,
    ChannelId INT NOT NULL,
    UserId NVARCHAR(450) NOT NULL,
    Content NVARCHAR(2000) NOT NULL,
    Type INT NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    ModifiedDate DATETIME2(7),
    IsEdited BIT NOT NULL,
    IsDeleted BIT NOT NULL,
    ReferencedEntityType NVARCHAR(50),
    ReferencedEntityId INT,
    CONSTRAINT FK_TeamMessages_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id),
    CONSTRAINT FK_TeamMessages_TeamChannels_ChannelId FOREIGN KEY (ChannelId) REFERENCES TeamChannels(Id),
    CONSTRAINT FK_TeamMessages_Teams_TeamId FOREIGN KEY (TeamId) REFERENCES Teams(Id) ON DELETE CASCADE
);
GO

-- Table: ChecklistItems
CREATE TABLE ChecklistItems (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ChecklistId INT NOT NULL,
    FindingId INT NOT NULL,
    Comments NVARCHAR(MAX),
    RemediationPlan NVARCHAR(MAX),
    TargetRemediationDate DATETIME2(7),
    AssignedTo NVARCHAR(100),
    StatusOverride NVARCHAR(50),
    StatusJustification NVARCHAR(MAX),
    CreatedDate DATETIME2(7) NOT NULL,
    LastModifiedDate DATETIME2(7),
    ModifiedBy NVARCHAR(100),
    CONSTRAINT FK_ChecklistItems_AssetFindings_FindingId FOREIGN KEY (FindingId) REFERENCES AssetFindings(Id),
    CONSTRAINT FK_ChecklistItems_Checklists_ChecklistId FOREIGN KEY (ChecklistId) REFERENCES Checklists(Id) ON DELETE CASCADE
);
GO

-- Table: CalendarEvents
CREATE TABLE CalendarEvents (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Title NVARCHAR(500) NOT NULL,
    Description NVARCHAR(4000),
    EventType INT NOT NULL,
    EventCategory NVARCHAR(100) NOT NULL,
    StartDate DATETIME2(7) NOT NULL,
    EndDate DATETIME2(7),
    IsAllDay BIT NOT NULL,
    TimeZone NVARCHAR(100),
    IsRecurring BIT NOT NULL,
    RecurrencePattern NVARCHAR(100),
    RecurrenceInterval INT,
    RecurrenceEndDate DATETIME2(7),
    RecurrenceDaysOfWeek NVARCHAR(200),
    Color NVARCHAR(50) NOT NULL,
    Icon NVARCHAR(50),
    POAMId INT,
    STPId INT,
    DocumentId INT,
    ConMonActivityId INT,
    Status NVARCHAR(50) NOT NULL,
    IsCompleted BIT NOT NULL,
    CompletedDate DATETIME2(7),
    CompletionNotes NVARCHAR(4000),
    SendReminder BIT NOT NULL,
    ReminderDaysBefore INT,
    LastReminderSent DATETIME2(7),
    AssignedTo NVARCHAR(1000),
    Attendees NVARCHAR(2000),
    Location NVARCHAR(500),
    MeetingUrl NVARCHAR(1000),
    Resources NVARCHAR(2000),
    Priority NVARCHAR(50) NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256) NOT NULL,
    IsDeleted BIT NOT NULL,
    DeletedDate DATETIME2(7),
    DeletedBy NVARCHAR(256),
    CONSTRAINT FK_CalendarEvents_Documents_DocumentId FOREIGN KEY (DocumentId) REFERENCES Documents(Id) ON DELETE SET NULL,
    CONSTRAINT FK_CalendarEvents_POAMs_POAMId FOREIGN KEY (POAMId) REFERENCES POAMs(Id) ON DELETE SET NULL,
    CONSTRAINT FK_CalendarEvents_SecurityTestPlans_STPId FOREIGN KEY (STPId) REFERENCES SecurityTestPlans(Id) ON DELETE SET NULL
);
GO

-- Table: STPActivityLogs
CREATE TABLE STPActivityLogs (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    STPId INT NOT NULL,
    ActivityType NVARCHAR(100) NOT NULL,
    Description NVARCHAR(MAX) NOT NULL,
    RelatedData NVARCHAR(MAX),
    PerformedBy NVARCHAR(256) NOT NULL,
    Timestamp DATETIME2(7) NOT NULL,
    CONSTRAINT FK_STPActivityLogs_SecurityTestPlans_STPId FOREIGN KEY (STPId) REFERENCES SecurityTestPlans(Id) ON DELETE CASCADE
);
GO

-- Table: STPControlScopes
CREATE TABLE STPControlScopes (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    STPId INT NOT NULL,
    ControlId NVARCHAR(50) NOT NULL,
    ControlName NVARCHAR(500) NOT NULL,
    ControlFamily NVARCHAR(50) NOT NULL,
    TotalCCIs INT NOT NULL,
    TotalTestCases INT NOT NULL,
    PassedTestCases INT NOT NULL,
    FailedTestCases INT NOT NULL,
    InProgressTestCases INT NOT NULL,
    NotStartedTestCases INT NOT NULL,
    NotApplicableTestCases INT NOT NULL,
    CompletionPercentage INT NOT NULL,
    CONSTRAINT FK_STPControlScopes_SecurityTestPlans_STPId FOREIGN KEY (STPId) REFERENCES SecurityTestPlans(Id) ON DELETE CASCADE
);
GO

-- Table: STPTestCases
CREATE TABLE STPTestCases (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    STPId INT NOT NULL,
    ControlId NVARCHAR(50) NOT NULL,
    CCINumber NVARCHAR(20) NOT NULL,
    CCIDefinition NVARCHAR(MAX) NOT NULL,
    VulnId NVARCHAR(50) NOT NULL,
    RuleId NVARCHAR(100),
    VulnTitle NVARCHAR(MAX),
    Severity NVARCHAR(20),
    FindingId INT NOT NULL,
    TestMethod NVARCHAR(50) NOT NULL,
    TestProcedure NVARCHAR(MAX),
    ExpectedResult NVARCHAR(MAX),
    TestStatus NVARCHAR(50) NOT NULL,
    TestResult NVARCHAR(MAX),
    AssignedTo NVARCHAR(256),
    AssignedToUserId NVARCHAR(450),
    AssignedToTeamId INT,
    TestDate DATETIME2(7),
    TestedBy NVARCHAR(256),
    ActualResult NVARCHAR(MAX),
    Notes NVARCHAR(MAX),
    RecommendedAction NVARCHAR(MAX),
    POAMCreated BIT NOT NULL,
    POAMId INT,
    HasEvidence BIT NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_STPTestCases_AspNetUsers_AssignedToUserId FOREIGN KEY (AssignedToUserId) REFERENCES AspNetUsers(Id) ON DELETE SET NULL,
    CONSTRAINT FK_STPTestCases_AssetFindings_FindingId FOREIGN KEY (FindingId) REFERENCES AssetFindings(Id),
    CONSTRAINT FK_STPTestCases_POAMs_POAMId FOREIGN KEY (POAMId) REFERENCES POAMs(Id) ON DELETE SET NULL,
    CONSTRAINT FK_STPTestCases_SecurityTestPlans_STPId FOREIGN KEY (STPId) REFERENCES SecurityTestPlans(Id) ON DELETE CASCADE,
    CONSTRAINT FK_STPTestCases_Teams_AssignedToTeamId FOREIGN KEY (AssignedToTeamId) REFERENCES Teams(Id) ON DELETE SET NULL
);
GO

-- Table: WorkItems
CREATE TABLE WorkItems (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX),
    Status NVARCHAR(50) NOT NULL,
    Priority NVARCHAR(50) NOT NULL,
    WorkItemType NVARCHAR(50),
    AssignedToUserId NVARCHAR(450),
    AssignedToTeamId INT,
    RelatedPOAMId INT,
    RelatedMilestoneId INT,
    RelatedSiteId INT,
    StartDate DATETIME2(7),
    DueDate DATETIME2(7),
    CompletedDate DATETIME2(7),
    EstimatedHours INT,
    ActualHours INT,
    AcceptanceCriteria NVARCHAR(2000),
    Notes NVARCHAR(2000),
    Tags NVARCHAR(500),
    IsArchived BIT NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256),
    ModifiedDate DATETIME2(7),
    CONSTRAINT FK_WorkItems_AspNetUsers_AssignedToUserId FOREIGN KEY (AssignedToUserId) REFERENCES AspNetUsers(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_WorkItems_Milestones_RelatedMilestoneId FOREIGN KEY (RelatedMilestoneId) REFERENCES Milestones(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_WorkItems_POAMs_RelatedPOAMId FOREIGN KEY (RelatedPOAMId) REFERENCES POAMs(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_WorkItems_Sites_RelatedSiteId FOREIGN KEY (RelatedSiteId) REFERENCES Sites(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_WorkItems_Teams_AssignedToTeamId FOREIGN KEY (AssignedToTeamId) REFERENCES Teams(Id) ON DELETE NO ACTION
);
GO

-- Table: ConMonActivities
CREATE TABLE ConMonActivities (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ConMonRequirementId INT NOT NULL,
    CalendarEventId INT,
    ScheduledDate DATETIME2(7) NOT NULL,
    CompletedDate DATETIME2(7),
    Status NVARCHAR(50) NOT NULL,
    CompletedBy NVARCHAR(100),
    ReviewedBy NVARCHAR(100),
    ReviewedDate DATETIME2(7),
    Result NVARCHAR(50) NOT NULL,
    Findings NVARCHAR(MAX),
    Notes NVARCHAR(MAX),
    EvidenceIds NVARCHAR(1000),
    EvidenceCount INT NOT NULL,
    IssuesIdentified BIT NOT NULL,
    POAMId INT,
    DaysOverdue INT NOT NULL,
    Duration TIME(7),
    RequiresApproval BIT NOT NULL,
    ApprovedBy NVARCHAR(100),
    ApprovalDate DATETIME2(7),
    CreatedDate DATETIME2(7) NOT NULL,
    CreatedBy NVARCHAR(100) NOT NULL,
    ModifiedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(100) NOT NULL,
    IsDeleted BIT NOT NULL,
    DeletedDate DATETIME2(7),
    DeletedBy NVARCHAR(100),
    CONSTRAINT FK_ConMonActivities_CalendarEvents_CalendarEventId FOREIGN KEY (CalendarEventId) REFERENCES CalendarEvents(Id) ON DELETE SET NULL,
    CONSTRAINT FK_ConMonActivities_ConMonRequirements_ConMonRequirementId FOREIGN KEY (ConMonRequirementId) REFERENCES ConMonRequirements(Id) ON DELETE CASCADE,
    CONSTRAINT FK_ConMonActivities_POAMs_POAMId FOREIGN KEY (POAMId) REFERENCES POAMs(Id) ON DELETE SET NULL
);
GO

-- Table: STPEvidences
CREATE TABLE STPEvidences (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    STPTestCaseId INT NOT NULL,
    FileName NVARCHAR(500) NOT NULL,
    FileDescription NVARCHAR(MAX),
    FilePath NVARCHAR(1000) NOT NULL,
    FileType NVARCHAR(100) NOT NULL,
    FileSize BIGINT NOT NULL,
    UploadedDate DATETIME2(7) NOT NULL,
    UploadedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_STPEvidences_STPTestCases_STPTestCaseId FOREIGN KEY (STPTestCaseId) REFERENCES STPTestCases(Id) ON DELETE CASCADE
);
GO

-- Table: STPTestCaseEvidences
CREATE TABLE STPTestCaseEvidences (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    STPTestCaseId INT NOT NULL,
    EvidenceFileId INT NOT NULL,
    LinkType NVARCHAR(100) NOT NULL,
    Notes NVARCHAR(2000),
    LinkedDate DATETIME2(7) NOT NULL,
    LinkedBy NVARCHAR(256) NOT NULL,
    CONSTRAINT FK_STPTestCaseEvidences_EvidenceFiles_EvidenceFileId FOREIGN KEY (EvidenceFileId) REFERENCES EvidenceFiles(Id),
    CONSTRAINT FK_STPTestCaseEvidences_STPTestCases_STPTestCaseId FOREIGN KEY (STPTestCaseId) REFERENCES STPTestCases(Id) ON DELETE CASCADE
);
GO

-- Table: WorkItemAttachments
CREATE TABLE WorkItemAttachments (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    WorkItemId INT NOT NULL,
    FileName NVARCHAR(255) NOT NULL,
    FilePath NVARCHAR(500) NOT NULL,
    FileType NVARCHAR(100),
    FileSize BIGINT NOT NULL,
    Description NVARCHAR(500),
    UploadedBy NVARCHAR(256) NOT NULL,
    UploadedDate DATETIME2(7) NOT NULL,
    CONSTRAINT FK_WorkItemAttachments_WorkItems_WorkItemId FOREIGN KEY (WorkItemId) REFERENCES WorkItems(Id) ON DELETE CASCADE
);
GO

-- Table: WorkItemComments
CREATE TABLE WorkItemComments (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    WorkItemId INT NOT NULL,
    Comment NVARCHAR(MAX) NOT NULL,
    CreatedBy NVARCHAR(256) NOT NULL,
    CreatedDate DATETIME2(7) NOT NULL,
    ModifiedBy NVARCHAR(256),
    ModifiedDate DATETIME2(7),
    CONSTRAINT FK_WorkItemComments_WorkItems_WorkItemId FOREIGN KEY (WorkItemId) REFERENCES WorkItems(Id) ON DELETE CASCADE
);
GO

-- =============================================
-- INDEXES
-- =============================================

CREATE INDEX IX_ApplicationVersions_DeployedDate ON ApplicationVersions (DeployedDate);
CREATE INDEX IX_ApplicationVersions_IsCurrent ON ApplicationVersions (IsCurrent);
CREATE INDEX IX_ApplicationVersions_Version ON ApplicationVersions (Version);
CREATE INDEX IX_AspNetRoleClaims_RoleId ON AspNetRoleClaims (RoleId);
CREATE UNIQUE INDEX RoleNameIndex ON AspNetRoles (NormalizedName) WHERE NormalizedName IS NOT NULL;
CREATE INDEX IX_AspNetUserClaims_UserId ON AspNetUserClaims (UserId);
CREATE INDEX IX_AspNetUserLogins_UserId ON AspNetUserLogins (UserId);
CREATE INDEX IX_AspNetUserRoles_RoleId ON AspNetUserRoles (RoleId);
CREATE INDEX EmailIndex ON AspNetUsers (NormalizedEmail);
CREATE UNIQUE INDEX UserNameIndex ON AspNetUsers (NormalizedUserName) WHERE NormalizedUserName IS NOT NULL;
CREATE INDEX IX_AssetFindings_AssetId ON AssetFindings (AssetId);
CREATE INDEX IX_AssetFindings_BenchmarkId ON AssetFindings (BenchmarkId);
CREATE INDEX IX_AssetFindings_IsRemediated ON AssetFindings (IsRemediated);
CREATE INDEX IX_AssetFindings_LastScanDate ON AssetFindings (LastScanDate);
CREATE INDEX IX_AssetFindings_Result ON AssetFindings (Result);
CREATE INDEX IX_AssetFindings_Severity ON AssetFindings (Severity);
CREATE INDEX IX_AssetFindings_VulnId ON AssetFindings (VulnId);
CREATE INDEX IX_Assets_AssetTag ON Assets (AssetTag);
CREATE INDEX IX_Assets_Name ON Assets (Name);
CREATE INDEX IX_Assets_SiteId ON Assets (SiteId);
CREATE INDEX IX_Assets_Status ON Assets (Status);
CREATE INDEX IX_Assets_Type ON Assets (Type);
CREATE INDEX IX_AssetScans_AssetId ON AssetScans (AssetId);
CREATE INDEX IX_AssetScans_BenchmarkId ON AssetScans (BenchmarkId);
CREATE INDEX IX_AssetScans_ImportDate ON AssetScans (ImportDate);
CREATE INDEX IX_AssetScans_ScanStartTime ON AssetScans (ScanStartTime);
CREATE INDEX IX_AssetScans_STIGId ON AssetScans (STIGId);
CREATE INDEX IX_AuditEvents_Category ON AuditEvents (Category);
CREATE INDEX IX_AuditEvents_CreatedBy ON AuditEvents (CreatedBy);
CREATE INDEX IX_AuditEvents_EventDate ON AuditEvents (EventDate);
CREATE INDEX IX_AuditEvents_IsSuccess ON AuditEvents (IsSuccess);
CREATE INDEX IX_AuditEvents_Severity ON AuditEvents (Severity);
CREATE INDEX IX_Benchmarks_BenchmarkDate ON Benchmarks (BenchmarkDate);
CREATE INDEX IX_Benchmarks_BenchmarkId ON Benchmarks (BenchmarkId);
CREATE INDEX IX_Benchmarks_IsCurrentVersion ON Benchmarks (IsCurrentVersion);
CREATE INDEX IX_Benchmarks_PreviousVersionId ON Benchmarks (PreviousVersionId);
CREATE INDEX IX_Benchmarks_Version ON Benchmarks (Version);
CREATE INDEX IX_CalendarEvents_DocumentId ON CalendarEvents (DocumentId);
CREATE INDEX IX_CalendarEvents_EndDate ON CalendarEvents (EndDate);
CREATE INDEX IX_CalendarEvents_EventCategory ON CalendarEvents (EventCategory);
CREATE INDEX IX_CalendarEvents_EventType ON CalendarEvents (EventType);
CREATE INDEX IX_CalendarEvents_IsCompleted ON CalendarEvents (IsCompleted);
CREATE INDEX IX_CalendarEvents_IsDeleted ON CalendarEvents (IsDeleted);
CREATE INDEX IX_CalendarEvents_POAMId ON CalendarEvents (POAMId);
CREATE INDEX IX_CalendarEvents_StartDate ON CalendarEvents (StartDate);
CREATE INDEX IX_CalendarEvents_Status ON CalendarEvents (Status);
CREATE INDEX IX_CalendarEvents_STPId ON CalendarEvents (STPId);
CREATE INDEX IX_CCIAssessments_CCINumber ON CCIAssessments (CCINumber);
CREATE INDEX IX_CCIAssessments_ControlId ON CCIAssessments (ControlId);
CREATE INDEX IX_CCIAssessments_SiteId ON CCIAssessments (SiteId);
CREATE INDEX IX_CCIAssessments_Status ON CCIAssessments (Status);
CREATE INDEX IX_CCIControls_CCIListVersion ON CCIControls (CCIListVersion);
CREATE UNIQUE INDEX IX_CCIControls_CCINumber ON CCIControls (CCINumber);
CREATE INDEX IX_CCIControls_ImportDate ON CCIControls (ImportDate);
CREATE INDEX IX_CCIControls_Status ON CCIControls (Status);
CREATE INDEX IX_CCIControls_Type ON CCIControls (Type);
CREATE INDEX IX_CCIReferences_CCIControlId ON CCIReferences (CCIControlId);
CREATE INDEX IX_CCIReferences_ControlFamily ON CCIReferences (ControlFamily);
CREATE INDEX IX_CCIReferences_ControlNumber ON CCIReferences (ControlNumber);
CREATE INDEX IX_CCIReferences_Creator ON CCIReferences (Creator);
CREATE INDEX IX_CCIReferences_Title ON CCIReferences (Title);
CREATE INDEX IX_CCIReferences_Version ON CCIReferences (Version);
CREATE INDEX IX_ChecklistItems_ChecklistId ON ChecklistItems (ChecklistId);
CREATE INDEX IX_ChecklistItems_FindingId ON ChecklistItems (FindingId);
CREATE INDEX IX_Checklists_AssetId ON Checklists (AssetId);
CREATE INDEX IX_Checklists_BenchmarkId ON Checklists (BenchmarkId);
CREATE INDEX IX_Checklists_CreatedDate ON Checklists (CreatedDate);
CREATE INDEX IX_Checklists_Status ON Checklists (Status);
CREATE UNIQUE INDEX IX_ConMonActivities_CalendarEventId ON ConMonActivities (CalendarEventId) WHERE CalendarEventId IS NOT NULL;
CREATE INDEX IX_ConMonActivities_CompletedDate ON ConMonActivities (CompletedDate);
CREATE INDEX IX_ConMonActivities_ConMonRequirementId ON ConMonActivities (ConMonRequirementId);
CREATE INDEX IX_ConMonActivities_IsDeleted ON ConMonActivities (IsDeleted);
CREATE INDEX IX_ConMonActivities_POAMId ON ConMonActivities (POAMId);
CREATE INDEX IX_ConMonActivities_Result ON ConMonActivities (Result);
CREATE INDEX IX_ConMonActivities_ScheduledDate ON ConMonActivities (ScheduledDate);
CREATE INDEX IX_ConMonActivities_Status ON ConMonActivities (Status);
CREATE INDEX IX_ConMonRequirements_CCINumber ON ConMonRequirements (CCINumber);
CREATE INDEX IX_ConMonRequirements_ConMonStrategyId ON ConMonRequirements (ConMonStrategyId);
CREATE INDEX IX_ConMonRequirements_ControlId ON ConMonRequirements (ControlId);
CREATE INDEX IX_ConMonRequirements_ControlImplementationId ON ConMonRequirements (ControlImplementationId);
CREATE INDEX IX_ConMonRequirements_Frequency ON ConMonRequirements (Frequency);
CREATE INDEX IX_ConMonRequirements_IsActive ON ConMonRequirements (IsActive);
CREATE INDEX IX_ConMonRequirements_IsDeleted ON ConMonRequirements (IsDeleted);
CREATE INDEX IX_ConMonRequirements_MonitoringType ON ConMonRequirements (MonitoringType);
CREATE INDEX IX_ConMonRequirements_NextDueDate ON ConMonRequirements (NextDueDate);
CREATE INDEX IX_ConMonRequirements_Priority ON ConMonRequirements (Priority);
CREATE INDEX IX_ConMonRequirements_Status ON ConMonRequirements (Status);
CREATE INDEX IX_ConMonStrategies_EffectiveDate ON ConMonStrategies (EffectiveDate);
CREATE INDEX IX_ConMonStrategies_IsDeleted ON ConMonStrategies (IsDeleted);
CREATE INDEX IX_ConMonStrategies_ReviewDate ON ConMonStrategies (ReviewDate);
CREATE INDEX IX_ConMonStrategies_SiteId ON ConMonStrategies (SiteId);
CREATE INDEX IX_ConMonStrategies_Status ON ConMonStrategies (Status);
CREATE INDEX IX_ControlEvidence_ControlImplementationId ON ControlEvidence (ControlImplementationId);
CREATE INDEX IX_ControlEvidence_EvidenceType ON ControlEvidence (EvidenceType);
CREATE INDEX IX_ControlImplementations_ComplianceStatus ON ControlImplementations (ComplianceStatus);
CREATE INDEX IX_ControlImplementations_ControlId ON ControlImplementations (ControlId);
CREATE INDEX IX_ControlImplementations_ImplementationStatus ON ControlImplementations (ImplementationStatus);
CREATE INDEX IX_ControlImplementations_SiteId ON ControlImplementations (SiteId);
CREATE INDEX IX_ControlStatuses_ControlId ON ControlStatuses (ControlId);
CREATE INDEX IX_ControlStatuses_SiteId ON ControlStatuses (SiteId);
CREATE INDEX IX_ControlStatuses_Status ON ControlStatuses (Status);
CREATE INDEX IX_DocumentComments_CreatedDate ON DocumentComments (CreatedDate);
CREATE INDEX IX_DocumentComments_DocumentId ON DocumentComments (DocumentId);
CREATE INDEX IX_DocumentComments_IsResolved ON DocumentComments (IsResolved);
CREATE INDEX IX_DocumentComments_ParentCommentId ON DocumentComments (ParentCommentId);
CREATE INDEX IX_DocumentFolders_FolderName ON DocumentFolders (FolderName);
CREATE INDEX IX_DocumentFolders_FolderPath ON DocumentFolders (FolderPath);
CREATE INDEX IX_DocumentFolders_ParentFolderId ON DocumentFolders (ParentFolderId);
CREATE INDEX IX_DocumentPermissions_DocumentId ON DocumentPermissions (DocumentId);
CREATE INDEX IX_DocumentPermissions_FolderId ON DocumentPermissions (FolderId);
CREATE INDEX IX_DocumentPermissions_PermissionType ON DocumentPermissions (PermissionType);
CREATE INDEX IX_DocumentPermissions_RoleName ON DocumentPermissions (RoleName);
CREATE INDEX IX_DocumentPermissions_TeamId ON DocumentPermissions (TeamId);
CREATE INDEX IX_DocumentPermissions_UserId ON DocumentPermissions (UserId);
CREATE INDEX IX_DocumentReviews_DocumentId ON DocumentReviews (DocumentId);
CREATE INDEX IX_DocumentReviews_ReviewDate ON DocumentReviews (ReviewDate);
CREATE INDEX IX_DocumentReviews_ReviewedBy ON DocumentReviews (ReviewedBy);
CREATE INDEX IX_DocumentReviews_ReviewStatus ON DocumentReviews (ReviewStatus);
CREATE INDEX IX_Documents_AccessLevel ON Documents (AccessLevel);
CREATE INDEX IX_Documents_DocumentNumber ON Documents (DocumentNumber);
CREATE INDEX IX_Documents_DocumentTitle ON Documents (DocumentTitle);
CREATE INDEX IX_Documents_DocumentType ON Documents (DocumentType);
CREATE INDEX IX_Documents_EvidenceFileId ON Documents (EvidenceFileId);
CREATE INDEX IX_Documents_IsCheckedOut ON Documents (IsCheckedOut);
CREATE INDEX IX_Documents_PublishDate ON Documents (PublishDate);
CREATE INDEX IX_Documents_ReviewDate ON Documents (ReviewDate);
CREATE INDEX IX_Documents_Status ON Documents (Status);
CREATE INDEX IX_EvidenceFiles_Category ON EvidenceFiles (Category);
CREATE INDEX IX_EvidenceFiles_FileHash ON EvidenceFiles (FileHash);
CREATE INDEX IX_EvidenceFiles_IsDeleted ON EvidenceFiles (IsDeleted);
CREATE INDEX IX_EvidenceFiles_OriginalFileName ON EvidenceFiles (OriginalFileName);
CREATE INDEX IX_EvidenceFiles_PreviousVersionId ON EvidenceFiles (PreviousVersionId);
CREATE INDEX IX_EvidenceFiles_UploadedBy ON EvidenceFiles (UploadedBy);
CREATE INDEX IX_EvidenceFiles_UploadedDate ON EvidenceFiles (UploadedDate);
CREATE INDEX IX_GeneratedReports_EvidenceFileId ON GeneratedReports (EvidenceFileId);
CREATE INDEX IX_GeneratedReports_GeneratedBy ON GeneratedReports (GeneratedBy);
CREATE INDEX IX_GeneratedReports_GeneratedDate ON GeneratedReports (GeneratedDate);
CREATE INDEX IX_GeneratedReports_ReportId ON GeneratedReports (ReportId);
CREATE INDEX IX_GeneratedReports_Status ON GeneratedReports (Status);
CREATE INDEX IX_Milestones_AssignedTo ON Milestones (AssignedTo);
CREATE INDEX IX_Milestones_AssignedToTeamId ON Milestones (AssignedToTeamId);
CREATE INDEX IX_Milestones_AssignedToUserId ON Milestones (AssignedToUserId);
CREATE INDEX IX_Milestones_ControlImplementationId ON Milestones (ControlImplementationId);
CREATE INDEX IX_Milestones_POAMId ON Milestones (POAMId);
CREATE INDEX IX_Milestones_ScheduledCompletionDate ON Milestones (ScheduledCompletionDate);
CREATE INDEX IX_Milestones_Status ON Milestones (Status);
CREATE INDEX IX_PasswordHistories_CreatedDate ON PasswordHistories (CreatedDate);
CREATE INDEX IX_PasswordHistories_UserId ON PasswordHistories (UserId);
CREATE INDEX IX_POAMAttachments_FileType ON POAMAttachments (FileType);
CREATE INDEX IX_POAMAttachments_POAMId ON POAMAttachments (POAMId);
CREATE INDEX IX_POAMComments_CreatedDate ON POAMComments (CreatedDate);
CREATE INDEX IX_POAMComments_POAMId ON POAMComments (POAMId);
CREATE INDEX IX_POAMEvidences_EvidenceFileId ON POAMEvidences (EvidenceFileId);
CREATE INDEX IX_POAMEvidences_LinkedDate ON POAMEvidences (LinkedDate);
CREATE INDEX IX_POAMEvidences_LinkType ON POAMEvidences (LinkType);
CREATE INDEX IX_POAMEvidences_POAMId ON POAMEvidences (POAMId);
CREATE INDEX IX_POAMs_AssignedTo ON POAMs (AssignedTo);
CREATE INDEX IX_POAMs_AssignedToTeamId ON POAMs (AssignedToTeamId);
CREATE INDEX IX_POAMs_AssignedToUserId ON POAMs (AssignedToUserId);
CREATE INDEX IX_POAMs_ControlId ON POAMs (ControlId);
CREATE UNIQUE INDEX IX_POAMs_POAMNumber ON POAMs (POAMNumber);
CREATE INDEX IX_POAMs_RiskLevel ON POAMs (RiskLevel);
CREATE INDEX IX_POAMs_ScheduledCompletionDate ON POAMs (ScheduledCompletionDate);
CREATE INDEX IX_POAMs_SiteId ON POAMs (SiteId);
CREATE INDEX IX_POAMs_Status ON POAMs (Status);
CREATE INDEX IX_PPSMEntries_AssetId ON PPSMEntries (AssetId);
CREATE INDEX IX_PPSMEntries_IsApproved ON PPSMEntries (IsApproved);
CREATE INDEX IX_PPSMEntries_PortNumber ON PPSMEntries (PortNumber);
CREATE INDEX IX_PPSMEntries_Protocol ON PPSMEntries (Protocol);
CREATE INDEX IX_PPSMEntries_RiskLevel ON PPSMEntries (RiskLevel);
CREATE INDEX IX_PPSMEntries_Status ON PPSMEntries (Status);
CREATE INDEX IX_Reports_CreatedDate ON Reports (CreatedDate);
CREATE INDEX IX_Reports_IsDeleted ON Reports (IsDeleted);
CREATE INDEX IX_Reports_IsScheduled ON Reports (IsScheduled);
CREATE INDEX IX_Reports_LastRunDate ON Reports (LastRunDate);
CREATE INDEX IX_Reports_NextRunDate ON Reports (NextRunDate);
CREATE INDEX IX_Reports_ReportCategory ON Reports (ReportCategory);
CREATE INDEX IX_Reports_ReportName ON Reports (ReportName);
CREATE INDEX IX_Reports_ReportType ON Reports (ReportType);
CREATE INDEX IX_ScanImportHistory_AssetId ON ScanImportHistory (AssetId);
CREATE INDEX IX_ScanImportHistory_BenchmarkId ON ScanImportHistory (BenchmarkId);
CREATE INDEX IX_ScanImportHistory_ImportDate ON ScanImportHistory (ImportDate);
CREATE INDEX IX_ScanImportHistory_ScanStartTime ON ScanImportHistory (ScanStartTime);
CREATE INDEX IX_SecurityTestPlans_AssetId ON SecurityTestPlans (AssetId);
CREATE INDEX IX_SecurityTestPlans_SiteId ON SecurityTestPlans (SiteId);
CREATE INDEX IX_SecurityTestPlans_Status ON SecurityTestPlans (Status);
CREATE UNIQUE INDEX IX_SecurityTestPlans_STPNumber ON SecurityTestPlans (STPNumber);
CREATE INDEX IX_SecurityTestPlans_TestingPeriodEnd ON SecurityTestPlans (TestingPeriodEnd);
CREATE INDEX IX_SecurityTestPlans_TestingPeriodStart ON SecurityTestPlans (TestingPeriodStart);
CREATE INDEX IX_Sites_Name ON Sites (Name);
CREATE INDEX IX_SoftwareInstallations_AssetId ON SoftwareInstallations (AssetId);
CREATE INDEX IX_SoftwareInstallations_Category ON SoftwareInstallations (Category);
CREATE INDEX IX_SoftwareInstallations_ComplianceStatus ON SoftwareInstallations (ComplianceStatus);
CREATE INDEX IX_SoftwareInstallations_IsApproved ON SoftwareInstallations (IsApproved);
CREATE INDEX IX_SoftwareInstallations_LicenseExpiration ON SoftwareInstallations (LicenseExpiration);
CREATE INDEX IX_SoftwareInstallations_Name ON SoftwareInstallations (Name);
CREATE INDEX IX_SoftwareInstallations_SecurityStatus ON SoftwareInstallations (SecurityStatus);
CREATE INDEX IX_SoftwareInstallations_SupportEndDate ON SoftwareInstallations (SupportEndDate);
CREATE INDEX IX_SoftwareInstallations_Vendor ON SoftwareInstallations (Vendor);
CREATE INDEX IX_STIGLibrary_BenchmarkId ON STIGLibrary (BenchmarkId);
CREATE INDEX IX_STIGLibrary_CAT ON STIGLibrary (CAT);
CREATE INDEX IX_STIGLibrary_ComplianceStatus ON STIGLibrary (ComplianceStatus);
CREATE INDEX IX_STIGLibrary_GroupId ON STIGLibrary (GroupId);
CREATE INDEX IX_STIGLibrary_ImportDate ON STIGLibrary (ImportDate);
CREATE INDEX IX_STIGLibrary_IsApplicable ON STIGLibrary (IsApplicable);
CREATE INDEX IX_STIGLibrary_IsImplemented ON STIGLibrary (IsImplemented);
CREATE INDEX IX_STIGLibrary_RuleId ON STIGLibrary (RuleId);
CREATE INDEX IX_STIGLibrary_RuleVersion ON STIGLibrary (RuleVersion);
CREATE INDEX IX_STIGLibrary_Severity ON STIGLibrary (Severity);
CREATE INDEX IX_STIGLibrary_SourceFileName ON STIGLibrary (SourceFileName);
CREATE INDEX IX_STIGLibrary_SRGTitle ON STIGLibrary (SRGTitle);
CREATE INDEX IX_STIGLibrary_VulnId ON STIGLibrary (VulnId);
CREATE INDEX IX_STPActivityLogs_ActivityType ON STPActivityLogs (ActivityType);
CREATE INDEX IX_STPActivityLogs_STPId ON STPActivityLogs (STPId);
CREATE INDEX IX_STPActivityLogs_Timestamp ON STPActivityLogs (Timestamp);
CREATE INDEX IX_STPControlScopes_ControlId ON STPControlScopes (ControlId);
CREATE INDEX IX_STPControlScopes_STPId ON STPControlScopes (STPId);
CREATE INDEX IX_STPEvidences_FileType ON STPEvidences (FileType);
CREATE INDEX IX_STPEvidences_STPTestCaseId ON STPEvidences (STPTestCaseId);
CREATE INDEX IX_STPTestCaseEvidences_EvidenceFileId ON STPTestCaseEvidences (EvidenceFileId);
CREATE INDEX IX_STPTestCaseEvidences_LinkedDate ON STPTestCaseEvidences (LinkedDate);
CREATE INDEX IX_STPTestCaseEvidences_LinkType ON STPTestCaseEvidences (LinkType);
CREATE INDEX IX_STPTestCaseEvidences_STPTestCaseId ON STPTestCaseEvidences (STPTestCaseId);
CREATE INDEX IX_STPTestCases_AssignedTo ON STPTestCases (AssignedTo);
CREATE INDEX IX_STPTestCases_AssignedToTeamId ON STPTestCases (AssignedToTeamId);
CREATE INDEX IX_STPTestCases_AssignedToUserId ON STPTestCases (AssignedToUserId);
CREATE INDEX IX_STPTestCases_CCINumber ON STPTestCases (CCINumber);
CREATE INDEX IX_STPTestCases_ControlId ON STPTestCases (ControlId);
CREATE INDEX IX_STPTestCases_FindingId ON STPTestCases (FindingId);
CREATE INDEX IX_STPTestCases_POAMId ON STPTestCases (POAMId);
CREATE INDEX IX_STPTestCases_STPId ON STPTestCases (STPId);
CREATE INDEX IX_STPTestCases_TestStatus ON STPTestCases (TestStatus);
CREATE INDEX IX_STPTestCases_VulnId ON STPTestCases (VulnId);
CREATE INDEX IX_TeamChannels_IsActive ON TeamChannels (IsActive);
CREATE INDEX IX_TeamChannels_IsDefault ON TeamChannels (IsDefault);
CREATE INDEX IX_TeamChannels_TeamId ON TeamChannels (TeamId);
CREATE INDEX IX_TeamMessages_ChannelId ON TeamMessages (ChannelId);
CREATE INDEX IX_TeamMessages_CreatedDate ON TeamMessages (CreatedDate);
CREATE INDEX IX_TeamMessages_IsDeleted ON TeamMessages (IsDeleted);
CREATE INDEX IX_TeamMessages_TeamId ON TeamMessages (TeamId);
CREATE INDEX IX_TeamMessages_UserId ON TeamMessages (UserId);
CREATE INDEX IX_Teams_IsActive ON Teams (IsActive);
CREATE INDEX IX_Teams_Name ON Teams (Name);
CREATE INDEX IX_Teams_TeamLeadId ON Teams (TeamLeadId);
CREATE INDEX IX_UserTeamMemberships_IsActive ON UserTeamMemberships (IsActive);
CREATE INDEX IX_UserTeamMemberships_TeamId ON UserTeamMemberships (TeamId);
CREATE INDEX IX_UserTeamMemberships_UserId ON UserTeamMemberships (UserId);
CREATE INDEX IX_WorkItemAttachments_FileType ON WorkItemAttachments (FileType);
CREATE INDEX IX_WorkItemAttachments_UploadedDate ON WorkItemAttachments (UploadedDate);
CREATE INDEX IX_WorkItemAttachments_WorkItemId ON WorkItemAttachments (WorkItemId);
CREATE INDEX IX_WorkItemComments_CreatedDate ON WorkItemComments (CreatedDate);
CREATE INDEX IX_WorkItemComments_WorkItemId ON WorkItemComments (WorkItemId);
CREATE INDEX IX_WorkItems_AssignedToTeamId ON WorkItems (AssignedToTeamId);
CREATE INDEX IX_WorkItems_AssignedToUserId ON WorkItems (AssignedToUserId);
CREATE INDEX IX_WorkItems_CreatedDate ON WorkItems (CreatedDate);
CREATE INDEX IX_WorkItems_DueDate ON WorkItems (DueDate);
CREATE INDEX IX_WorkItems_IsArchived ON WorkItems (IsArchived);
CREATE INDEX IX_WorkItems_Priority ON WorkItems (Priority);
CREATE INDEX IX_WorkItems_RelatedMilestoneId ON WorkItems (RelatedMilestoneId);
CREATE INDEX IX_WorkItems_RelatedPOAMId ON WorkItems (RelatedPOAMId);
CREATE INDEX IX_WorkItems_RelatedSiteId ON WorkItems (RelatedSiteId);
CREATE INDEX IX_WorkItems_Status ON WorkItems (Status);
CREATE INDEX IX_WorkItems_WorkItemType ON WorkItems (WorkItemType);
GO

COMMIT TRANSACTION;
GO
