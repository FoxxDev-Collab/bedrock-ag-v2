using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BedrockAG.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    FirstName = table.Column<string>(type: "TEXT", nullable: true),
                    LastName = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastLoginDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    AvatarColor = table.Column<string>(type: "TEXT", nullable: false),
                    UserName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "INTEGER", nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: true),
                    SecurityStamp = table.Column<string>(type: "TEXT", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "TEXT", nullable: true),
                    PhoneNumber = table.Column<string>(type: "TEXT", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "INTEGER", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Benchmarks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BenchmarkId = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Version = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Release = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    BenchmarkDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    StatusDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Publisher = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Source = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    IsCurrentVersion = table.Column<bool>(type: "INTEGER", nullable: false),
                    PreviousVersionId = table.Column<int>(type: "INTEGER", nullable: true),
                    VersionNotes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    TotalRules = table.Column<int>(type: "INTEGER", nullable: false),
                    HighSeverityCount = table.Column<int>(type: "INTEGER", nullable: false),
                    MediumSeverityCount = table.Column<int>(type: "INTEGER", nullable: false),
                    LowSeverityCount = table.Column<int>(type: "INTEGER", nullable: false),
                    ImplementedCount = table.Column<int>(type: "INTEGER", nullable: false),
                    NotImplementedCount = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Benchmarks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Benchmarks_Benchmarks_PreviousVersionId",
                        column: x => x.PreviousVersionId,
                        principalTable: "Benchmarks",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CCIControls",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CCINumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    PublishDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Contributor = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Definition = table.Column<string>(type: "TEXT", nullable: false),
                    Type = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    CCIListVersion = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    CCIListPublishDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ImportDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ImportedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    SourceFileName = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    SearchableText = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CCIControls", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sites",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Location = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sites", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "STIGLibrary",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BenchmarkId = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    Version = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Release = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    BenchmarkDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    StatusDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    VulnId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    RuleId = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    GroupId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    RuleVersion = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    SRGTitle = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Severity = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Weight = table.Column<decimal>(type: "TEXT", nullable: false),
                    CAT = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    RuleTitle = table.Column<string>(type: "TEXT", nullable: false),
                    VulnDiscussion = table.Column<string>(type: "TEXT", nullable: true),
                    FalsePositives = table.Column<string>(type: "TEXT", nullable: true),
                    FalseNegatives = table.Column<string>(type: "TEXT", nullable: true),
                    Documentable = table.Column<string>(type: "TEXT", nullable: true),
                    Mitigations = table.Column<string>(type: "TEXT", nullable: true),
                    SeverityOverrideGuidance = table.Column<string>(type: "TEXT", nullable: true),
                    PotentialImpacts = table.Column<string>(type: "TEXT", nullable: true),
                    ThirdPartyTools = table.Column<string>(type: "TEXT", nullable: true),
                    MitigationControl = table.Column<string>(type: "TEXT", nullable: true),
                    Responsibility = table.Column<string>(type: "TEXT", nullable: true),
                    IAControls = table.Column<string>(type: "TEXT", nullable: true),
                    FixId = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    FixText = table.Column<string>(type: "TEXT", nullable: true),
                    CheckId = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    CheckContent = table.Column<string>(type: "TEXT", nullable: true),
                    CheckContentRef = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    CCIReferences = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    LegacyIds = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    DCPublisher = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    DCSource = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    DCType = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    DCSubject = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    DCIdentifier = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    IsApplicable = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsImplemented = table.Column<bool>(type: "INTEGER", nullable: false),
                    ImplementationDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ImplementationNotes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    ComplianceStatus = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    SourceFileName = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    ImportDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ImportedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    SearchableText = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_STIGLibrary", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RoleId = table.Column<string>(type: "TEXT", nullable: false),
                    ClaimType = table.Column<string>(type: "TEXT", nullable: true),
                    ClaimValue = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    ClaimType = table.Column<string>(type: "TEXT", nullable: true),
                    ClaimValue = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "TEXT", nullable: false),
                    ProviderKey = table.Column<string>(type: "TEXT", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "TEXT", nullable: true),
                    UserId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    RoleId = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    LoginProvider = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Value = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CCIReferences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CCIControlId = table.Column<int>(type: "INTEGER", nullable: false),
                    Creator = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Version = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Location = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Index = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    ControlFamily = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    ControlNumber = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    ControlEnhancement = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    ControlPart = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CCIReferences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CCIReferences_CCIControls_CCIControlId",
                        column: x => x.CCIControlId,
                        principalTable: "CCIControls",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Assets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    DeviceCategory = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    OperatingSystem = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    IPAddresses = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    MACAddress = table.Column<string>(type: "TEXT", maxLength: 17, nullable: true),
                    Hostname = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    SerialNumber = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    AssetTag = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Manufacturer = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Model = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    PurchaseDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    WarrantyExpiration = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    SiteId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Assets_Sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "Sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CCIAssessments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CCINumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ControlId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    SiteId = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    AffectsConfidentiality = table.Column<bool>(type: "INTEGER", nullable: false),
                    AffectsIntegrity = table.Column<bool>(type: "INTEGER", nullable: false),
                    AffectsAvailability = table.Column<bool>(type: "INTEGER", nullable: false),
                    RiskAssessmentNotes = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CCIAssessments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CCIAssessments_Sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "Sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ControlImplementations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ControlId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    SiteId = table.Column<int>(type: "INTEGER", nullable: false),
                    CategorizeStatus = table.Column<string>(type: "TEXT", nullable: false),
                    SelectStatus = table.Column<string>(type: "TEXT", nullable: false),
                    ImplementStatus = table.Column<string>(type: "TEXT", nullable: false),
                    AssessStatus = table.Column<string>(type: "TEXT", nullable: false),
                    AuthorizeStatus = table.Column<string>(type: "TEXT", nullable: false),
                    MonitorStatus = table.Column<string>(type: "TEXT", nullable: false),
                    ImplementationStatus = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    ComplianceStatus = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    ImplementationDescription = table.Column<string>(type: "TEXT", nullable: true),
                    ResponsibleParty = table.Column<string>(type: "TEXT", nullable: true),
                    TargetCompletionDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ActualCompletionDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    AssessmentMethod = table.Column<string>(type: "TEXT", nullable: true),
                    LastAssessmentDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    AssessmentFindings = table.Column<string>(type: "TEXT", nullable: true),
                    Assessor = table.Column<string>(type: "TEXT", nullable: true),
                    HasPOAM = table.Column<bool>(type: "INTEGER", nullable: false),
                    POAMDescription = table.Column<string>(type: "TEXT", nullable: true),
                    POAMDueDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    Notes = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ControlImplementations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ControlImplementations_Sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "Sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ControlStatuses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ControlId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    SiteId = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    IsManualOverride = table.Column<bool>(type: "INTEGER", nullable: false),
                    OverrideReason = table.Column<string>(type: "TEXT", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ControlStatuses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ControlStatuses_Sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "Sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "POAMs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    POAMNumber = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    SiteId = table.Column<int>(type: "INTEGER", nullable: false),
                    ControlId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    CCIReferences = table.Column<string>(type: "TEXT", nullable: true),
                    VulnerabilityIds = table.Column<string>(type: "TEXT", nullable: true),
                    WeaknessDescription = table.Column<string>(type: "TEXT", nullable: false),
                    WeaknessSource = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    RiskLevel = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Likelihood = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Impact = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    RiskAssessment = table.Column<string>(type: "TEXT", nullable: false),
                    AffectsConfidentiality = table.Column<bool>(type: "INTEGER", nullable: false),
                    AffectsIntegrity = table.Column<bool>(type: "INTEGER", nullable: false),
                    AffectsAvailability = table.Column<bool>(type: "INTEGER", nullable: false),
                    MitigationStrategy = table.Column<string>(type: "TEXT", nullable: false),
                    MitigationType = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    TemporaryMitigations = table.Column<string>(type: "TEXT", nullable: true),
                    ResourcesRequired = table.Column<string>(type: "TEXT", nullable: true),
                    ScheduledStartDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ScheduledCompletionDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ActualStartDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ActualCompletionDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ExtensionRequestDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ExtensionJustification = table.Column<string>(type: "TEXT", nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    PercentComplete = table.Column<int>(type: "INTEGER", nullable: false),
                    StatusComments = table.Column<string>(type: "TEXT", nullable: true),
                    LastReviewDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ReviewedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    AssignedTo = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    EstimatedCost = table.Column<decimal>(type: "TEXT", nullable: true),
                    ActualCost = table.Column<decimal>(type: "TEXT", nullable: true),
                    CostJustification = table.Column<string>(type: "TEXT", nullable: true),
                    Dependencies = table.Column<string>(type: "TEXT", nullable: true),
                    Blockers = table.Column<string>(type: "TEXT", nullable: true),
                    RelatedPOAMs = table.Column<string>(type: "TEXT", nullable: true),
                    EvidenceOfCompletion = table.Column<string>(type: "TEXT", nullable: true),
                    CompletionNotes = table.Column<string>(type: "TEXT", nullable: true),
                    ClosureJustification = table.Column<string>(type: "TEXT", nullable: true),
                    TestPlan = table.Column<string>(type: "TEXT", nullable: true),
                    TestResults = table.Column<string>(type: "TEXT", nullable: true),
                    TestDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    TestedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    ATOPackageVersion = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    SubmittedToAO = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ApprovedByAO = table.Column<DateTime>(type: "TEXT", nullable: true),
                    AOComments = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_POAMs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_POAMs_Sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "Sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AssetFindings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AssetId = table.Column<int>(type: "INTEGER", nullable: false),
                    RuleId = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    VulnId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    GroupId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    RuleVersion = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    StigId = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    LegacyIds = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    CCIReferences = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    Result = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Severity = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    CAT = table.Column<string>(type: "TEXT", maxLength: 10, nullable: true),
                    Weight = table.Column<decimal>(type: "TEXT", nullable: true),
                    CheckTime = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Message = table.Column<string>(type: "TEXT", nullable: true),
                    FindingDetails = table.Column<string>(type: "TEXT", nullable: true),
                    Comments = table.Column<string>(type: "TEXT", nullable: true),
                    SeverityOverride = table.Column<string>(type: "TEXT", nullable: true),
                    SeverityJustification = table.Column<string>(type: "TEXT", nullable: true),
                    CheckSystem = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    CheckContentRef = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    FixId = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    IsRemediated = table.Column<bool>(type: "INTEGER", nullable: false),
                    RemediatedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    RemediatedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    RemediationNotes = table.Column<string>(type: "TEXT", nullable: true),
                    BenchmarkId = table.Column<string>(type: "TEXT", maxLength: 255, nullable: true),
                    FirstDetectedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastScanDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastScanFileName = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    LastStatusChangeDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    PreviousResult = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    LastModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetFindings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssetFindings_Assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AssetScans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AssetId = table.Column<int>(type: "INTEGER", nullable: false),
                    Hostname = table.Column<string>(type: "TEXT", maxLength: 255, nullable: true),
                    IPAddresses = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    MACAddress = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    TargetIdRef = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ScanStartTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ScanEndTime = table.Column<DateTime>(type: "TEXT", nullable: true),
                    TestSystem = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    ToolName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ToolVersion = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    BenchmarkId = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    BenchmarkTitle = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    BenchmarkVersion = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    STIGId = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ReleaseInfo = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    ProfileId = table.Column<string>(type: "TEXT", maxLength: 255, nullable: true),
                    ProfileTitle = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    TotalRules = table.Column<int>(type: "INTEGER", nullable: false),
                    PassCount = table.Column<int>(type: "INTEGER", nullable: false),
                    FailCount = table.Column<int>(type: "INTEGER", nullable: false),
                    NotCheckedCount = table.Column<int>(type: "INTEGER", nullable: false),
                    NotApplicableCount = table.Column<int>(type: "INTEGER", nullable: false),
                    ErrorCount = table.Column<int>(type: "INTEGER", nullable: false),
                    UnknownCount = table.Column<int>(type: "INTEGER", nullable: false),
                    DefaultScore = table.Column<decimal>(type: "TEXT", nullable: true),
                    FlatScore = table.Column<decimal>(type: "TEXT", nullable: true),
                    AbsoluteScore = table.Column<decimal>(type: "TEXT", nullable: true),
                    ImportDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ImportedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    SourceFileName = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    SourceFilePath = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    Classification = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Notes = table.Column<string>(type: "TEXT", nullable: true),
                    LastModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetScans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssetScans_Assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Checklists",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    AssetId = table.Column<int>(type: "INTEGER", nullable: false),
                    BenchmarkId = table.Column<string>(type: "TEXT", maxLength: 255, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    LastModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    SubmittedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    SubmittedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ApprovedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ApprovedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "TEXT", nullable: true),
                    TotalItems = table.Column<int>(type: "INTEGER", nullable: false),
                    CompletedItems = table.Column<int>(type: "INTEGER", nullable: false),
                    FailedItems = table.Column<int>(type: "INTEGER", nullable: false),
                    PassedItems = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Checklists", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Checklists_Assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PPSMEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PortNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    Protocol = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    ServiceName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    ServiceDescription = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    Direction = table.Column<int>(type: "INTEGER", nullable: false),
                    IsApproved = table.Column<bool>(type: "INTEGER", nullable: false),
                    ApprovalDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ApprovedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    Justification = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    RiskLevel = table.Column<int>(type: "INTEGER", nullable: false),
                    Source = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Destination = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    AssetId = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PPSMEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PPSMEntries_Assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ScanImportHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AssetId = table.Column<int>(type: "INTEGER", nullable: false),
                    ImportDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ImportedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    SourceFileName = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    SourceFilePath = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    ScanStartTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ScanEndTime = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Hostname = table.Column<string>(type: "TEXT", maxLength: 255, nullable: true),
                    IPAddresses = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    MACAddress = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    BenchmarkId = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    BenchmarkTitle = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    BenchmarkVersion = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    STIGId = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ReleaseInfo = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    ProfileId = table.Column<string>(type: "TEXT", maxLength: 255, nullable: true),
                    ProfileTitle = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    TestSystem = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    ToolName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ToolVersion = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    TotalRulesProcessed = table.Column<int>(type: "INTEGER", nullable: false),
                    FindingsAdded = table.Column<int>(type: "INTEGER", nullable: false),
                    FindingsUpdated = table.Column<int>(type: "INTEGER", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScanImportHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScanImportHistory_Assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SecurityTestPlans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    STPNumber = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    SiteId = table.Column<int>(type: "INTEGER", nullable: false),
                    AssetId = table.Column<int>(type: "INTEGER", nullable: false),
                    TestObjective = table.Column<string>(type: "TEXT", nullable: false),
                    TestEnvironment = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    TestingPeriodStart = table.Column<DateTime>(type: "TEXT", nullable: true),
                    TestingPeriodEnd = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    PercentComplete = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    ReviewedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    ApprovedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    ReviewDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ApprovalDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Notes = table.Column<string>(type: "TEXT", nullable: true),
                    ReviewNotes = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecurityTestPlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SecurityTestPlans_Assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SecurityTestPlans_Sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "Sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SoftwareInstallations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Vendor = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Version = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    BuildNumber = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Category = table.Column<int>(type: "INTEGER", nullable: false),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    InstallationDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    InstallationPath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    InstallSizeMB = table.Column<decimal>(type: "TEXT", nullable: true),
                    LicenseType = table.Column<int>(type: "INTEGER", nullable: false),
                    LicenseKey = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    LicenseExpiration = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LicenseCount = table.Column<int>(type: "INTEGER", nullable: true),
                    LicenseCost = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    PurchaseOrderNumber = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    IsLicensed = table.Column<bool>(type: "INTEGER", nullable: false),
                    LatestVersion = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    LastUpdateCheck = table.Column<DateTime>(type: "TEXT", nullable: true),
                    AutoUpdateEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastPatchedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    SecurityStatus = table.Column<int>(type: "INTEGER", nullable: false),
                    ComplianceStatus = table.Column<int>(type: "INTEGER", nullable: false),
                    HasKnownVulnerabilities = table.Column<bool>(type: "INTEGER", nullable: false),
                    VulnerabilityDetails = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    CVEReferences = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    IsSTIGCompliant = table.Column<bool>(type: "INTEGER", nullable: true),
                    IsFISMAApproved = table.Column<bool>(type: "INTEGER", nullable: true),
                    ATOStatus = table.Column<int>(type: "INTEGER", nullable: true),
                    ATOExpirationDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    SupportEndDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ExtendedSupportEndDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    SupportContact = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    SupportPhone = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    SupportEmail = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    SupportWebsite = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    SHA256Hash = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    MD5Hash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    DigitalSignatureVerified = table.Column<bool>(type: "INTEGER", nullable: true),
                    DigitalSignatureIssuer = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    ConfigurationManagementID = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    IsBaselineSoftware = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsApproved = table.Column<bool>(type: "INTEGER", nullable: false),
                    ApprovalDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ApprovedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    ApprovalJustification = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    DocumentationURL = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    AssetId = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SoftwareInstallations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SoftwareInstallations_Assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ControlEvidence",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ControlImplementationId = table.Column<int>(type: "INTEGER", nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    EvidenceType = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    FilePath = table.Column<string>(type: "TEXT", nullable: true),
                    URL = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ControlEvidence", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ControlEvidence_ControlImplementations_ControlImplementationId",
                        column: x => x.ControlImplementationId,
                        principalTable: "ControlImplementations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Milestones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    POAMId = table.Column<int>(type: "INTEGER", nullable: true),
                    ControlImplementationId = table.Column<int>(type: "INTEGER", nullable: true),
                    Title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Priority = table.Column<int>(type: "INTEGER", nullable: false),
                    ScheduledStartDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ScheduledCompletionDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ActualStartDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ActualCompletionDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    AssignedTo = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    Team = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    PercentComplete = table.Column<int>(type: "INTEGER", nullable: false),
                    CompletionNotes = table.Column<string>(type: "TEXT", nullable: true),
                    DependsOn = table.Column<string>(type: "TEXT", nullable: true),
                    Blockers = table.Column<string>(type: "TEXT", nullable: true),
                    EstimatedCost = table.Column<decimal>(type: "TEXT", nullable: true),
                    ActualCost = table.Column<decimal>(type: "TEXT", nullable: true),
                    ResourcesRequired = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Milestones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Milestones_ControlImplementations_ControlImplementationId",
                        column: x => x.ControlImplementationId,
                        principalTable: "ControlImplementations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Milestones_POAMs_POAMId",
                        column: x => x.POAMId,
                        principalTable: "POAMs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "POAMAttachments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    POAMId = table.Column<int>(type: "INTEGER", nullable: false),
                    FileName = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    FileDescription = table.Column<string>(type: "TEXT", nullable: true),
                    FilePath = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    FileType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    FileSize = table.Column<long>(type: "INTEGER", nullable: false),
                    UploadedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UploadedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_POAMAttachments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_POAMAttachments_POAMs_POAMId",
                        column: x => x.POAMId,
                        principalTable: "POAMs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "POAMComments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    POAMId = table.Column<int>(type: "INTEGER", nullable: false),
                    CommentText = table.Column<string>(type: "TEXT", nullable: false),
                    CommentType = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_POAMComments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_POAMComments_POAMs_POAMId",
                        column: x => x.POAMId,
                        principalTable: "POAMs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChecklistItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ChecklistId = table.Column<int>(type: "INTEGER", nullable: false),
                    FindingId = table.Column<int>(type: "INTEGER", nullable: false),
                    Comments = table.Column<string>(type: "TEXT", nullable: true),
                    RemediationPlan = table.Column<string>(type: "TEXT", nullable: true),
                    TargetRemediationDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    AssignedTo = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    StatusOverride = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    StatusJustification = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChecklistItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChecklistItems_AssetFindings_FindingId",
                        column: x => x.FindingId,
                        principalTable: "AssetFindings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChecklistItems_Checklists_ChecklistId",
                        column: x => x.ChecklistId,
                        principalTable: "Checklists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "STPActivityLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    STPId = table.Column<int>(type: "INTEGER", nullable: false),
                    ActivityType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    RelatedData = table.Column<string>(type: "TEXT", nullable: true),
                    PerformedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_STPActivityLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_STPActivityLogs_SecurityTestPlans_STPId",
                        column: x => x.STPId,
                        principalTable: "SecurityTestPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "STPControlScopes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    STPId = table.Column<int>(type: "INTEGER", nullable: false),
                    ControlId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    ControlName = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    ControlFamily = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    TotalCCIs = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalTestCases = table.Column<int>(type: "INTEGER", nullable: false),
                    PassedTestCases = table.Column<int>(type: "INTEGER", nullable: false),
                    FailedTestCases = table.Column<int>(type: "INTEGER", nullable: false),
                    InProgressTestCases = table.Column<int>(type: "INTEGER", nullable: false),
                    NotStartedTestCases = table.Column<int>(type: "INTEGER", nullable: false),
                    NotApplicableTestCases = table.Column<int>(type: "INTEGER", nullable: false),
                    CompletionPercentage = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_STPControlScopes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_STPControlScopes_SecurityTestPlans_STPId",
                        column: x => x.STPId,
                        principalTable: "SecurityTestPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "STPTestCases",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    STPId = table.Column<int>(type: "INTEGER", nullable: false),
                    ControlId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    CCINumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    CCIDefinition = table.Column<string>(type: "TEXT", nullable: false),
                    VulnId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    RuleId = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    VulnTitle = table.Column<string>(type: "TEXT", nullable: true),
                    Severity = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    FindingId = table.Column<int>(type: "INTEGER", nullable: false),
                    TestMethod = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    TestProcedure = table.Column<string>(type: "TEXT", nullable: true),
                    ExpectedResult = table.Column<string>(type: "TEXT", nullable: true),
                    TestStatus = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    AssignedTo = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    TestDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    TestedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    ActualResult = table.Column<string>(type: "TEXT", nullable: true),
                    Notes = table.Column<string>(type: "TEXT", nullable: true),
                    RecommendedAction = table.Column<string>(type: "TEXT", nullable: true),
                    POAMCreated = table.Column<bool>(type: "INTEGER", nullable: false),
                    POAMId = table.Column<int>(type: "INTEGER", nullable: true),
                    HasEvidence = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_STPTestCases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_STPTestCases_AssetFindings_FindingId",
                        column: x => x.FindingId,
                        principalTable: "AssetFindings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_STPTestCases_POAMs_POAMId",
                        column: x => x.POAMId,
                        principalTable: "POAMs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_STPTestCases_SecurityTestPlans_STPId",
                        column: x => x.STPId,
                        principalTable: "SecurityTestPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "STPEvidences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    STPTestCaseId = table.Column<int>(type: "INTEGER", nullable: false),
                    FileName = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    FileDescription = table.Column<string>(type: "TEXT", nullable: true),
                    FilePath = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    FileType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    FileSize = table.Column<long>(type: "INTEGER", nullable: false),
                    UploadedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UploadedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_STPEvidences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_STPEvidences_STPTestCases_STPTestCaseId",
                        column: x => x.STPTestCaseId,
                        principalTable: "STPTestCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AssetFindings_AssetId",
                table: "AssetFindings",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetFindings_AssetId_VulnId_BenchmarkId",
                table: "AssetFindings",
                columns: new[] { "AssetId", "VulnId", "BenchmarkId" });

            migrationBuilder.CreateIndex(
                name: "IX_AssetFindings_BenchmarkId",
                table: "AssetFindings",
                column: "BenchmarkId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetFindings_IsRemediated",
                table: "AssetFindings",
                column: "IsRemediated");

            migrationBuilder.CreateIndex(
                name: "IX_AssetFindings_LastScanDate",
                table: "AssetFindings",
                column: "LastScanDate");

            migrationBuilder.CreateIndex(
                name: "IX_AssetFindings_Result",
                table: "AssetFindings",
                column: "Result");

            migrationBuilder.CreateIndex(
                name: "IX_AssetFindings_Severity",
                table: "AssetFindings",
                column: "Severity");

            migrationBuilder.CreateIndex(
                name: "IX_AssetFindings_VulnId",
                table: "AssetFindings",
                column: "VulnId");

            migrationBuilder.CreateIndex(
                name: "IX_Assets_AssetTag",
                table: "Assets",
                column: "AssetTag");

            migrationBuilder.CreateIndex(
                name: "IX_Assets_Name",
                table: "Assets",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Assets_SiteId",
                table: "Assets",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_Assets_Status",
                table: "Assets",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Assets_Type",
                table: "Assets",
                column: "Type");

            migrationBuilder.CreateIndex(
                name: "IX_AssetScans_AssetId",
                table: "AssetScans",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetScans_BenchmarkId",
                table: "AssetScans",
                column: "BenchmarkId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetScans_ImportDate",
                table: "AssetScans",
                column: "ImportDate");

            migrationBuilder.CreateIndex(
                name: "IX_AssetScans_ScanStartTime",
                table: "AssetScans",
                column: "ScanStartTime");

            migrationBuilder.CreateIndex(
                name: "IX_AssetScans_STIGId",
                table: "AssetScans",
                column: "STIGId");

            migrationBuilder.CreateIndex(
                name: "IX_Benchmarks_BenchmarkDate",
                table: "Benchmarks",
                column: "BenchmarkDate");

            migrationBuilder.CreateIndex(
                name: "IX_Benchmarks_BenchmarkId",
                table: "Benchmarks",
                column: "BenchmarkId");

            migrationBuilder.CreateIndex(
                name: "IX_Benchmarks_BenchmarkId_Version",
                table: "Benchmarks",
                columns: new[] { "BenchmarkId", "Version" });

            migrationBuilder.CreateIndex(
                name: "IX_Benchmarks_IsCurrentVersion",
                table: "Benchmarks",
                column: "IsCurrentVersion");

            migrationBuilder.CreateIndex(
                name: "IX_Benchmarks_PreviousVersionId",
                table: "Benchmarks",
                column: "PreviousVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_Benchmarks_Version",
                table: "Benchmarks",
                column: "Version");

            migrationBuilder.CreateIndex(
                name: "IX_CCIAssessments_CCINumber",
                table: "CCIAssessments",
                column: "CCINumber");

            migrationBuilder.CreateIndex(
                name: "IX_CCIAssessments_CCINumber_SiteId",
                table: "CCIAssessments",
                columns: new[] { "CCINumber", "SiteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CCIAssessments_ControlId",
                table: "CCIAssessments",
                column: "ControlId");

            migrationBuilder.CreateIndex(
                name: "IX_CCIAssessments_SiteId",
                table: "CCIAssessments",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_CCIAssessments_Status",
                table: "CCIAssessments",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CCIControls_CCIListVersion",
                table: "CCIControls",
                column: "CCIListVersion");

            migrationBuilder.CreateIndex(
                name: "IX_CCIControls_CCINumber",
                table: "CCIControls",
                column: "CCINumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CCIControls_ImportDate",
                table: "CCIControls",
                column: "ImportDate");

            migrationBuilder.CreateIndex(
                name: "IX_CCIControls_Status",
                table: "CCIControls",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CCIControls_Type",
                table: "CCIControls",
                column: "Type");

            migrationBuilder.CreateIndex(
                name: "IX_CCIReferences_CCIControlId",
                table: "CCIReferences",
                column: "CCIControlId");

            migrationBuilder.CreateIndex(
                name: "IX_CCIReferences_ControlFamily",
                table: "CCIReferences",
                column: "ControlFamily");

            migrationBuilder.CreateIndex(
                name: "IX_CCIReferences_ControlNumber",
                table: "CCIReferences",
                column: "ControlNumber");

            migrationBuilder.CreateIndex(
                name: "IX_CCIReferences_Creator",
                table: "CCIReferences",
                column: "Creator");

            migrationBuilder.CreateIndex(
                name: "IX_CCIReferences_Title",
                table: "CCIReferences",
                column: "Title");

            migrationBuilder.CreateIndex(
                name: "IX_CCIReferences_Version",
                table: "CCIReferences",
                column: "Version");

            migrationBuilder.CreateIndex(
                name: "IX_ChecklistItems_ChecklistId",
                table: "ChecklistItems",
                column: "ChecklistId");

            migrationBuilder.CreateIndex(
                name: "IX_ChecklistItems_ChecklistId_FindingId",
                table: "ChecklistItems",
                columns: new[] { "ChecklistId", "FindingId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChecklistItems_FindingId",
                table: "ChecklistItems",
                column: "FindingId");

            migrationBuilder.CreateIndex(
                name: "IX_Checklists_AssetId",
                table: "Checklists",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "IX_Checklists_BenchmarkId",
                table: "Checklists",
                column: "BenchmarkId");

            migrationBuilder.CreateIndex(
                name: "IX_Checklists_CreatedDate",
                table: "Checklists",
                column: "CreatedDate");

            migrationBuilder.CreateIndex(
                name: "IX_Checklists_Status",
                table: "Checklists",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ControlEvidence_ControlImplementationId",
                table: "ControlEvidence",
                column: "ControlImplementationId");

            migrationBuilder.CreateIndex(
                name: "IX_ControlEvidence_EvidenceType",
                table: "ControlEvidence",
                column: "EvidenceType");

            migrationBuilder.CreateIndex(
                name: "IX_ControlImplementations_ComplianceStatus",
                table: "ControlImplementations",
                column: "ComplianceStatus");

            migrationBuilder.CreateIndex(
                name: "IX_ControlImplementations_ControlId",
                table: "ControlImplementations",
                column: "ControlId");

            migrationBuilder.CreateIndex(
                name: "IX_ControlImplementations_ControlId_SiteId",
                table: "ControlImplementations",
                columns: new[] { "ControlId", "SiteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ControlImplementations_ImplementationStatus",
                table: "ControlImplementations",
                column: "ImplementationStatus");

            migrationBuilder.CreateIndex(
                name: "IX_ControlImplementations_SiteId",
                table: "ControlImplementations",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_ControlStatuses_ControlId",
                table: "ControlStatuses",
                column: "ControlId");

            migrationBuilder.CreateIndex(
                name: "IX_ControlStatuses_ControlId_SiteId",
                table: "ControlStatuses",
                columns: new[] { "ControlId", "SiteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ControlStatuses_SiteId",
                table: "ControlStatuses",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_ControlStatuses_Status",
                table: "ControlStatuses",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Milestones_AssignedTo",
                table: "Milestones",
                column: "AssignedTo");

            migrationBuilder.CreateIndex(
                name: "IX_Milestones_ControlImplementationId",
                table: "Milestones",
                column: "ControlImplementationId");

            migrationBuilder.CreateIndex(
                name: "IX_Milestones_POAMId",
                table: "Milestones",
                column: "POAMId");

            migrationBuilder.CreateIndex(
                name: "IX_Milestones_ScheduledCompletionDate",
                table: "Milestones",
                column: "ScheduledCompletionDate");

            migrationBuilder.CreateIndex(
                name: "IX_Milestones_Status",
                table: "Milestones",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_POAMAttachments_FileType",
                table: "POAMAttachments",
                column: "FileType");

            migrationBuilder.CreateIndex(
                name: "IX_POAMAttachments_POAMId",
                table: "POAMAttachments",
                column: "POAMId");

            migrationBuilder.CreateIndex(
                name: "IX_POAMComments_CreatedDate",
                table: "POAMComments",
                column: "CreatedDate");

            migrationBuilder.CreateIndex(
                name: "IX_POAMComments_POAMId",
                table: "POAMComments",
                column: "POAMId");

            migrationBuilder.CreateIndex(
                name: "IX_POAMs_AssignedTo",
                table: "POAMs",
                column: "AssignedTo");

            migrationBuilder.CreateIndex(
                name: "IX_POAMs_ControlId",
                table: "POAMs",
                column: "ControlId");

            migrationBuilder.CreateIndex(
                name: "IX_POAMs_POAMNumber",
                table: "POAMs",
                column: "POAMNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_POAMs_RiskLevel",
                table: "POAMs",
                column: "RiskLevel");

            migrationBuilder.CreateIndex(
                name: "IX_POAMs_ScheduledCompletionDate",
                table: "POAMs",
                column: "ScheduledCompletionDate");

            migrationBuilder.CreateIndex(
                name: "IX_POAMs_SiteId",
                table: "POAMs",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_POAMs_Status",
                table: "POAMs",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_PPSMEntries_AssetId",
                table: "PPSMEntries",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "IX_PPSMEntries_IsApproved",
                table: "PPSMEntries",
                column: "IsApproved");

            migrationBuilder.CreateIndex(
                name: "IX_PPSMEntries_PortNumber",
                table: "PPSMEntries",
                column: "PortNumber");

            migrationBuilder.CreateIndex(
                name: "IX_PPSMEntries_Protocol",
                table: "PPSMEntries",
                column: "Protocol");

            migrationBuilder.CreateIndex(
                name: "IX_PPSMEntries_RiskLevel",
                table: "PPSMEntries",
                column: "RiskLevel");

            migrationBuilder.CreateIndex(
                name: "IX_PPSMEntries_Status",
                table: "PPSMEntries",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ScanImportHistory_AssetId",
                table: "ScanImportHistory",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "IX_ScanImportHistory_BenchmarkId",
                table: "ScanImportHistory",
                column: "BenchmarkId");

            migrationBuilder.CreateIndex(
                name: "IX_ScanImportHistory_ImportDate",
                table: "ScanImportHistory",
                column: "ImportDate");

            migrationBuilder.CreateIndex(
                name: "IX_ScanImportHistory_ScanStartTime",
                table: "ScanImportHistory",
                column: "ScanStartTime");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityTestPlans_AssetId",
                table: "SecurityTestPlans",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityTestPlans_SiteId",
                table: "SecurityTestPlans",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityTestPlans_Status",
                table: "SecurityTestPlans",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityTestPlans_STPNumber",
                table: "SecurityTestPlans",
                column: "STPNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SecurityTestPlans_TestingPeriodEnd",
                table: "SecurityTestPlans",
                column: "TestingPeriodEnd");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityTestPlans_TestingPeriodStart",
                table: "SecurityTestPlans",
                column: "TestingPeriodStart");

            migrationBuilder.CreateIndex(
                name: "IX_Sites_Name",
                table: "Sites",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_SoftwareInstallations_AssetId",
                table: "SoftwareInstallations",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "IX_SoftwareInstallations_Category",
                table: "SoftwareInstallations",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_SoftwareInstallations_ComplianceStatus",
                table: "SoftwareInstallations",
                column: "ComplianceStatus");

            migrationBuilder.CreateIndex(
                name: "IX_SoftwareInstallations_IsApproved",
                table: "SoftwareInstallations",
                column: "IsApproved");

            migrationBuilder.CreateIndex(
                name: "IX_SoftwareInstallations_LicenseExpiration",
                table: "SoftwareInstallations",
                column: "LicenseExpiration");

            migrationBuilder.CreateIndex(
                name: "IX_SoftwareInstallations_Name",
                table: "SoftwareInstallations",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_SoftwareInstallations_SecurityStatus",
                table: "SoftwareInstallations",
                column: "SecurityStatus");

            migrationBuilder.CreateIndex(
                name: "IX_SoftwareInstallations_SupportEndDate",
                table: "SoftwareInstallations",
                column: "SupportEndDate");

            migrationBuilder.CreateIndex(
                name: "IX_SoftwareInstallations_Vendor",
                table: "SoftwareInstallations",
                column: "Vendor");

            migrationBuilder.CreateIndex(
                name: "IX_STIGLibrary_BenchmarkId",
                table: "STIGLibrary",
                column: "BenchmarkId");

            migrationBuilder.CreateIndex(
                name: "IX_STIGLibrary_CAT",
                table: "STIGLibrary",
                column: "CAT");

            migrationBuilder.CreateIndex(
                name: "IX_STIGLibrary_ComplianceStatus",
                table: "STIGLibrary",
                column: "ComplianceStatus");

            migrationBuilder.CreateIndex(
                name: "IX_STIGLibrary_GroupId",
                table: "STIGLibrary",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "IX_STIGLibrary_ImportDate",
                table: "STIGLibrary",
                column: "ImportDate");

            migrationBuilder.CreateIndex(
                name: "IX_STIGLibrary_IsApplicable",
                table: "STIGLibrary",
                column: "IsApplicable");

            migrationBuilder.CreateIndex(
                name: "IX_STIGLibrary_IsImplemented",
                table: "STIGLibrary",
                column: "IsImplemented");

            migrationBuilder.CreateIndex(
                name: "IX_STIGLibrary_RuleId",
                table: "STIGLibrary",
                column: "RuleId");

            migrationBuilder.CreateIndex(
                name: "IX_STIGLibrary_RuleVersion",
                table: "STIGLibrary",
                column: "RuleVersion");

            migrationBuilder.CreateIndex(
                name: "IX_STIGLibrary_Severity",
                table: "STIGLibrary",
                column: "Severity");

            migrationBuilder.CreateIndex(
                name: "IX_STIGLibrary_SourceFileName",
                table: "STIGLibrary",
                column: "SourceFileName");

            migrationBuilder.CreateIndex(
                name: "IX_STIGLibrary_SRGTitle",
                table: "STIGLibrary",
                column: "SRGTitle");

            migrationBuilder.CreateIndex(
                name: "IX_STIGLibrary_VulnId",
                table: "STIGLibrary",
                column: "VulnId");

            migrationBuilder.CreateIndex(
                name: "IX_STPActivityLogs_ActivityType",
                table: "STPActivityLogs",
                column: "ActivityType");

            migrationBuilder.CreateIndex(
                name: "IX_STPActivityLogs_STPId",
                table: "STPActivityLogs",
                column: "STPId");

            migrationBuilder.CreateIndex(
                name: "IX_STPActivityLogs_Timestamp",
                table: "STPActivityLogs",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_STPControlScopes_ControlId",
                table: "STPControlScopes",
                column: "ControlId");

            migrationBuilder.CreateIndex(
                name: "IX_STPControlScopes_STPId",
                table: "STPControlScopes",
                column: "STPId");

            migrationBuilder.CreateIndex(
                name: "IX_STPControlScopes_STPId_ControlId",
                table: "STPControlScopes",
                columns: new[] { "STPId", "ControlId" });

            migrationBuilder.CreateIndex(
                name: "IX_STPEvidences_FileType",
                table: "STPEvidences",
                column: "FileType");

            migrationBuilder.CreateIndex(
                name: "IX_STPEvidences_STPTestCaseId",
                table: "STPEvidences",
                column: "STPTestCaseId");

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCases_AssignedTo",
                table: "STPTestCases",
                column: "AssignedTo");

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCases_CCINumber",
                table: "STPTestCases",
                column: "CCINumber");

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCases_ControlId",
                table: "STPTestCases",
                column: "ControlId");

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCases_FindingId",
                table: "STPTestCases",
                column: "FindingId");

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCases_POAMId",
                table: "STPTestCases",
                column: "POAMId");

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCases_STPId",
                table: "STPTestCases",
                column: "STPId");

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCases_STPId_ControlId",
                table: "STPTestCases",
                columns: new[] { "STPId", "ControlId" });

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCases_STPId_TestStatus",
                table: "STPTestCases",
                columns: new[] { "STPId", "TestStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCases_STPId_VulnId",
                table: "STPTestCases",
                columns: new[] { "STPId", "VulnId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCases_TestStatus",
                table: "STPTestCases",
                column: "TestStatus");

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCases_VulnId",
                table: "STPTestCases",
                column: "VulnId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "AssetScans");

            migrationBuilder.DropTable(
                name: "Benchmarks");

            migrationBuilder.DropTable(
                name: "CCIAssessments");

            migrationBuilder.DropTable(
                name: "CCIReferences");

            migrationBuilder.DropTable(
                name: "ChecklistItems");

            migrationBuilder.DropTable(
                name: "ControlEvidence");

            migrationBuilder.DropTable(
                name: "ControlStatuses");

            migrationBuilder.DropTable(
                name: "Milestones");

            migrationBuilder.DropTable(
                name: "POAMAttachments");

            migrationBuilder.DropTable(
                name: "POAMComments");

            migrationBuilder.DropTable(
                name: "PPSMEntries");

            migrationBuilder.DropTable(
                name: "ScanImportHistory");

            migrationBuilder.DropTable(
                name: "SoftwareInstallations");

            migrationBuilder.DropTable(
                name: "STIGLibrary");

            migrationBuilder.DropTable(
                name: "STPActivityLogs");

            migrationBuilder.DropTable(
                name: "STPControlScopes");

            migrationBuilder.DropTable(
                name: "STPEvidences");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "CCIControls");

            migrationBuilder.DropTable(
                name: "Checklists");

            migrationBuilder.DropTable(
                name: "ControlImplementations");

            migrationBuilder.DropTable(
                name: "STPTestCases");

            migrationBuilder.DropTable(
                name: "AssetFindings");

            migrationBuilder.DropTable(
                name: "POAMs");

            migrationBuilder.DropTable(
                name: "SecurityTestPlans");

            migrationBuilder.DropTable(
                name: "Assets");

            migrationBuilder.DropTable(
                name: "Sites");
        }
    }
}
