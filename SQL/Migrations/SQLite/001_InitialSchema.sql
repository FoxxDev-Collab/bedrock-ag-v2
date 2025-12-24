-- =============================================
-- Migration: 001_InitialSchema
-- Description: Initial database schema with all tables
-- Author: Converted from EF Migration 20251116021842_InitialWithReports
-- Date: 2025-11-21 14:33:50
-- =============================================
-- SQLite Schema for BedrockAG Application
-- Tables: 57
-- Indexes: 306
-- =============================================

-- Disable foreign keys during schema creation
PRAGMA foreign_keys = OFF;

BEGIN TRANSACTION;

-- Table: ApplicationVersions
CREATE TABLE ApplicationVersions (
    Id INTEGER NOT NULL,
    Version VARCHAR(50) NOT NULL,
    DeployedDate TEXT NOT NULL,
    DeployedBy VARCHAR(256),
    MigrationVersion VARCHAR(255),
    ReleaseNotes VARCHAR(2000),
    IsCurrent INTEGER NOT NULL,
    BuildNumber VARCHAR(100),
    InstallationType INTEGER NOT NULL
);

-- Table: AspNetRoles
CREATE TABLE AspNetRoles (
    Id TEXT NOT NULL,
    Name VARCHAR(256),
    NormalizedName VARCHAR(256),
    ConcurrencyStamp TEXT
);

-- Table: AspNetUsers
CREATE TABLE AspNetUsers (
    Id TEXT NOT NULL,
    FirstName TEXT,
    LastName TEXT,
    CreatedDate TEXT NOT NULL,
    LastLoginDate TEXT,
    IsActive INTEGER NOT NULL,
    AvatarColor TEXT NOT NULL,
    IsActiveDirectoryUser INTEGER NOT NULL,
    ActiveDirectoryDomain TEXT,
    ActiveDirectorySid TEXT,
    DistinguishedName TEXT,
    LastActiveDirectorySync TEXT,
    PasswordLastChanged TEXT,
    PasswordExpirationDate TEXT,
    MustChangePassword INTEGER NOT NULL,
    PasswordExpirationWarningDays INTEGER NOT NULL,
    IsPasswordExpirationExempt INTEGER NOT NULL,
    UserName VARCHAR(256),
    NormalizedUserName VARCHAR(256),
    Email VARCHAR(256),
    NormalizedEmail VARCHAR(256),
    EmailConfirmed INTEGER NOT NULL,
    PasswordHash TEXT,
    SecurityStamp TEXT,
    ConcurrencyStamp TEXT,
    PhoneNumber TEXT,
    PhoneNumberConfirmed INTEGER NOT NULL,
    TwoFactorEnabled INTEGER NOT NULL,
    LockoutEnd TEXT,
    LockoutEnabled INTEGER NOT NULL,
    AccessFailedCount INTEGER NOT NULL
);

-- Table: AuditEvents
CREATE TABLE AuditEvents (
    Id INTEGER NOT NULL,
    Category INTEGER NOT NULL,
    EventDate TEXT NOT NULL,
    Source VARCHAR(100) NOT NULL,
    Description VARCHAR(2000) NOT NULL,
    User VARCHAR(256) NOT NULL,
    Resource VARCHAR(500),
    IsSuccess INTEGER NOT NULL,
    Severity INTEGER NOT NULL,
    IpAddress VARCHAR(50),
    HostName VARCHAR(256),
    Command VARCHAR(1000),
    OldValue VARCHAR(1000),
    NewValue VARCHAR(1000),
    ImpactNotes VARCHAR(2000),
    RemediationNotes VARCHAR(2000),
    FollowUpRequired VARCHAR(500),
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256) NOT NULL
);

-- Table: Benchmarks
CREATE TABLE Benchmarks (
    Id INTEGER NOT NULL,
    BenchmarkId VARCHAR(200) NOT NULL,
    Title VARCHAR(500) NOT NULL,
    Description VARCHAR(2000),
    Version VARCHAR(50),
    Release VARCHAR(100),
    BenchmarkDate TEXT,
    StatusDate TEXT,
    Status VARCHAR(50),
    Publisher VARCHAR(200),
    Source VARCHAR(200),
    IsCurrentVersion INTEGER NOT NULL,
    PreviousVersionId INTEGER,
    VersionNotes VARCHAR(500),
    TotalRules INTEGER NOT NULL,
    HighSeverityCount INTEGER NOT NULL,
    MediumSeverityCount INTEGER NOT NULL,
    LowSeverityCount INTEGER NOT NULL,
    ImplementedCount INTEGER NOT NULL,
    NotImplementedCount INTEGER NOT NULL,
    CreatedDate TEXT NOT NULL,
    LastModifiedDate TEXT,
    CreatedBy VARCHAR(100),
    ModifiedBy VARCHAR(100),
CONSTRAINT FK_Benchmarks_Benchmarks_PreviousVersionId FOREIGN KEY (PreviousVersionId) REFERENCES Benchmarks(Id)
);

-- Table: CCIControls
CREATE TABLE CCIControls (
    Id INTEGER NOT NULL,
    CCINumber VARCHAR(20) NOT NULL,
    Status VARCHAR(20),
    PublishDate TEXT,
    Contributor VARCHAR(100),
    Definition TEXT NOT NULL,
    Type VARCHAR(50),
    CCIListVersion VARCHAR(50),
    CCIListPublishDate TEXT,
    ImportDate TEXT,
    ImportedBy VARCHAR(100),
    SourceFileName VARCHAR(500),
    CreatedDate TEXT NOT NULL,
    LastModifiedDate TEXT,
    CreatedBy VARCHAR(100),
    ModifiedBy VARCHAR(100),
    SearchableText TEXT
);

-- Table: DocumentFolders
CREATE TABLE DocumentFolders (
    Id INTEGER NOT NULL,
    FolderName VARCHAR(200) NOT NULL,
    Description VARCHAR(1000),
    FolderPath VARCHAR(1000) NOT NULL,
    ParentFolderId INTEGER,
    DefaultAccessLevel VARCHAR(50),
    Icon VARCHAR(50),
    SortOrder INTEGER NOT NULL,
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_DocumentFolders_DocumentFolders_ParentFolderId FOREIGN KEY (ParentFolderId) REFERENCES DocumentFolders(Id) ON DELETE RESTRICT
);

-- Table: EvidenceFiles
CREATE TABLE EvidenceFiles (
    Id INTEGER NOT NULL,
    OriginalFileName VARCHAR(500) NOT NULL,
    StoredFileName VARCHAR(500) NOT NULL,
    FilePath VARCHAR(1000) NOT NULL,
    Description VARCHAR(2000) NOT NULL,
    FileSize INTEGER NOT NULL,
    MimeType VARCHAR(200) NOT NULL,
    FileExtension VARCHAR(50) NOT NULL,
    FileHash VARCHAR(128) NOT NULL,
    Category VARCHAR(100),
    Tags VARCHAR(1000),
    IsDeleted INTEGER NOT NULL,
    DeletedDate TEXT,
    DeletedBy VARCHAR(256),
    DeletedReason VARCHAR(1000),
    UploadedDate TEXT NOT NULL,
    UploadedBy VARCHAR(256) NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256) NOT NULL,
    VersionNumber INTEGER NOT NULL,
    PreviousVersionId INTEGER,
    VersionNotes TEXT,
    DownloadCount INTEGER NOT NULL,
    LastDownloadDate TEXT,
CONSTRAINT FK_EvidenceFiles_EvidenceFiles_PreviousVersionId FOREIGN KEY (PreviousVersionId) REFERENCES EvidenceFiles(Id) ON DELETE RESTRICT
);

-- Table: Reports
CREATE TABLE Reports (
    Id INTEGER NOT NULL,
    ReportName VARCHAR(200) NOT NULL,
    Description VARCHAR(500),
    ReportType INTEGER NOT NULL,
    ReportCategory VARCHAR(100) NOT NULL,
    ReportDefinition TEXT,
    IsScheduled INTEGER NOT NULL,
    ScheduleFrequency VARCHAR(50),
    NextRunDate TEXT,
    LastRunDate TEXT,
    OutputFormat VARCHAR(50) NOT NULL,
    AutoSave INTEGER NOT NULL,
    AccessLevel VARCHAR(50) NOT NULL,
    IsPublic INTEGER NOT NULL,
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256) NOT NULL,
    IsDeleted INTEGER NOT NULL,
    DeletedDate TEXT,
    DeletedBy VARCHAR(256)
);

-- Table: Sites
CREATE TABLE Sites (
    Id INTEGER NOT NULL,
    Name VARCHAR(100) NOT NULL,
    Location VARCHAR(200) NOT NULL,
    Description VARCHAR(1000),
    CreatedDate TEXT NOT NULL,
    LastModifiedDate TEXT,
    CreatedBy VARCHAR(256),
    ModifiedBy VARCHAR(256)
);

-- Table: STIGLibrary
CREATE TABLE STIGLibrary (
    Id INTEGER NOT NULL,
    BenchmarkId VARCHAR(200) NOT NULL,
    Title VARCHAR(500) NOT NULL,
    Description TEXT,
    Version VARCHAR(50),
    Release VARCHAR(100),
    BenchmarkDate TEXT,
    StatusDate TEXT,
    Status VARCHAR(50),
    VulnId VARCHAR(50) NOT NULL,
    RuleId VARCHAR(100) NOT NULL,
    GroupId VARCHAR(50),
    RuleVersion VARCHAR(50),
    SRGTitle VARCHAR(100),
    Severity VARCHAR(20) NOT NULL,
    Weight TEXT NOT NULL,
    CAT VARCHAR(50),
    RuleTitle TEXT NOT NULL,
    VulnDiscussion TEXT,
    FalsePositives TEXT,
    FalseNegatives TEXT,
    Documentable TEXT,
    Mitigations TEXT,
    SeverityOverrideGuidance TEXT,
    PotentialImpacts TEXT,
    ThirdPartyTools TEXT,
    MitigationControl TEXT,
    Responsibility TEXT,
    IAControls TEXT,
    FixId VARCHAR(100),
    FixText TEXT,
    CheckId VARCHAR(100),
    CheckContent TEXT,
    CheckContentRef VARCHAR(200),
    CCIReferences VARCHAR(500),
    LegacyIds VARCHAR(500),
    DCPublisher VARCHAR(200),
    DCSource VARCHAR(200),
    DCType VARCHAR(200),
    DCSubject VARCHAR(200),
    DCIdentifier VARCHAR(100),
    IsApplicable INTEGER NOT NULL,
    IsImplemented INTEGER NOT NULL,
    ImplementationDate TEXT,
    ImplementationNotes VARCHAR(1000),
    ComplianceStatus VARCHAR(500),
    SourceFileName VARCHAR(500),
    ImportDate TEXT,
    ImportedBy VARCHAR(100),
    CreatedDate TEXT NOT NULL,
    LastModifiedDate TEXT,
    CreatedBy VARCHAR(100),
    ModifiedBy VARCHAR(100),
    SearchableText TEXT
);

-- Table: AspNetRoleClaims
CREATE TABLE AspNetRoleClaims (
    Id INTEGER NOT NULL,
    RoleId TEXT NOT NULL,
    ClaimType TEXT,
    ClaimValue TEXT,
CONSTRAINT FK_AspNetRoleClaims_AspNetRoles_RoleId FOREIGN KEY (RoleId) REFERENCES AspNetRoles(Id) ON DELETE CASCADE
);

-- Table: AspNetUserClaims
CREATE TABLE AspNetUserClaims (
    Id INTEGER NOT NULL,
    UserId TEXT NOT NULL,
    ClaimType TEXT,
    ClaimValue TEXT,
CONSTRAINT FK_AspNetUserClaims_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE CASCADE
);

-- Table: AspNetUserLogins
CREATE TABLE AspNetUserLogins (
    LoginProvider TEXT NOT NULL,
    ProviderKey TEXT NOT NULL,
    ProviderDisplayName TEXT,
    UserId TEXT NOT NULL,
    CONSTRAINT PK_AspNetUserLogins PRIMARY KEY (LoginProvider,ProviderKey)
);

-- Table: AspNetUserRoles
CREATE TABLE AspNetUserRoles (
    UserId TEXT NOT NULL,
    RoleId TEXT NOT NULL,
    CONSTRAINT PK_AspNetUserRoles PRIMARY KEY (UserId,RoleId)
);

-- Table: AspNetUserTokens
CREATE TABLE AspNetUserTokens (
    UserId TEXT NOT NULL,
    LoginProvider TEXT NOT NULL,
    Name TEXT NOT NULL,
    Value TEXT,
    CONSTRAINT PK_AspNetUserTokens PRIMARY KEY (UserId,LoginProvider,Name)
);

-- Table: PasswordHistories
CREATE TABLE PasswordHistories (
    Id INTEGER NOT NULL,
    UserId VARCHAR(450) NOT NULL,
    PasswordHash TEXT NOT NULL,
    CreatedDate TEXT NOT NULL,
    ChangedBy VARCHAR(256),
    ChangeIpAddress VARCHAR(45),
CONSTRAINT FK_PasswordHistories_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE CASCADE
);

-- Table: Teams
CREATE TABLE Teams (
    Id INTEGER NOT NULL,
    Name VARCHAR(100) NOT NULL,
    Description VARCHAR(500),
    TeamLeadId VARCHAR(256),
    IsActive INTEGER NOT NULL,
    Color VARCHAR(50),
    CreatedBy VARCHAR(256) NOT NULL,
    CreatedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256),
    ModifiedDate TEXT,
CONSTRAINT FK_Teams_AspNetUsers_TeamLeadId FOREIGN KEY (TeamLeadId) REFERENCES AspNetUsers(Id) ON DELETE SET NULL
);

-- Table: CCIReferences
CREATE TABLE CCIReferences (
    Id INTEGER NOT NULL,
    CCIControlId INTEGER NOT NULL,
    Creator VARCHAR(100) NOT NULL,
    Title VARCHAR(200) NOT NULL,
    Version VARCHAR(50),
    Location VARCHAR(500),
    Index VARCHAR(200) NOT NULL,
    ControlFamily VARCHAR(50),
    ControlNumber VARCHAR(50),
    ControlEnhancement VARCHAR(50),
    ControlPart VARCHAR(200),
    CreatedDate TEXT NOT NULL,
CONSTRAINT FK_CCIReferences_CCIControls_CCIControlId FOREIGN KEY (CCIControlId) REFERENCES CCIControls(Id) ON DELETE CASCADE
);

-- Table: Documents
CREATE TABLE Documents (
    Id INTEGER NOT NULL,
    EvidenceFileId INTEGER NOT NULL,
    FolderId INTEGER,
    DocumentTitle VARCHAR(500) NOT NULL,
    DocumentNumber VARCHAR(100),
    DocumentType VARCHAR(100) NOT NULL,
    DocumentOwner VARCHAR(256),
    Status VARCHAR(50) NOT NULL,
    PublishDate TEXT,
    ReviewDate TEXT,
    ExpirationDate TEXT,
    NextReviewer VARCHAR(256),
    IsCheckedOut INTEGER NOT NULL,
    CheckedOutBy VARCHAR(256),
    CheckedOutDate TEXT,
    CheckOutNotes VARCHAR(1000),
    RequiresApproval INTEGER NOT NULL,
    ApprovedBy VARCHAR(256),
    ApprovedDate TEXT,
    ApprovalNotes VARCHAR(2000),
    AccessLevel VARCHAR(50) NOT NULL,
    InheritPermissions INTEGER NOT NULL,
    RelatedDocuments VARCHAR(1000),
    Keywords VARCHAR(1000),
    Summary VARCHAR(2000),
    ComplianceFramework VARCHAR(200),
    ControlReferences VARCHAR(1000),
    IsCritical INTEGER NOT NULL,
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_Documents_DocumentFolders_FolderId FOREIGN KEY (FolderId) REFERENCES DocumentFolders(Id) ON DELETE SET NULL,
CONSTRAINT FK_Documents_EvidenceFiles_EvidenceFileId FOREIGN KEY (EvidenceFileId) REFERENCES EvidenceFiles(Id) ON DELETE RESTRICT
);

-- Table: GeneratedReports
CREATE TABLE GeneratedReports (
    Id INTEGER NOT NULL,
    ReportId INTEGER NOT NULL,
    EvidenceFileId INTEGER NOT NULL,
    GeneratedDate TEXT NOT NULL,
    GeneratedBy VARCHAR(256) NOT NULL,
    Status VARCHAR(50) NOT NULL,
    ErrorMessage TEXT,
    Parameters TEXT,
CONSTRAINT FK_GeneratedReports_EvidenceFiles_EvidenceFileId FOREIGN KEY (EvidenceFileId) REFERENCES EvidenceFiles(Id) ON DELETE RESTRICT,
CONSTRAINT FK_GeneratedReports_Reports_ReportId FOREIGN KEY (ReportId) REFERENCES Reports(Id) ON DELETE CASCADE
);

-- Table: Assets
CREATE TABLE Assets (
    Id INTEGER NOT NULL,
    Name VARCHAR(100) NOT NULL,
    Type INTEGER NOT NULL,
    DeviceCategory VARCHAR(100),
    OperatingSystem VARCHAR(100),
    Description VARCHAR(500),
    Status INTEGER NOT NULL,
    IPAddresses VARCHAR(500),
    MACAddress VARCHAR(17),
    Hostname VARCHAR(100),
    SerialNumber VARCHAR(100),
    AssetTag VARCHAR(50),
    Manufacturer VARCHAR(100),
    Model VARCHAR(100),
    PurchaseDate TEXT,
    WarrantyExpiration TEXT,
    CreatedDate TEXT NOT NULL,
    LastModifiedDate TEXT,
    CreatedBy VARCHAR(256),
    ModifiedBy VARCHAR(256),
    SiteId INTEGER NOT NULL,
CONSTRAINT FK_Assets_Sites_SiteId FOREIGN KEY (SiteId) REFERENCES Sites(Id) ON DELETE RESTRICT
);

-- Table: CCIAssessments
CREATE TABLE CCIAssessments (
    Id INTEGER NOT NULL,
    CCINumber VARCHAR(20) NOT NULL,
    ControlId VARCHAR(50) NOT NULL,
    SiteId INTEGER NOT NULL,
    Status VARCHAR(50) NOT NULL,
    AffectsConfidentiality INTEGER NOT NULL,
    AffectsIntegrity INTEGER NOT NULL,
    AffectsAvailability INTEGER NOT NULL,
    RiskAssessmentNotes TEXT,
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_CCIAssessments_Sites_SiteId FOREIGN KEY (SiteId) REFERENCES Sites(Id) ON DELETE RESTRICT
);

-- Table: ConMonStrategies
CREATE TABLE ConMonStrategies (
    Id INTEGER NOT NULL,
    SiteId INTEGER NOT NULL,
    StrategyName VARCHAR(200) NOT NULL,
    Version VARCHAR(50) NOT NULL,
    EffectiveDate TEXT NOT NULL,
    ReviewDate TEXT,
    Status VARCHAR(50) NOT NULL,
    Objective TEXT,
    Scope TEXT,
    Methodology TEXT,
    Roles TEXT,
    DefaultAssessmentFrequencyDays INTEGER NOT NULL,
    DefaultVulnScanFrequencyDays INTEGER NOT NULL,
    DefaultReviewFrequencyDays INTEGER NOT NULL,
    DaysPriorToAlert INTEGER NOT NULL,
    AutoCreateCalendarEvents INTEGER NOT NULL,
    ApprovedBy VARCHAR(100),
    ApprovalDate TEXT,
    ApprovalComments TEXT,
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(100) NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(100) NOT NULL,
    IsDeleted INTEGER NOT NULL,
    DeletedDate TEXT,
    DeletedBy VARCHAR(100),
CONSTRAINT FK_ConMonStrategies_Sites_SiteId FOREIGN KEY (SiteId) REFERENCES Sites(Id) ON DELETE RESTRICT
);

-- Table: ControlImplementations
CREATE TABLE ControlImplementations (
    Id INTEGER NOT NULL,
    ControlId VARCHAR(50) NOT NULL,
    SiteId INTEGER NOT NULL,
    CategorizeStatus TEXT NOT NULL,
    SelectStatus TEXT NOT NULL,
    ImplementStatus TEXT NOT NULL,
    AssessStatus TEXT NOT NULL,
    AuthorizeStatus TEXT NOT NULL,
    MonitorStatus TEXT NOT NULL,
    ImplementationStatus VARCHAR(50) NOT NULL,
    ComplianceStatus VARCHAR(50) NOT NULL,
    ImplementationDescription TEXT,
    ResponsibleParty TEXT,
    TargetCompletionDate TEXT,
    ActualCompletionDate TEXT,
    AssessmentMethod TEXT,
    LastAssessmentDate TEXT,
    AssessmentFindings TEXT,
    Assessor TEXT,
    HasPOAM INTEGER NOT NULL,
    POAMDescription TEXT,
    POAMDueDate TEXT,
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256) NOT NULL,
    Notes TEXT,
CONSTRAINT FK_ControlImplementations_Sites_SiteId FOREIGN KEY (SiteId) REFERENCES Sites(Id) ON DELETE RESTRICT
);

-- Table: ControlStatuses
CREATE TABLE ControlStatuses (
    Id INTEGER NOT NULL,
    ControlId VARCHAR(50) NOT NULL,
    SiteId INTEGER NOT NULL,
    Status VARCHAR(50) NOT NULL,
    IsManualOverride INTEGER NOT NULL,
    OverrideReason TEXT,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_ControlStatuses_Sites_SiteId FOREIGN KEY (SiteId) REFERENCES Sites(Id) ON DELETE RESTRICT
);

-- Table: POAMs
CREATE TABLE POAMs (
    Id INTEGER NOT NULL,
    POAMNumber VARCHAR(50) NOT NULL,
    Title VARCHAR(500) NOT NULL,
    SiteId INTEGER NOT NULL,
    ControlId VARCHAR(50) NOT NULL,
    CCIReferences TEXT,
    VulnerabilityIds TEXT,
    WeaknessDescription TEXT NOT NULL,
    WeaknessSource VARCHAR(100) NOT NULL,
    RiskLevel VARCHAR(20) NOT NULL,
    Likelihood VARCHAR(20) NOT NULL,
    Impact VARCHAR(20) NOT NULL,
    RiskAssessment TEXT NOT NULL,
    AffectsConfidentiality INTEGER NOT NULL,
    AffectsIntegrity INTEGER NOT NULL,
    AffectsAvailability INTEGER NOT NULL,
    MitigationStrategy TEXT NOT NULL,
    MitigationType VARCHAR(50) NOT NULL,
    TemporaryMitigations TEXT,
    ResourcesRequired TEXT,
    ScheduledStartDate TEXT,
    ScheduledCompletionDate TEXT,
    ActualStartDate TEXT,
    ActualCompletionDate TEXT,
    ExtensionRequestDate TEXT,
    ExtensionJustification TEXT,
    Status VARCHAR(50) NOT NULL,
    ResolutionType TEXT,
    StatusComments TEXT,
    LastReviewDate TEXT,
    ReviewedBy VARCHAR(256),
    AssignedTo VARCHAR(256),
    AssignedToUserId VARCHAR(256),
    AssignedToTeamId INTEGER,
    EstimatedCost TEXT,
    ActualCost TEXT,
    CostJustification TEXT,
    Dependencies TEXT,
    Blockers TEXT,
    RelatedPOAMs TEXT,
    EvidenceOfCompletion TEXT,
    CompletionNotes TEXT,
    ClosureJustification TEXT,
    TestPlan TEXT,
    TestResults TEXT,
    TestDate TEXT,
    TestedBy VARCHAR(256),
    ATOPackageVersion VARCHAR(50),
    SubmittedToAO TEXT,
    ApprovedByAO TEXT,
    AOComments TEXT,
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_POAMs_AspNetUsers_AssignedToUserId FOREIGN KEY (AssignedToUserId) REFERENCES AspNetUsers(Id) ON DELETE SET NULL,
CONSTRAINT FK_POAMs_Sites_SiteId FOREIGN KEY (SiteId) REFERENCES Sites(Id) ON DELETE RESTRICT,
CONSTRAINT FK_POAMs_Teams_AssignedToTeamId FOREIGN KEY (AssignedToTeamId) REFERENCES Teams(Id) ON DELETE SET NULL
);

-- Table: TeamChannels
CREATE TABLE TeamChannels (
    Id INTEGER NOT NULL,
    TeamId INTEGER NOT NULL,
    Name VARCHAR(100) NOT NULL,
    Description VARCHAR(500),
    IsDefault INTEGER NOT NULL,
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
    ModifiedDate TEXT,
    ModifiedBy VARCHAR(256),
    IsActive INTEGER NOT NULL,
CONSTRAINT FK_TeamChannels_Teams_TeamId FOREIGN KEY (TeamId) REFERENCES Teams(Id) ON DELETE CASCADE
);

-- Table: UserTeamMemberships
CREATE TABLE UserTeamMemberships (
    Id INTEGER NOT NULL,
    UserId VARCHAR(256) NOT NULL,
    TeamId INTEGER NOT NULL,
    Role VARCHAR(50),
    JoinedDate TEXT NOT NULL,
    IsActive INTEGER NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
    CreatedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256),
    ModifiedDate TEXT,
CONSTRAINT FK_UserTeamMemberships_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
CONSTRAINT FK_UserTeamMemberships_Teams_TeamId FOREIGN KEY (TeamId) REFERENCES Teams(Id) ON DELETE CASCADE
);

-- Table: DocumentComments
CREATE TABLE DocumentComments (
    Id INTEGER NOT NULL,
    DocumentId INTEGER NOT NULL,
    CommentText VARCHAR(4000) NOT NULL,
    CommentType VARCHAR(50) NOT NULL,
    ParentCommentId INTEGER,
    IsResolved INTEGER NOT NULL,
    ResolvedDate TEXT,
    ResolvedBy VARCHAR(256),
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_DocumentComments_DocumentComments_ParentCommentId FOREIGN KEY (ParentCommentId) REFERENCES DocumentComments(Id) ON DELETE RESTRICT,
CONSTRAINT FK_DocumentComments_Documents_DocumentId FOREIGN KEY (DocumentId) REFERENCES Documents(Id) ON DELETE CASCADE
);

-- Table: DocumentPermissions
CREATE TABLE DocumentPermissions (
    Id INTEGER NOT NULL,
    DocumentId INTEGER,
    FolderId INTEGER,
    UserId VARCHAR(450),
    TeamId INTEGER,
    RoleName VARCHAR(100),
    PermissionType VARCHAR(50) NOT NULL,
    AllowDownload INTEGER NOT NULL,
    AllowPrint INTEGER NOT NULL,
    GrantedDate TEXT NOT NULL,
    GrantedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_DocumentPermissions_DocumentFolders_FolderId FOREIGN KEY (FolderId) REFERENCES DocumentFolders(Id) ON DELETE CASCADE,
CONSTRAINT FK_DocumentPermissions_Documents_DocumentId FOREIGN KEY (DocumentId) REFERENCES Documents(Id) ON DELETE CASCADE
);

-- Table: DocumentReviews
CREATE TABLE DocumentReviews (
    Id INTEGER NOT NULL,
    DocumentId INTEGER NOT NULL,
    ReviewDate TEXT NOT NULL,
    ReviewedBy VARCHAR(256) NOT NULL,
    ReviewStatus VARCHAR(50) NOT NULL,
    ReviewNotes VARCHAR(2000),
    Outcome VARCHAR(100),
    NextReviewDate TEXT,
    RecommendedActions VARCHAR(2000),
    CreatedDate TEXT NOT NULL,
CONSTRAINT FK_DocumentReviews_Documents_DocumentId FOREIGN KEY (DocumentId) REFERENCES Documents(Id) ON DELETE CASCADE
);

-- Table: AssetFindings
CREATE TABLE AssetFindings (
    Id INTEGER NOT NULL,
    AssetId INTEGER NOT NULL,
    RuleId VARCHAR(500) NOT NULL,
    VulnId VARCHAR(50),
    GroupId VARCHAR(50),
    RuleVersion VARCHAR(100),
    StigId VARCHAR(100),
    LegacyIds VARCHAR(500),
    CCIReferences VARCHAR(1000),
    Result VARCHAR(50) NOT NULL,
    Severity VARCHAR(50),
    CAT VARCHAR(10),
    Weight TEXT,
    CheckTime TEXT,
    Message TEXT,
    FindingDetails TEXT,
    Comments TEXT,
    SeverityOverride TEXT,
    SeverityJustification TEXT,
    CheckSystem VARCHAR(500),
    CheckContentRef VARCHAR(500),
    FixId VARCHAR(500),
    IsRemediated INTEGER NOT NULL,
    RemediatedDate TEXT,
    RemediatedBy VARCHAR(100),
    RemediationNotes TEXT,
    BenchmarkId VARCHAR(255),
    FirstDetectedDate TEXT NOT NULL,
    LastScanDate TEXT NOT NULL,
    LastScanFileName VARCHAR(500),
    LastStatusChangeDate TEXT,
    PreviousResult VARCHAR(50),
    LastModifiedDate TEXT,
    ModifiedBy VARCHAR(100),
CONSTRAINT FK_AssetFindings_Assets_AssetId FOREIGN KEY (AssetId) REFERENCES Assets(Id) ON DELETE RESTRICT
);

-- Table: AssetScans
CREATE TABLE AssetScans (
    Id INTEGER NOT NULL,
    AssetId INTEGER NOT NULL,
    Hostname VARCHAR(255),
    IPAddresses VARCHAR(500),
    MACAddress VARCHAR(100),
    TargetIdRef VARCHAR(100),
    ScanStartTime TEXT NOT NULL,
    ScanEndTime TEXT,
    TestSystem VARCHAR(200),
    ToolName VARCHAR(100),
    ToolVersion VARCHAR(50),
    BenchmarkId VARCHAR(255) NOT NULL,
    BenchmarkTitle VARCHAR(500),
    BenchmarkVersion VARCHAR(100),
    STIGId VARCHAR(100),
    ReleaseInfo VARCHAR(500),
    ProfileId VARCHAR(255),
    ProfileTitle VARCHAR(200),
    TotalRules INTEGER NOT NULL,
    PassCount INTEGER NOT NULL,
    FailCount INTEGER NOT NULL,
    NotCheckedCount INTEGER NOT NULL,
    NotApplicableCount INTEGER NOT NULL,
    ErrorCount INTEGER NOT NULL,
    UnknownCount INTEGER NOT NULL,
    DefaultScore TEXT,
    FlatScore TEXT,
    AbsoluteScore TEXT,
    ImportDate TEXT NOT NULL,
    ImportedBy VARCHAR(100),
    SourceFileName VARCHAR(500) NOT NULL,
    SourceFilePath VARCHAR(1000),
    Classification VARCHAR(50),
    Notes TEXT,
    LastModifiedDate TEXT,
    ModifiedBy VARCHAR(100),
CONSTRAINT FK_AssetScans_Assets_AssetId FOREIGN KEY (AssetId) REFERENCES Assets(Id) ON DELETE RESTRICT
);

-- Table: Checklists
CREATE TABLE Checklists (
    Id INTEGER NOT NULL,
    Name VARCHAR(200) NOT NULL,
    Description TEXT,
    AssetId INTEGER NOT NULL,
    BenchmarkId VARCHAR(255),
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(100),
    LastModifiedDate TEXT,
    ModifiedBy VARCHAR(100),
    Status VARCHAR(50) NOT NULL,
    SubmittedDate TEXT,
    SubmittedBy VARCHAR(100),
    ApprovedDate TEXT,
    ApprovedBy VARCHAR(100),
    Notes TEXT,
    TotalItems INTEGER NOT NULL,
    CompletedItems INTEGER NOT NULL,
    FailedItems INTEGER NOT NULL,
    PassedItems INTEGER NOT NULL,
CONSTRAINT FK_Checklists_Assets_AssetId FOREIGN KEY (AssetId) REFERENCES Assets(Id) ON DELETE RESTRICT
);

-- Table: PPSMEntries
CREATE TABLE PPSMEntries (
    Id INTEGER NOT NULL,
    PortNumber INTEGER NOT NULL,
    Protocol VARCHAR(10) NOT NULL,
    ServiceName VARCHAR(200) NOT NULL,
    ServiceDescription VARCHAR(1000),
    Status INTEGER NOT NULL,
    Direction INTEGER NOT NULL,
    IsApproved INTEGER NOT NULL,
    ApprovalDate TEXT,
    ApprovedBy VARCHAR(256),
    Justification VARCHAR(2000),
    RiskLevel INTEGER NOT NULL,
    Source VARCHAR(500),
    Destination VARCHAR(500),
    Notes VARCHAR(2000),
    AssetId INTEGER NOT NULL,
    CreatedDate TEXT NOT NULL,
    LastModifiedDate TEXT,
    CreatedBy VARCHAR(256),
    ModifiedBy VARCHAR(256),
CONSTRAINT FK_PPSMEntries_Assets_AssetId FOREIGN KEY (AssetId) REFERENCES Assets(Id) ON DELETE RESTRICT
);

-- Table: ScanImportHistory
CREATE TABLE ScanImportHistory (
    Id INTEGER NOT NULL,
    AssetId INTEGER NOT NULL,
    ImportDate TEXT NOT NULL,
    ImportedBy VARCHAR(100),
    SourceFileName VARCHAR(500) NOT NULL,
    SourceFilePath VARCHAR(1000),
    ScanStartTime TEXT NOT NULL,
    ScanEndTime TEXT,
    Hostname VARCHAR(255),
    IPAddresses VARCHAR(500),
    MACAddress VARCHAR(100),
    BenchmarkId VARCHAR(255) NOT NULL,
    BenchmarkTitle VARCHAR(500),
    BenchmarkVersion VARCHAR(100),
    STIGId VARCHAR(100),
    ReleaseInfo VARCHAR(500),
    ProfileId VARCHAR(255),
    ProfileTitle VARCHAR(200),
    TestSystem VARCHAR(200),
    ToolName VARCHAR(100),
    ToolVersion VARCHAR(50),
    TotalRulesProcessed INTEGER NOT NULL,
    FindingsAdded INTEGER NOT NULL,
    FindingsUpdated INTEGER NOT NULL,
    Notes TEXT,
CONSTRAINT FK_ScanImportHistory_Assets_AssetId FOREIGN KEY (AssetId) REFERENCES Assets(Id) ON DELETE RESTRICT
);

-- Table: SecurityTestPlans
CREATE TABLE SecurityTestPlans (
    Id INTEGER NOT NULL,
    STPNumber VARCHAR(50) NOT NULL,
    Title VARCHAR(500) NOT NULL,
    SiteId INTEGER NOT NULL,
    AssetId INTEGER NOT NULL,
    TestObjective TEXT NOT NULL,
    TestEnvironment VARCHAR(50) NOT NULL,
    TestingPeriodStart TEXT,
    TestingPeriodEnd TEXT,
    Status VARCHAR(50) NOT NULL,
    ResolutionType TEXT,
    PercentComplete INTEGER NOT NULL,
    CreatedBy VARCHAR(256),
    ReviewedBy VARCHAR(256),
    ApprovedBy VARCHAR(256),
    ReviewDate TEXT,
    ApprovalDate TEXT,
    Notes TEXT,
    ReviewNotes TEXT,
    CreatedDate TEXT NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_SecurityTestPlans_Assets_AssetId FOREIGN KEY (AssetId) REFERENCES Assets(Id) ON DELETE RESTRICT,
CONSTRAINT FK_SecurityTestPlans_Sites_SiteId FOREIGN KEY (SiteId) REFERENCES Sites(Id) ON DELETE RESTRICT
);

-- Table: SoftwareInstallations
CREATE TABLE SoftwareInstallations (
    Id INTEGER NOT NULL,
    Name VARCHAR(200) NOT NULL,
    Vendor VARCHAR(200) NOT NULL,
    Version VARCHAR(100) NOT NULL,
    BuildNumber VARCHAR(100),
    Category INTEGER NOT NULL,
    Type INTEGER NOT NULL,
    Description VARCHAR(2000),
    InstallationDate TEXT,
    InstallationPath VARCHAR(500),
    InstallSizeMB TEXT,
    LicenseType INTEGER NOT NULL,
    LicenseKey VARCHAR(500),
    LicenseExpiration TEXT,
    LicenseCount INTEGER,
    LicenseCost TEXT,
    PurchaseOrderNumber VARCHAR(100),
    IsLicensed INTEGER NOT NULL,
    LatestVersion VARCHAR(100),
    LastUpdateCheck TEXT,
    AutoUpdateEnabled INTEGER NOT NULL,
    LastPatchedDate TEXT,
    SecurityStatus INTEGER NOT NULL,
    ComplianceStatus INTEGER NOT NULL,
    HasKnownVulnerabilities INTEGER NOT NULL,
    VulnerabilityDetails VARCHAR(2000),
    CVEReferences VARCHAR(1000),
    IsSTIGCompliant INTEGER,
    IsFISMAApproved INTEGER,
    ATOStatus INTEGER,
    ATOExpirationDate TEXT,
    SupportEndDate TEXT,
    ExtendedSupportEndDate TEXT,
    SupportContact VARCHAR(200),
    SupportPhone VARCHAR(100),
    SupportEmail VARCHAR(200),
    SupportWebsite VARCHAR(500),
    SHA256Hash VARCHAR(128),
    MD5Hash VARCHAR(64),
    DigitalSignatureVerified INTEGER,
    DigitalSignatureIssuer VARCHAR(500),
    ConfigurationManagementID VARCHAR(100),
    IsBaselineSoftware INTEGER NOT NULL,
    IsApproved INTEGER NOT NULL,
    ApprovalDate TEXT,
    ApprovedBy VARCHAR(256),
    ApprovalJustification VARCHAR(2000),
    Notes VARCHAR(2000),
    DocumentationURL VARCHAR(500),
    AssetId INTEGER NOT NULL,
    CreatedDate TEXT NOT NULL,
    LastModifiedDate TEXT,
    CreatedBy VARCHAR(256),
    ModifiedBy VARCHAR(256),
CONSTRAINT FK_SoftwareInstallations_Assets_AssetId FOREIGN KEY (AssetId) REFERENCES Assets(Id) ON DELETE RESTRICT
);

-- Table: ConMonRequirements
CREATE TABLE ConMonRequirements (
    Id INTEGER NOT NULL,
    ConMonStrategyId INTEGER NOT NULL,
    ControlId VARCHAR(50) NOT NULL,
    CCINumber VARCHAR(20),
    ControlImplementationId INTEGER,
    RequirementName VARCHAR(200) NOT NULL,
    RequirementDescription TEXT,
    MonitoringType INTEGER NOT NULL,
    AssessmentMethod INTEGER NOT NULL,
    Frequency INTEGER NOT NULL,
    FrequencyIntervalDays INTEGER NOT NULL,
    StartDate TEXT,
    NextDueDate TEXT,
    IsContinuous INTEGER NOT NULL,
    IsEventTriggered INTEGER NOT NULL,
    TriggerConditions VARCHAR(500),
    RequiredEvidenceTypes VARCHAR(500),
    RequiresEvidence INTEGER NOT NULL,
    MinimumEvidenceCount INTEGER,
    AssignedTo VARCHAR(100),
    ResponsibleRole VARCHAR(100),
    AutoCreateCalendarEvent INTEGER NOT NULL,
    CalendarEventType INTEGER NOT NULL,
    CalendarEventColor VARCHAR(20),
    ReminderDaysBefore INTEGER,
    Priority VARCHAR(20) NOT NULL,
    IsMandatory INTEGER NOT NULL,
    IsActive INTEGER NOT NULL,
    Status VARCHAR(50) NOT NULL,
    SuspensionReason VARCHAR(500),
    CompletionCount INTEGER NOT NULL,
    LastCompletedDate TEXT,
    LastCompletedBy VARCHAR(100),
    OverdueCount INTEGER NOT NULL,
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(100) NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(100) NOT NULL,
    IsDeleted INTEGER NOT NULL,
    DeletedDate TEXT,
    DeletedBy VARCHAR(100),
CONSTRAINT FK_ConMonRequirements_ConMonStrategies_ConMonStrategyId FOREIGN KEY (ConMonStrategyId) REFERENCES ConMonStrategies(Id) ON DELETE CASCADE,
CONSTRAINT FK_ConMonRequirements_ControlImplementations_ControlImplementationId FOREIGN KEY (ControlImplementationId) REFERENCES ControlImplementations(Id) ON DELETE SET NULL
);

-- Table: ControlEvidence
CREATE TABLE ControlEvidence (
    Id INTEGER NOT NULL,
    ControlImplementationId INTEGER NOT NULL,
    Title VARCHAR(200) NOT NULL,
    Description TEXT,
    EvidenceType VARCHAR(50) NOT NULL,
    FilePath TEXT,
    URL TEXT,
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_ControlEvidence_ControlImplementations_ControlImplementationId FOREIGN KEY (ControlImplementationId) REFERENCES ControlImplementations(Id) ON DELETE CASCADE
);

-- Table: Milestones
CREATE TABLE Milestones (
    Id INTEGER NOT NULL,
    POAMId INTEGER,
    ControlImplementationId INTEGER,
    Title VARCHAR(200) NOT NULL,
    Description TEXT,
    Status VARCHAR(50) NOT NULL,
    ResolutionType TEXT,
    Priority INTEGER NOT NULL,
    ScheduledStartDate TEXT,
    ScheduledCompletionDate TEXT,
    ActualStartDate TEXT,
    ActualCompletionDate TEXT,
    AssignedTo VARCHAR(256),
    AssignedToUserId VARCHAR(256),
    Team VARCHAR(256),
    AssignedToTeamId INTEGER,
    CompletionNotes TEXT,
    DependsOn TEXT,
    Blockers TEXT,
    EstimatedCost TEXT,
    ActualCost TEXT,
    ResourcesRequired TEXT,
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_Milestones_AspNetUsers_AssignedToUserId FOREIGN KEY (AssignedToUserId) REFERENCES AspNetUsers(Id) ON DELETE SET NULL,
CONSTRAINT FK_Milestones_ControlImplementations_ControlImplementationId FOREIGN KEY (ControlImplementationId) REFERENCES ControlImplementations(Id) ON DELETE CASCADE,
CONSTRAINT FK_Milestones_POAMs_POAMId FOREIGN KEY (POAMId) REFERENCES POAMs(Id) ON DELETE CASCADE,
CONSTRAINT FK_Milestones_Teams_AssignedToTeamId FOREIGN KEY (AssignedToTeamId) REFERENCES Teams(Id) ON DELETE SET NULL
);

-- Table: POAMAttachments
CREATE TABLE POAMAttachments (
    Id INTEGER NOT NULL,
    POAMId INTEGER NOT NULL,
    FileName VARCHAR(500) NOT NULL,
    FileDescription TEXT,
    FilePath VARCHAR(1000) NOT NULL,
    FileType VARCHAR(100) NOT NULL,
    FileSize INTEGER NOT NULL,
    UploadedDate TEXT NOT NULL,
    UploadedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_POAMAttachments_POAMs_POAMId FOREIGN KEY (POAMId) REFERENCES POAMs(Id) ON DELETE CASCADE
);

-- Table: POAMComments
CREATE TABLE POAMComments (
    Id INTEGER NOT NULL,
    POAMId INTEGER NOT NULL,
    CommentText TEXT NOT NULL,
    CommentType VARCHAR(50) NOT NULL,
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_POAMComments_POAMs_POAMId FOREIGN KEY (POAMId) REFERENCES POAMs(Id) ON DELETE CASCADE
);

-- Table: POAMEvidences
CREATE TABLE POAMEvidences (
    Id INTEGER NOT NULL,
    POAMId INTEGER NOT NULL,
    EvidenceFileId INTEGER NOT NULL,
    LinkType VARCHAR(100) NOT NULL,
    Notes VARCHAR(2000),
    LinkedDate TEXT NOT NULL,
    LinkedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_POAMEvidences_EvidenceFiles_EvidenceFileId FOREIGN KEY (EvidenceFileId) REFERENCES EvidenceFiles(Id) ON DELETE RESTRICT,
CONSTRAINT FK_POAMEvidences_POAMs_POAMId FOREIGN KEY (POAMId) REFERENCES POAMs(Id) ON DELETE CASCADE
);

-- Table: TeamMessages
CREATE TABLE TeamMessages (
    Id INTEGER NOT NULL,
    TeamId INTEGER NOT NULL,
    ChannelId INTEGER NOT NULL,
    UserId VARCHAR(450) NOT NULL,
    Content VARCHAR(2000) NOT NULL,
    Type INTEGER NOT NULL,
    CreatedDate TEXT NOT NULL,
    ModifiedDate TEXT,
    IsEdited INTEGER NOT NULL,
    IsDeleted INTEGER NOT NULL,
    ReferencedEntityType VARCHAR(50),
    ReferencedEntityId INTEGER,
CONSTRAINT FK_TeamMessages_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE RESTRICT,
CONSTRAINT FK_TeamMessages_TeamChannels_ChannelId FOREIGN KEY (ChannelId) REFERENCES TeamChannels(Id) ON DELETE RESTRICT,
CONSTRAINT FK_TeamMessages_Teams_TeamId FOREIGN KEY (TeamId) REFERENCES Teams(Id) ON DELETE CASCADE
);

-- Table: ChecklistItems
CREATE TABLE ChecklistItems (
    Id INTEGER NOT NULL,
    ChecklistId INTEGER NOT NULL,
    FindingId INTEGER NOT NULL,
    Comments TEXT,
    RemediationPlan TEXT,
    TargetRemediationDate TEXT,
    AssignedTo VARCHAR(100),
    StatusOverride VARCHAR(50),
    StatusJustification TEXT,
    CreatedDate TEXT NOT NULL,
    LastModifiedDate TEXT,
    ModifiedBy VARCHAR(100),
CONSTRAINT FK_ChecklistItems_AssetFindings_FindingId FOREIGN KEY (FindingId) REFERENCES AssetFindings(Id) ON DELETE RESTRICT,
CONSTRAINT FK_ChecklistItems_Checklists_ChecklistId FOREIGN KEY (ChecklistId) REFERENCES Checklists(Id) ON DELETE CASCADE
);

-- Table: CalendarEvents
CREATE TABLE CalendarEvents (
    Id INTEGER NOT NULL,
    Title VARCHAR(500) NOT NULL,
    Description VARCHAR(4000),
    EventType INTEGER NOT NULL,
    EventCategory VARCHAR(100) NOT NULL,
    StartDate TEXT NOT NULL,
    EndDate TEXT,
    IsAllDay INTEGER NOT NULL,
    TimeZone VARCHAR(100),
    IsRecurring INTEGER NOT NULL,
    RecurrencePattern VARCHAR(100),
    RecurrenceInterval INTEGER,
    RecurrenceEndDate TEXT,
    RecurrenceDaysOfWeek VARCHAR(200),
    Color VARCHAR(50) NOT NULL,
    Icon VARCHAR(50),
    POAMId INTEGER,
    STPId INTEGER,
    DocumentId INTEGER,
    ConMonActivityId INTEGER,
    Status VARCHAR(50) NOT NULL,
    IsCompleted INTEGER NOT NULL,
    CompletedDate TEXT,
    CompletionNotes VARCHAR(4000),
    SendReminder INTEGER NOT NULL,
    ReminderDaysBefore INTEGER,
    LastReminderSent TEXT,
    AssignedTo VARCHAR(1000),
    Attendees VARCHAR(2000),
    Location VARCHAR(500),
    MeetingUrl VARCHAR(1000),
    Resources VARCHAR(2000),
    Priority VARCHAR(50) NOT NULL,
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256) NOT NULL,
    IsDeleted INTEGER NOT NULL,
    DeletedDate TEXT,
    DeletedBy VARCHAR(256),
CONSTRAINT FK_CalendarEvents_Documents_DocumentId FOREIGN KEY (DocumentId) REFERENCES Documents(Id) ON DELETE SET NULL,
CONSTRAINT FK_CalendarEvents_POAMs_POAMId FOREIGN KEY (POAMId) REFERENCES POAMs(Id) ON DELETE SET NULL,
CONSTRAINT FK_CalendarEvents_SecurityTestPlans_STPId FOREIGN KEY (STPId) REFERENCES SecurityTestPlans(Id) ON DELETE SET NULL
);

-- Table: STPActivityLogs
CREATE TABLE STPActivityLogs (
    Id INTEGER NOT NULL,
    STPId INTEGER NOT NULL,
    ActivityType VARCHAR(100) NOT NULL,
    Description TEXT NOT NULL,
    RelatedData TEXT,
    PerformedBy VARCHAR(256) NOT NULL,
    Timestamp TEXT NOT NULL,
CONSTRAINT FK_STPActivityLogs_SecurityTestPlans_STPId FOREIGN KEY (STPId) REFERENCES SecurityTestPlans(Id) ON DELETE CASCADE
);

-- Table: STPControlScopes
CREATE TABLE STPControlScopes (
    Id INTEGER NOT NULL,
    STPId INTEGER NOT NULL,
    ControlId VARCHAR(50) NOT NULL,
    ControlName VARCHAR(500) NOT NULL,
    ControlFamily VARCHAR(50) NOT NULL,
    TotalCCIs INTEGER NOT NULL,
    TotalTestCases INTEGER NOT NULL,
    PassedTestCases INTEGER NOT NULL,
    FailedTestCases INTEGER NOT NULL,
    InProgressTestCases INTEGER NOT NULL,
    NotStartedTestCases INTEGER NOT NULL,
    NotApplicableTestCases INTEGER NOT NULL,
    CompletionPercentage INTEGER NOT NULL,
CONSTRAINT FK_STPControlScopes_SecurityTestPlans_STPId FOREIGN KEY (STPId) REFERENCES SecurityTestPlans(Id) ON DELETE CASCADE
);

-- Table: STPTestCases
CREATE TABLE STPTestCases (
    Id INTEGER NOT NULL,
    STPId INTEGER NOT NULL,
    ControlId VARCHAR(50) NOT NULL,
    CCINumber VARCHAR(20) NOT NULL,
    CCIDefinition TEXT NOT NULL,
    VulnId VARCHAR(50) NOT NULL,
    RuleId VARCHAR(100),
    VulnTitle TEXT,
    Severity VARCHAR(20),
    FindingId INTEGER NOT NULL,
    TestMethod VARCHAR(50) NOT NULL,
    TestProcedure TEXT,
    ExpectedResult TEXT,
    TestStatus VARCHAR(50) NOT NULL,
    TestResult TEXT,
    AssignedTo VARCHAR(256),
    AssignedToUserId VARCHAR(256),
    AssignedToTeamId INTEGER,
    TestDate TEXT,
    TestedBy VARCHAR(256),
    ActualResult TEXT,
    Notes TEXT,
    RecommendedAction TEXT,
    POAMCreated INTEGER NOT NULL,
    POAMId INTEGER,
    HasEvidence INTEGER NOT NULL,
    CreatedDate TEXT NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_STPTestCases_AspNetUsers_AssignedToUserId FOREIGN KEY (AssignedToUserId) REFERENCES AspNetUsers(Id) ON DELETE SET NULL,
CONSTRAINT FK_STPTestCases_AssetFindings_FindingId FOREIGN KEY (FindingId) REFERENCES AssetFindings(Id) ON DELETE RESTRICT,
CONSTRAINT FK_STPTestCases_POAMs_POAMId FOREIGN KEY (POAMId) REFERENCES POAMs(Id) ON DELETE SET NULL,
CONSTRAINT FK_STPTestCases_SecurityTestPlans_STPId FOREIGN KEY (STPId) REFERENCES SecurityTestPlans(Id) ON DELETE CASCADE,
CONSTRAINT FK_STPTestCases_Teams_AssignedToTeamId FOREIGN KEY (AssignedToTeamId) REFERENCES Teams(Id) ON DELETE SET NULL
);

-- Table: WorkItems
CREATE TABLE WorkItems (
    Id INTEGER NOT NULL,
    Title VARCHAR(200) NOT NULL,
    Description TEXT,
    Status VARCHAR(50) NOT NULL,
    Priority VARCHAR(50) NOT NULL,
    WorkItemType VARCHAR(50),
    AssignedToUserId VARCHAR(256),
    AssignedToTeamId INTEGER,
    RelatedPOAMId INTEGER,
    RelatedMilestoneId INTEGER,
    RelatedSiteId INTEGER,
    StartDate TEXT,
    DueDate TEXT,
    CompletedDate TEXT,
    EstimatedHours INTEGER,
    ActualHours INTEGER,
    AcceptanceCriteria VARCHAR(2000),
    Notes VARCHAR(2000),
    Tags VARCHAR(500),
    IsArchived INTEGER NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
    CreatedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256),
    ModifiedDate TEXT,
CONSTRAINT FK_WorkItems_AspNetUsers_AssignedToUserId FOREIGN KEY (AssignedToUserId) REFERENCES AspNetUsers(Id) ON DELETE SET NULL,
CONSTRAINT FK_WorkItems_Milestones_RelatedMilestoneId FOREIGN KEY (RelatedMilestoneId) REFERENCES Milestones(Id) ON DELETE SET NULL,
CONSTRAINT FK_WorkItems_POAMs_RelatedPOAMId FOREIGN KEY (RelatedPOAMId) REFERENCES POAMs(Id) ON DELETE SET NULL,
CONSTRAINT FK_WorkItems_Sites_RelatedSiteId FOREIGN KEY (RelatedSiteId) REFERENCES Sites(Id) ON DELETE SET NULL,
CONSTRAINT FK_WorkItems_Teams_AssignedToTeamId FOREIGN KEY (AssignedToTeamId) REFERENCES Teams(Id) ON DELETE SET NULL
);

-- Table: ConMonActivities
CREATE TABLE ConMonActivities (
    Id INTEGER NOT NULL,
    ConMonRequirementId INTEGER NOT NULL,
    CalendarEventId INTEGER,
    ScheduledDate TEXT NOT NULL,
    CompletedDate TEXT,
    Status VARCHAR(50) NOT NULL,
    CompletedBy VARCHAR(100),
    ReviewedBy VARCHAR(100),
    ReviewedDate TEXT,
    Result VARCHAR(50) NOT NULL,
    Findings TEXT,
    Notes TEXT,
    EvidenceIds VARCHAR(1000),
    EvidenceCount INTEGER NOT NULL,
    IssuesIdentified INTEGER NOT NULL,
    POAMId INTEGER,
    DaysOverdue INTEGER NOT NULL,
    Duration TEXT,
    RequiresApproval INTEGER NOT NULL,
    ApprovedBy VARCHAR(100),
    ApprovalDate TEXT,
    CreatedDate TEXT NOT NULL,
    CreatedBy VARCHAR(100) NOT NULL,
    ModifiedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(100) NOT NULL,
    IsDeleted INTEGER NOT NULL,
    DeletedDate TEXT,
    DeletedBy VARCHAR(100),
CONSTRAINT FK_ConMonActivities_CalendarEvents_CalendarEventId FOREIGN KEY (CalendarEventId) REFERENCES CalendarEvents(Id) ON DELETE SET NULL,
CONSTRAINT FK_ConMonActivities_ConMonRequirements_ConMonRequirementId FOREIGN KEY (ConMonRequirementId) REFERENCES ConMonRequirements(Id) ON DELETE CASCADE,
CONSTRAINT FK_ConMonActivities_POAMs_POAMId FOREIGN KEY (POAMId) REFERENCES POAMs(Id) ON DELETE SET NULL
);

-- Table: STPEvidences
CREATE TABLE STPEvidences (
    Id INTEGER NOT NULL,
    STPTestCaseId INTEGER NOT NULL,
    FileName VARCHAR(500) NOT NULL,
    FileDescription TEXT,
    FilePath VARCHAR(1000) NOT NULL,
    FileType VARCHAR(100) NOT NULL,
    FileSize INTEGER NOT NULL,
    UploadedDate TEXT NOT NULL,
    UploadedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_STPEvidences_STPTestCases_STPTestCaseId FOREIGN KEY (STPTestCaseId) REFERENCES STPTestCases(Id) ON DELETE CASCADE
);

-- Table: STPTestCaseEvidences
CREATE TABLE STPTestCaseEvidences (
    Id INTEGER NOT NULL,
    STPTestCaseId INTEGER NOT NULL,
    EvidenceFileId INTEGER NOT NULL,
    LinkType VARCHAR(100) NOT NULL,
    Notes VARCHAR(2000),
    LinkedDate TEXT NOT NULL,
    LinkedBy VARCHAR(256) NOT NULL,
CONSTRAINT FK_STPTestCaseEvidences_EvidenceFiles_EvidenceFileId FOREIGN KEY (EvidenceFileId) REFERENCES EvidenceFiles(Id) ON DELETE RESTRICT,
CONSTRAINT FK_STPTestCaseEvidences_STPTestCases_STPTestCaseId FOREIGN KEY (STPTestCaseId) REFERENCES STPTestCases(Id) ON DELETE CASCADE
);

-- Table: WorkItemAttachments
CREATE TABLE WorkItemAttachments (
    Id INTEGER NOT NULL,
    WorkItemId INTEGER NOT NULL,
    FileName VARCHAR(255) NOT NULL,
    FilePath VARCHAR(500) NOT NULL,
    FileType VARCHAR(100),
    FileSize INTEGER NOT NULL,
    Description VARCHAR(500),
    UploadedBy VARCHAR(256) NOT NULL,
    UploadedDate TEXT NOT NULL,
CONSTRAINT FK_WorkItemAttachments_WorkItems_WorkItemId FOREIGN KEY (WorkItemId) REFERENCES WorkItems(Id) ON DELETE CASCADE
);

-- Table: WorkItemComments
CREATE TABLE WorkItemComments (
    Id INTEGER NOT NULL,
    WorkItemId INTEGER NOT NULL,
    Comment TEXT NOT NULL,
    CreatedBy VARCHAR(256) NOT NULL,
    CreatedDate TEXT NOT NULL,
    ModifiedBy VARCHAR(256),
    ModifiedDate TEXT,
CONSTRAINT FK_WorkItemComments_WorkItems_WorkItemId FOREIGN KEY (WorkItemId) REFERENCES WorkItems(Id) ON DELETE CASCADE
);

-- =============================================
-- INDEXES
-- =============================================

CREATE INDEX IX_ApplicationVersions_DeployedDate ON ApplicationVersions (DeployedDate);
CREATE INDEX IX_ApplicationVersions_IsCurrent ON ApplicationVersions (IsCurrent);
CREATE INDEX IX_ApplicationVersions_Version ON ApplicationVersions (Version);
CREATE INDEX IX_AspNetRoleClaims_RoleId ON AspNetRoleClaims (RoleId);
CREATE UNIQUE INDEX RoleNameIndex ON AspNetRoles (NormalizedName);
CREATE INDEX IX_AspNetUserClaims_UserId ON AspNetUserClaims (UserId);
CREATE INDEX IX_AspNetUserLogins_UserId ON AspNetUserLogins (UserId);
CREATE INDEX IX_AspNetUserRoles_RoleId ON AspNetUserRoles (RoleId);
CREATE INDEX EmailIndex ON AspNetUsers (NormalizedEmail);
CREATE UNIQUE INDEX UserNameIndex ON AspNetUsers (NormalizedUserName);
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
CREATE UNIQUE INDEX IX_ConMonActivities_CalendarEventId ON ConMonActivities (CalendarEventId);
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

COMMIT;

-- Re-enable foreign keys
PRAGMA foreign_keys = ON;

