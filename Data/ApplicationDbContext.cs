using System.Linq;
using Compliance_Tracker.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Compliance_Tracker.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    private readonly bool _isSqlite;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
        // Detect SQLite at construction time when options are available
        _isSqlite = options.Extensions.Any(e =>
            e.GetType().Name.Contains("Sqlite", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// SQLite stores DateTime as TEXT. This converter ensures proper parsing
    /// even when dates are stored in various string formats.
    /// </summary>
    private static readonly ValueConverter<DateTime, string> SqliteDateTimeConverter =
        new ValueConverter<DateTime, string>(
            v => v.ToString("yyyy-MM-dd HH:mm:ss.fff"),
            v => ParseDateTime(v));

    private static readonly ValueConverter<DateTime?, string?> SqliteNullableDateTimeConverter =
        new ValueConverter<DateTime?, string?>(
            v => v.HasValue ? v.Value.ToString("yyyy-MM-dd HH:mm:ss.fff") : null,
            v => string.IsNullOrEmpty(v) ? null : ParseDateTimeNullable(v));

    private static DateTime ParseDateTime(string value)
    {
        if (string.IsNullOrEmpty(value))
            return DateTime.UtcNow;

        // Try parsing various formats
        if (DateTime.TryParse(value, out var result))
            return result;

        // Try parsing ISO 8601 format explicitly
        if (DateTime.TryParseExact(value, "yyyy-MM-dd HH:mm:ss.fff",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out result))
            return result;

        // Fallback to current time if parsing fails
        return DateTime.UtcNow;
    }

    private static DateTime? ParseDateTimeNullable(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return null;

        if (DateTime.TryParse(value, out var result))
            return result;

        if (DateTime.TryParseExact(value, "yyyy-MM-dd HH:mm:ss.fff",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out result))
            return result;

        return null;
    }

    public DbSet<Site> Sites { get; set; }
    public DbSet<Asset> Assets { get; set; }
    public DbSet<PPSM> PPSMEntries { get; set; }
    public DbSet<Software> SoftwareInstallations { get; set; }
    public DbSet<SoftwareBaseline> SoftwareBaselines { get; set; }
    public DbSet<AssetSoftwareBaseline> AssetSoftwareBaselines { get; set; }
    public DbSet<STIGLibrary> STIGLibrary { get; set; }
    public DbSet<CCIControl> CCIControls { get; set; }
    public DbSet<CCIReference> CCIReferences { get; set; }
    public DbSet<AssetScan> AssetScans { get; set; }
    public DbSet<AssetFinding> AssetFindings { get; set; }
    public DbSet<ScanImportHistory> ScanImportHistory { get; set; }
    public DbSet<Checklist> Checklists { get; set; }
    public DbSet<ChecklistItemEntity> ChecklistItems { get; set; }
    public DbSet<ControlImplementation> ControlImplementations { get; set; }
    public DbSet<ControlEvidence> ControlEvidence { get; set; }
    public DbSet<CCIAssessment> CCIAssessments { get; set; }
    public DbSet<ControlStatus> ControlStatuses { get; set; }
    public DbSet<POAM> POAMs { get; set; }
    public DbSet<POAMComment> POAMComments { get; set; }
    public DbSet<POAMAttachment> POAMAttachments { get; set; }
    public DbSet<POAMVulnerability> POAMVulnerabilities { get; set; }
    public DbSet<Milestone> Milestones { get; set; }
    public DbSet<Benchmark> Benchmarks { get; set; }
    public DbSet<SecurityTestPlan> SecurityTestPlans { get; set; }
    public DbSet<STPControlScope> STPControlScopes { get; set; }
    public DbSet<STPTestCase> STPTestCases { get; set; }
    public DbSet<STPEvidence> STPEvidences { get; set; }
    public DbSet<STPActivityLog> STPActivityLogs { get; set; }
    public DbSet<Team> Teams { get; set; }
    public DbSet<UserTeamMembership> UserTeamMemberships { get; set; }
    public DbSet<WorkItem> WorkItems { get; set; }
    public DbSet<WorkItemComment> WorkItemComments { get; set; }
    public DbSet<WorkItemAttachment> WorkItemAttachments { get; set; }
    public DbSet<TeamChannel> TeamChannels { get; set; }
    public DbSet<TeamMessage> TeamMessages { get; set; }

    // Password Policy (STIG IA-5(1) compliance)
    public DbSet<PasswordHistory> PasswordHistories { get; set; }

    // Application Version Tracking
    public DbSet<ApplicationVersion> ApplicationVersions { get; set; }

    // Audit Center - NIST AU Family Compliance
    public DbSet<AuditEvent> AuditEvents { get; set; }

    // Evidence Locker - Secure file storage
    public DbSet<EvidenceFile> EvidenceFiles { get; set; }
    public DbSet<POAMEvidence> POAMEvidences { get; set; }
    public DbSet<STPTestCaseEvidence> STPTestCaseEvidences { get; set; }

    // Document Center - Structured document management
    public DbSet<Document> Documents { get; set; }
    public DbSet<DocumentFolder> DocumentFolders { get; set; }
    public DbSet<DocumentPermission> DocumentPermissions { get; set; }
    public DbSet<DocumentReview> DocumentReviews { get; set; }
    public DbSet<DocumentComment> DocumentComments { get; set; }

    // Calendar - Unified calendar system for compliance activities
    public DbSet<CalendarEvent> CalendarEvents { get; set; }

    // Continuous Monitoring - NIST 800-53 CA-7 Compliance
    public DbSet<ConMonStrategy> ConMonStrategies { get; set; }
    public DbSet<ConMonRequirement> ConMonRequirements { get; set; }
    public DbSet<ConMonActivity> ConMonActivities { get; set; }

    // Report Center - Automated reporting and analytics
    public DbSet<Report> Reports { get; set; }
    public DbSet<GeneratedReport> GeneratedReports { get; set; }

    // Knowledge Base - Team-based wiki and knowledge management
    public DbSet<KnowledgeArticle> KnowledgeArticles { get; set; }
    public DbSet<KnowledgeCategory> KnowledgeCategories { get; set; }
    public DbSet<ArticleVersion> ArticleVersions { get; set; }
    public DbSet<ArticlePermission> ArticlePermissions { get; set; }
    public DbSet<ArticleComment> ArticleComments { get; set; }
    public DbSet<ArticleLink> ArticleLinks { get; set; }
    public DbSet<ArticleTemplate> ArticleTemplates { get; set; }

    // Banner System - Data Classification and Warning Banners
    public DbSet<SystemSetting> SystemSettings { get; set; }
    public DbSet<WarningBanner> WarningBanners { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Customize the ASP.NET Identity model and override the defaults if needed
        // For example, you can rename the ASP.NET Identity table names and more

        // Apply SQLite DateTime converters to prevent InvalidCastException when reading dates
        // SQLite stores dates as TEXT, and this ensures proper parsing of various formats
        if (_isSqlite)
        {
            foreach (var entityType in builder.Model.GetEntityTypes())
            {
                var dateTimeProperties = entityType.ClrType.GetProperties()
                    .Where(p => p.PropertyType == typeof(DateTime) || p.PropertyType == typeof(DateTime?));

                foreach (var property in dateTimeProperties)
                {
                    if (property.PropertyType == typeof(DateTime))
                    {
                        builder.Entity(entityType.ClrType)
                            .Property(property.Name)
                            .HasConversion(SqliteDateTimeConverter);
                    }
                    else if (property.PropertyType == typeof(DateTime?))
                    {
                        builder.Entity(entityType.ClrType)
                            .Property(property.Name)
                            .HasConversion(SqliteNullableDateTimeConverter);
                    }
                }
            }
        }

        // Configure Site entity
        builder.Entity<Site>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Location).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.CreatedBy).HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);
            entity.HasIndex(e => e.Name);

            // Configure one-to-many relationship with Assets
            entity.HasMany(e => e.Assets)
                .WithOne(e => e.Site)
                .HasForeignKey(e => e.SiteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure Asset entity
        builder.Entity<Asset>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Type).IsRequired();
            entity.Property(e => e.DeviceCategory).HasMaxLength(100);
            entity.Property(e => e.OperatingSystem).HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IPAddresses).HasMaxLength(500);
            entity.Property(e => e.MACAddress).HasMaxLength(17);
            entity.Property(e => e.Hostname).HasMaxLength(100);
            entity.Property(e => e.SerialNumber).HasMaxLength(100);
            entity.Property(e => e.AssetTag).HasMaxLength(50);
            entity.Property(e => e.Manufacturer).HasMaxLength(100);
            entity.Property(e => e.Model).HasMaxLength(100);
            entity.Property(e => e.CreatedBy).HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes for common queries
            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.SiteId);
            entity.HasIndex(e => e.Type);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.AssetTag);

            // Configure one-to-many relationship with PPSM
            entity.HasMany(e => e.PPSMEntries)
                .WithOne(e => e.Asset)
                .HasForeignKey(e => e.AssetId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure one-to-many relationship with Software
            entity.HasMany(e => e.SoftwareInstallations)
                .WithOne(e => e.Asset)
                .HasForeignKey(e => e.AssetId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure PPSM entity
        builder.Entity<PPSM>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Protocol).IsRequired().HasMaxLength(10);
            entity.Property(e => e.ServiceName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.ServiceDescription).HasMaxLength(1000);
            entity.Property(e => e.ApprovedBy).HasMaxLength(256);
            entity.Property(e => e.Justification).HasMaxLength(2000);
            entity.Property(e => e.Source).HasMaxLength(500);
            entity.Property(e => e.Destination).HasMaxLength(500);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.CreatedBy).HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes for common queries
            entity.HasIndex(e => e.AssetId);
            entity.HasIndex(e => e.PortNumber);
            entity.HasIndex(e => e.Protocol);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.IsApproved);
            entity.HasIndex(e => e.RiskLevel);
        });

        // Configure Software entity
        builder.Entity<Software>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Vendor).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Version).IsRequired().HasMaxLength(100);
            entity.Property(e => e.BuildNumber).HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.InstallationPath).HasMaxLength(500);
            entity.Property(e => e.LicenseKey).HasMaxLength(500);
            entity.Property(e => e.PurchaseOrderNumber).HasMaxLength(100);
            entity.Property(e => e.LatestVersion).HasMaxLength(100);
            entity.Property(e => e.VulnerabilityDetails).HasMaxLength(2000);
            entity.Property(e => e.CVEReferences).HasMaxLength(1000);
            entity.Property(e => e.SupportContact).HasMaxLength(200);
            entity.Property(e => e.SupportPhone).HasMaxLength(100);
            entity.Property(e => e.SupportEmail).HasMaxLength(200);
            entity.Property(e => e.SupportWebsite).HasMaxLength(500);
            entity.Property(e => e.SHA256Hash).HasMaxLength(128);
            entity.Property(e => e.MD5Hash).HasMaxLength(64);
            entity.Property(e => e.DigitalSignatureIssuer).HasMaxLength(500);
            entity.Property(e => e.ConfigurationManagementID).HasMaxLength(100);
            entity.Property(e => e.ApprovedBy).HasMaxLength(256);
            entity.Property(e => e.ApprovalJustification).HasMaxLength(2000);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.DocumentationURL).HasMaxLength(500);
            entity.Property(e => e.CreatedBy).HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes for common queries
            entity.HasIndex(e => e.AssetId);
            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.Vendor);
            entity.HasIndex(e => e.Category);
            entity.HasIndex(e => e.SecurityStatus);
            entity.HasIndex(e => e.ComplianceStatus);
            entity.HasIndex(e => e.IsApproved);
            entity.HasIndex(e => e.LicenseExpiration);
            entity.HasIndex(e => e.SupportEndDate);

            // Use provider-appropriate column type for monetary values
            // SQLite: REAL, SQL Server: DECIMAL(18,2)
            if (Database.IsSqlServer())
            {
                entity.Property(e => e.LicenseCost).HasColumnType("DECIMAL(18,2)");
            }
            else
            {
                entity.Property(e => e.LicenseCost).HasColumnType("REAL");
            }
        });

        // Configure STIGLibrary entity
        builder.Entity<STIGLibrary>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.BenchmarkId).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Version).HasMaxLength(50);
            entity.Property(e => e.Release).HasMaxLength(100);
            entity.Property(e => e.Status).HasMaxLength(50);
            entity.Property(e => e.VulnId).IsRequired().HasMaxLength(50);
            entity.Property(e => e.RuleId).IsRequired().HasMaxLength(100);
            entity.Property(e => e.GroupId).HasMaxLength(50);
            entity.Property(e => e.RuleVersion).HasMaxLength(50);
            entity.Property(e => e.SRGTitle).HasMaxLength(100);
            entity.Property(e => e.Severity).IsRequired().HasMaxLength(20);
            entity.Property(e => e.CAT).HasMaxLength(50);
            entity.Property(e => e.FixId).HasMaxLength(100);
            entity.Property(e => e.CheckId).HasMaxLength(100);
            entity.Property(e => e.CheckContentRef).HasMaxLength(200);
            entity.Property(e => e.CCIReferences).HasMaxLength(500);
            entity.Property(e => e.LegacyIds).HasMaxLength(500);
            entity.Property(e => e.DCPublisher).HasMaxLength(200);
            entity.Property(e => e.DCSource).HasMaxLength(200);
            entity.Property(e => e.DCType).HasMaxLength(200);
            entity.Property(e => e.DCSubject).HasMaxLength(200);
            entity.Property(e => e.DCIdentifier).HasMaxLength(100);
            entity.Property(e => e.ComplianceStatus).HasMaxLength(500);
            entity.Property(e => e.ImplementationNotes).HasMaxLength(1000);
            entity.Property(e => e.SourceFileName).HasMaxLength(500);
            entity.Property(e => e.ImportedBy).HasMaxLength(100);
            entity.Property(e => e.CreatedBy).HasMaxLength(100);
            entity.Property(e => e.ModifiedBy).HasMaxLength(100);

            // Indexes for common queries and searches
            entity.HasIndex(e => e.BenchmarkId);
            entity.HasIndex(e => e.VulnId);
            entity.HasIndex(e => e.RuleId);
            entity.HasIndex(e => e.GroupId);
            entity.HasIndex(e => e.RuleVersion);
            entity.HasIndex(e => e.SRGTitle);
            entity.HasIndex(e => e.Severity);
            entity.HasIndex(e => e.CAT);
            entity.HasIndex(e => e.IsApplicable);
            entity.HasIndex(e => e.IsImplemented);
            entity.HasIndex(e => e.ComplianceStatus);
            entity.HasIndex(e => e.SourceFileName);
            entity.HasIndex(e => e.ImportDate);
        });

        // Configure CCIControl entity
        builder.Entity<CCIControl>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CCINumber).IsRequired().HasMaxLength(20);
            entity.Property(e => e.Definition).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(20);
            entity.Property(e => e.Contributor).HasMaxLength(100);
            entity.Property(e => e.Type).HasMaxLength(50);
            entity.Property(e => e.CCIListVersion).HasMaxLength(50);
            entity.Property(e => e.ImportedBy).HasMaxLength(100);
            entity.Property(e => e.SourceFileName).HasMaxLength(500);
            entity.Property(e => e.CreatedBy).HasMaxLength(100);
            entity.Property(e => e.ModifiedBy).HasMaxLength(100);

            // Indexes for queries
            entity.HasIndex(e => e.CCINumber).IsUnique();
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.Type);
            entity.HasIndex(e => e.CCIListVersion);
            entity.HasIndex(e => e.ImportDate);

            // Configure one-to-many relationship with CCIReferences
            entity.HasMany(e => e.References)
                .WithOne(e => e.CCIControl)
                .HasForeignKey(e => e.CCIControlId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure CCIReference entity
        builder.Entity<CCIReference>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Creator).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Version).HasMaxLength(50);
            entity.Property(e => e.Location).HasMaxLength(500);
            entity.Property(e => e.Index).IsRequired().HasMaxLength(200);
            entity.Property(e => e.ControlFamily).HasMaxLength(50);
            entity.Property(e => e.ControlNumber).HasMaxLength(50);
            entity.Property(e => e.ControlEnhancement).HasMaxLength(50);
            entity.Property(e => e.ControlPart).HasMaxLength(200);

            // Indexes for NIST control queries
            entity.HasIndex(e => e.CCIControlId);
            entity.HasIndex(e => e.Creator);
            entity.HasIndex(e => e.Title);
            entity.HasIndex(e => e.Version);
            entity.HasIndex(e => e.ControlFamily);
            entity.HasIndex(e => e.ControlNumber);
        });

        // Configure AssetScan entity
        builder.Entity<AssetScan>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AssetId).IsRequired();
            entity.Property(e => e.BenchmarkId).IsRequired().HasMaxLength(255);
            entity.Property(e => e.SourceFileName).IsRequired().HasMaxLength(500);

            // Indexes for asset scan queries
            entity.HasIndex(e => e.AssetId);
            entity.HasIndex(e => e.BenchmarkId);
            entity.HasIndex(e => e.ScanStartTime);
            entity.HasIndex(e => e.ImportDate);
            entity.HasIndex(e => e.STIGId);

            // Configure relationship with Asset
            entity.HasOne(e => e.Asset)
                .WithMany()
                .HasForeignKey(e => e.AssetId)
                .OnDelete(DeleteBehavior.Restrict); // Don't cascade delete scans when asset is deleted
        });

        // Configure AssetFinding entity
        builder.Entity<AssetFinding>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AssetId).IsRequired();
            entity.Property(e => e.RuleId).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Result).IsRequired().HasMaxLength(50);

            // Indexes for finding queries
            entity.HasIndex(e => e.AssetId);
            entity.HasIndex(e => e.VulnId);
            entity.HasIndex(e => e.BenchmarkId);
            entity.HasIndex(e => e.Result);
            entity.HasIndex(e => e.Severity);
            entity.HasIndex(e => e.IsRemediated);
            entity.HasIndex(e => e.LastScanDate);

            // Configure relationship with Asset
            entity.HasOne(e => e.Asset)
                .WithMany()
                .HasForeignKey(e => e.AssetId)
                .OnDelete(DeleteBehavior.Restrict); // Don't cascade delete findings when asset is deleted

            // Composite UNIQUE index: One finding per Asset + VulnId + BenchmarkId
            // This prevents duplicate findings from quarterly imports
            entity.HasIndex(e => new { e.AssetId, e.VulnId, e.BenchmarkId })
                .IsUnique()
                .HasFilter("[VulnId] IS NOT NULL"); // Only enforce uniqueness when VulnId is set
        });

        // Configure ScanImportHistory entity
        builder.Entity<ScanImportHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AssetId).IsRequired();
            entity.Property(e => e.BenchmarkId).IsRequired().HasMaxLength(255);
            entity.Property(e => e.SourceFileName).IsRequired().HasMaxLength(500);
            entity.Property(e => e.ScanStartTime).IsRequired();

            // Indexes for import history queries
            entity.HasIndex(e => e.AssetId);
            entity.HasIndex(e => e.BenchmarkId);
            entity.HasIndex(e => e.ImportDate);
            entity.HasIndex(e => e.ScanStartTime);

            // Configure relationship with Asset
            entity.HasOne(e => e.Asset)
                .WithMany()
                .HasForeignKey(e => e.AssetId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure Checklist entity
        builder.Entity<Checklist>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.AssetId).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(50);

            // Indexes
            entity.HasIndex(e => e.AssetId);
            entity.HasIndex(e => e.BenchmarkId);
            entity.HasIndex(e => e.CreatedDate);
            entity.HasIndex(e => e.Status);

            // Configure relationship with Asset
            entity.HasOne(e => e.Asset)
                .WithMany()
                .HasForeignKey(e => e.AssetId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure relationship with ChecklistItems
            entity.HasMany(c => c.Items)
                .WithOne(i => i.Checklist)
                .HasForeignKey(i => i.ChecklistId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure ChecklistItemEntity entity
        builder.Entity<ChecklistItemEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ChecklistId).IsRequired();
            entity.Property(e => e.FindingId).IsRequired();

            // Indexes
            entity.HasIndex(e => e.ChecklistId);
            entity.HasIndex(e => e.FindingId);
            entity.HasIndex(e => new { e.ChecklistId, e.FindingId }).IsUnique();

            // Configure relationship with Finding
            entity.HasOne(e => e.Finding)
                .WithMany()
                .HasForeignKey(e => e.FindingId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure ControlImplementation entity
        builder.Entity<ControlImplementation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ControlId).IsRequired().HasMaxLength(50);
            entity.Property(e => e.SiteId).IsRequired();
            entity.Property(e => e.ImplementationStatus).HasMaxLength(50);
            entity.Property(e => e.ComplianceStatus).HasMaxLength(50);
            entity.Property(e => e.CreatedBy).HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.ControlId);
            entity.HasIndex(e => e.SiteId);
            entity.HasIndex(e => new { e.ControlId, e.SiteId }).IsUnique();
            entity.HasIndex(e => e.ImplementationStatus);
            entity.HasIndex(e => e.ComplianceStatus);

            // Configure relationship with Site
            entity.HasOne(e => e.Site)
                .WithMany()
                .HasForeignKey(e => e.SiteId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure relationship with Evidence
            entity.HasMany(e => e.Evidence)
                .WithOne(e => e.ControlImplementation)
                .HasForeignKey(e => e.ControlImplementationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure ControlEvidence entity
        builder.Entity<ControlEvidence>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.EvidenceType).HasMaxLength(50);
            entity.Property(e => e.CreatedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.ControlImplementationId);
            entity.HasIndex(e => e.EvidenceType);
        });

        // Configure CCIAssessment entity
        builder.Entity<CCIAssessment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CCINumber).IsRequired().HasMaxLength(20);
            entity.Property(e => e.ControlId).IsRequired().HasMaxLength(50);
            entity.Property(e => e.SiteId).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(50);
            entity.Property(e => e.CreatedBy).HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.CCINumber);
            entity.HasIndex(e => e.ControlId);
            entity.HasIndex(e => e.SiteId);
            entity.HasIndex(e => new { e.CCINumber, e.SiteId }).IsUnique();
            entity.HasIndex(e => e.Status);

            // Configure relationship with Site
            entity.HasOne(e => e.Site)
                .WithMany()
                .HasForeignKey(e => e.SiteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure ControlStatus entity
        builder.Entity<ControlStatus>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ControlId).IsRequired().HasMaxLength(50);
            entity.Property(e => e.SiteId).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(50);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.ControlId);
            entity.HasIndex(e => e.SiteId);
            entity.HasIndex(e => new { e.ControlId, e.SiteId }).IsUnique();
            entity.HasIndex(e => e.Status);

            // Configure relationship with Site
            entity.HasOne(e => e.Site)
                .WithMany()
                .HasForeignKey(e => e.SiteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure POAM entity
        builder.Entity<POAM>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.POAMNumber).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(500);
            entity.Property(e => e.ControlId).IsRequired().HasMaxLength(50);
            entity.Property(e => e.WeaknessSource).HasMaxLength(100);
            entity.Property(e => e.RiskLevel).HasMaxLength(20);
            entity.Property(e => e.Likelihood).HasMaxLength(20);
            entity.Property(e => e.Impact).HasMaxLength(20);
            entity.Property(e => e.MitigationType).HasMaxLength(50);
            entity.Property(e => e.Status).HasMaxLength(50);
            entity.Property(e => e.AssignedTo).HasMaxLength(256);
            entity.Property(e => e.AssignedToUserId).HasMaxLength(256);
            entity.Property(e => e.ReviewedBy).HasMaxLength(256);
            entity.Property(e => e.TestedBy).HasMaxLength(256);
            entity.Property(e => e.ATOPackageVersion).HasMaxLength(50);
            entity.Property(e => e.CreatedBy).HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.POAMNumber).IsUnique();
            entity.HasIndex(e => e.SiteId);
            entity.HasIndex(e => e.ControlId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.RiskLevel);
            entity.HasIndex(e => e.ScheduledCompletionDate);
            entity.HasIndex(e => e.AssignedTo);
            entity.HasIndex(e => e.AssignedToUserId);
            entity.HasIndex(e => e.AssignedToTeamId);

            // Configure relationship with Site
            entity.HasOne(e => e.Site)
                .WithMany()
                .HasForeignKey(e => e.SiteId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure relationship with AssignedToUser
            entity.HasOne(e => e.AssignedToUser)
                .WithMany()
                .HasForeignKey(e => e.AssignedToUserId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure relationship with AssignedToTeam
            entity.HasOne(e => e.AssignedToTeam)
                .WithMany()
                .HasForeignKey(e => e.AssignedToTeamId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure relationships
            entity.HasMany(e => e.Milestones)
                .WithOne(m => m.POAM)
                .HasForeignKey(m => m.POAMId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.Comments)
                .WithOne(c => c.POAM)
                .HasForeignKey(c => c.POAMId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.Attachments)
                .WithOne(a => a.POAM)
                .HasForeignKey(a => a.POAMId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.EvidenceLinks)
                .WithOne(e => e.POAM)
                .HasForeignKey(e => e.POAMId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.LinkedVulnerabilities)
                .WithOne(v => v.POAM)
                .HasForeignKey(v => v.POAMId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure POAMVulnerability entity (junction table for POAM-to-Vulnerability links)
        builder.Entity<POAMVulnerability>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.VulnId).IsRequired().HasMaxLength(50);
            entity.Property(e => e.RuleId).HasMaxLength(100);
            entity.Property(e => e.BenchmarkId).HasMaxLength(200);
            entity.Property(e => e.LinkedBy).HasMaxLength(256);

            // Unique constraint: one entry per POAM+VulnId combination
            entity.HasIndex(e => new { e.POAMId, e.VulnId }).IsUnique();

            // Index for fast lookup by VulnId (for import protection checks)
            entity.HasIndex(e => e.VulnId);
        });

        // Configure POAMComment entity
        builder.Entity<POAMComment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CommentType).HasMaxLength(50);
            entity.Property(e => e.CreatedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.POAMId);
            entity.HasIndex(e => e.CreatedDate);
        });

        // Configure POAMAttachment entity
        builder.Entity<POAMAttachment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FileName).IsRequired().HasMaxLength(500);
            entity.Property(e => e.FilePath).IsRequired().HasMaxLength(1000);
            entity.Property(e => e.FileType).HasMaxLength(100);
            entity.Property(e => e.UploadedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.POAMId);
            entity.HasIndex(e => e.FileType);
        });

        // Configure POAMEvidence entity
        builder.Entity<POAMEvidence>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.LinkType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.LinkedBy).IsRequired().HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.POAMId);
            entity.HasIndex(e => e.EvidenceFileId);
            entity.HasIndex(e => new { e.POAMId, e.EvidenceFileId });
            entity.HasIndex(e => e.LinkType);
            entity.HasIndex(e => e.LinkedDate);

            // Configure relationship with EvidenceFile
            entity.HasOne(e => e.EvidenceFile)
                .WithMany()
                .HasForeignKey(e => e.EvidenceFileId)
                .OnDelete(DeleteBehavior.Restrict); // Don't delete evidence when POAM is deleted
        });

        // Configure Milestone entity
        builder.Entity<Milestone>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Status).HasMaxLength(50);
            entity.Property(e => e.AssignedTo).HasMaxLength(256);
            entity.Property(e => e.AssignedToUserId).HasMaxLength(256);
            entity.Property(e => e.Team).HasMaxLength(256);
            entity.Property(e => e.CreatedBy).HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.POAMId);
            entity.HasIndex(e => e.ControlImplementationId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.ScheduledCompletionDate);
            entity.HasIndex(e => e.AssignedTo);
            entity.HasIndex(e => e.AssignedToUserId);
            entity.HasIndex(e => e.AssignedToTeamId);

            // Configure relationship with ControlImplementation (legacy)
            entity.HasOne(e => e.ControlImplementation)
                .WithMany(ci => ci.Milestones)
                .HasForeignKey(e => e.ControlImplementationId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure relationship with AssignedToUser
            entity.HasOne(e => e.AssignedToUser)
                .WithMany()
                .HasForeignKey(e => e.AssignedToUserId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure relationship with AssignedToTeam
            entity.HasOne(e => e.AssignedToTeam)
                .WithMany()
                .HasForeignKey(e => e.AssignedToTeamId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure Benchmark entity
        builder.Entity<Benchmark>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.BenchmarkId).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.Version).HasMaxLength(50);
            entity.Property(e => e.Release).HasMaxLength(100);
            entity.Property(e => e.Status).HasMaxLength(50);
            entity.Property(e => e.Publisher).HasMaxLength(200);
            entity.Property(e => e.Source).HasMaxLength(200);
            entity.Property(e => e.VersionNotes).HasMaxLength(500);
            entity.Property(e => e.CreatedBy).HasMaxLength(100);
            entity.Property(e => e.ModifiedBy).HasMaxLength(100);

            // Indexes
            entity.HasIndex(e => e.BenchmarkId);
            entity.HasIndex(e => e.Version);
            entity.HasIndex(e => e.IsCurrentVersion);
            entity.HasIndex(e => e.BenchmarkDate);
            entity.HasIndex(e => new { e.BenchmarkId, e.Version });
        });

        // Configure SecurityTestPlan entity
        builder.Entity<SecurityTestPlan>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.STPNumber).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(500);
            entity.Property(e => e.TestEnvironment).HasMaxLength(50);
            entity.Property(e => e.Status).HasMaxLength(50);
            entity.Property(e => e.CreatedBy).HasMaxLength(256);
            entity.Property(e => e.ReviewedBy).HasMaxLength(256);
            entity.Property(e => e.ApprovedBy).HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.STPNumber).IsUnique();
            entity.HasIndex(e => e.SiteId);
            entity.HasIndex(e => e.AssetId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.TestingPeriodStart);
            entity.HasIndex(e => e.TestingPeriodEnd);

            // Relationships
            entity.HasOne(e => e.Site)
                .WithMany()
                .HasForeignKey(e => e.SiteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Asset)
                .WithMany()
                .HasForeignKey(e => e.AssetId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(e => e.ControlScopes)
                .WithOne(cs => cs.STP)
                .HasForeignKey(cs => cs.STPId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.TestCases)
                .WithOne(tc => tc.STP)
                .HasForeignKey(tc => tc.STPId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.ActivityLogs)
                .WithOne(al => al.STP)
                .HasForeignKey(al => al.STPId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure STPControlScope entity
        builder.Entity<STPControlScope>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ControlId).IsRequired().HasMaxLength(50);
            entity.Property(e => e.ControlName).HasMaxLength(500);
            entity.Property(e => e.ControlFamily).HasMaxLength(50);

            // Indexes
            entity.HasIndex(e => e.STPId);
            entity.HasIndex(e => e.ControlId);
            entity.HasIndex(e => new { e.STPId, e.ControlId });
        });

        // Configure STPTestCase entity
        builder.Entity<STPTestCase>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ControlId).IsRequired().HasMaxLength(50);
            entity.Property(e => e.CCINumber).IsRequired().HasMaxLength(20);
            entity.Property(e => e.VulnId).IsRequired().HasMaxLength(50);
            entity.Property(e => e.RuleId).HasMaxLength(100);
            entity.Property(e => e.Severity).HasMaxLength(20);
            entity.Property(e => e.TestMethod).HasMaxLength(50);
            entity.Property(e => e.TestStatus).HasMaxLength(50);
            entity.Property(e => e.AssignedTo).HasMaxLength(256);
            entity.Property(e => e.AssignedToUserId).HasMaxLength(256);
            entity.Property(e => e.TestedBy).HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.STPId);
            entity.HasIndex(e => e.ControlId);
            entity.HasIndex(e => e.CCINumber);
            entity.HasIndex(e => e.VulnId);
            entity.HasIndex(e => e.FindingId);
            entity.HasIndex(e => e.TestStatus);
            entity.HasIndex(e => e.AssignedTo);
            entity.HasIndex(e => e.AssignedToUserId);
            entity.HasIndex(e => e.AssignedToTeamId);
            entity.HasIndex(e => new { e.STPId, e.ControlId });
            entity.HasIndex(e => new { e.STPId, e.TestStatus });
            entity.HasIndex(e => new { e.STPId, e.VulnId }).IsUnique(); // One test case per vuln per STP

            // Relationships
            entity.HasOne(e => e.Finding)
                .WithMany()
                .HasForeignKey(e => e.FindingId)
                .OnDelete(DeleteBehavior.Restrict); // Don't delete findings when STP is deleted

            entity.HasOne(e => e.POAM)
                .WithMany()
                .HasForeignKey(e => e.POAMId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure relationship with AssignedToUser
            entity.HasOne(e => e.AssignedToUser)
                .WithMany()
                .HasForeignKey(e => e.AssignedToUserId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure relationship with AssignedToTeam
            entity.HasOne(e => e.AssignedToTeam)
                .WithMany()
                .HasForeignKey(e => e.AssignedToTeamId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasMany(e => e.Evidence)
                .WithOne(ev => ev.STPTestCase)
                .HasForeignKey(ev => ev.STPTestCaseId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.EvidenceLinks)
                .WithOne(e => e.STPTestCase)
                .HasForeignKey(e => e.STPTestCaseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure STPEvidence entity
        builder.Entity<STPEvidence>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FileName).IsRequired().HasMaxLength(500);
            entity.Property(e => e.FilePath).IsRequired().HasMaxLength(1000);
            entity.Property(e => e.FileType).HasMaxLength(100);
            entity.Property(e => e.UploadedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.STPTestCaseId);
            entity.HasIndex(e => e.FileType);
        });

        // Configure STPTestCaseEvidence entity
        builder.Entity<STPTestCaseEvidence>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.LinkType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.LinkedBy).IsRequired().HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.STPTestCaseId);
            entity.HasIndex(e => e.EvidenceFileId);
            entity.HasIndex(e => new { e.STPTestCaseId, e.EvidenceFileId });
            entity.HasIndex(e => e.LinkType);
            entity.HasIndex(e => e.LinkedDate);

            // Configure relationship with EvidenceFile
            entity.HasOne(e => e.EvidenceFile)
                .WithMany()
                .HasForeignKey(e => e.EvidenceFileId)
                .OnDelete(DeleteBehavior.Restrict); // Don't delete evidence when test case is deleted
        });

        // Configure STPActivityLog entity
        builder.Entity<STPActivityLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ActivityType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.PerformedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.STPId);
            entity.HasIndex(e => e.ActivityType);
            entity.HasIndex(e => e.Timestamp);
        });

        // Configure Team entity
        builder.Entity<Team>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.TeamLeadId).HasMaxLength(256);
            entity.Property(e => e.Color).HasMaxLength(50);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.IsActive);
            entity.HasIndex(e => e.TeamLeadId);

            // Configure relationship with TeamLead
            entity.HasOne(e => e.TeamLead)
                .WithMany()
                .HasForeignKey(e => e.TeamLeadId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure relationship with TeamMembers
            entity.HasMany(e => e.TeamMembers)
                .WithOne(e => e.Team)
                .HasForeignKey(e => e.TeamId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure relationship with WorkItems
            entity.HasMany(e => e.WorkItems)
                .WithOne(e => e.AssignedToTeam)
                .HasForeignKey(e => e.AssignedToTeamId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure UserTeamMembership entity
        builder.Entity<UserTeamMembership>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Role).HasMaxLength(50);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.TeamId);
            entity.HasIndex(e => new { e.UserId, e.TeamId }).IsUnique();
            entity.HasIndex(e => e.IsActive);

            // Configure relationship with User
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure WorkItem entity
        builder.Entity<WorkItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Priority).IsRequired().HasMaxLength(50);
            entity.Property(e => e.WorkItemType).HasMaxLength(50);
            entity.Property(e => e.AssignedToUserId).HasMaxLength(256);
            entity.Property(e => e.AcceptanceCriteria).HasMaxLength(2000);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.Tags).HasMaxLength(500);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.Priority);
            entity.HasIndex(e => e.AssignedToUserId);
            entity.HasIndex(e => e.AssignedToTeamId);
            entity.HasIndex(e => e.WorkItemType);
            entity.HasIndex(e => e.DueDate);
            entity.HasIndex(e => e.CreatedDate);
            entity.HasIndex(e => e.IsArchived);

            // Configure relationship with AssignedToUser
            entity.HasOne(e => e.AssignedToUser)
                .WithMany()
                .HasForeignKey(e => e.AssignedToUserId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure relationship with RelatedPOAM
            entity.HasOne(e => e.RelatedPOAM)
                .WithMany()
                .HasForeignKey(e => e.RelatedPOAMId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure relationship with RelatedMilestone
            entity.HasOne(e => e.RelatedMilestone)
                .WithMany()
                .HasForeignKey(e => e.RelatedMilestoneId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure relationship with RelatedSite
            entity.HasOne(e => e.RelatedSite)
                .WithMany()
                .HasForeignKey(e => e.RelatedSiteId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure relationship with Comments
            entity.HasMany(e => e.Comments)
                .WithOne(e => e.WorkItem)
                .HasForeignKey(e => e.WorkItemId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure relationship with Attachments
            entity.HasMany(e => e.Attachments)
                .WithOne(e => e.WorkItem)
                .HasForeignKey(e => e.WorkItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure WorkItemComment entity
        builder.Entity<WorkItemComment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Comment).IsRequired();
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.WorkItemId);
            entity.HasIndex(e => e.CreatedDate);
        });

        // Configure WorkItemAttachment entity
        builder.Entity<WorkItemAttachment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FileName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.FilePath).IsRequired().HasMaxLength(500);
            entity.Property(e => e.FileType).HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.UploadedBy).IsRequired().HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.WorkItemId);
            entity.HasIndex(e => e.FileType);
            entity.HasIndex(e => e.UploadedDate);
        });

        // Configure PasswordHistory entity (STIG IA-5(1)(e) - Password Reuse Prevention)
        builder.Entity<PasswordHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).IsRequired().HasMaxLength(450); // Match Identity UserId
            entity.Property(e => e.PasswordHash).IsRequired();
            entity.Property(e => e.ChangedBy).HasMaxLength(256);
            entity.Property(e => e.ChangeIpAddress).HasMaxLength(45); // IPv6 max length

            // Indexes for efficient querying
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.CreatedDate);
            entity.HasIndex(e => new { e.UserId, e.CreatedDate });

            // Configure relationship with User
            entity.HasOne(e => e.User)
                .WithMany(u => u.PasswordHistories)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade); // Delete history when user is deleted
        });

        // Configure TeamChannel entity
        builder.Entity<TeamChannel>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes for efficient querying
            entity.HasIndex(e => e.TeamId);
            entity.HasIndex(e => e.IsActive);
            entity.HasIndex(e => new { e.TeamId, e.IsActive });
            entity.HasIndex(e => e.IsDefault);

            // Configure relationship with Team
            entity.HasOne(e => e.Team)
                .WithMany()
                .HasForeignKey(e => e.TeamId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure relationship with Messages
            entity.HasMany(e => e.Messages)
                .WithOne(m => m.Channel)
                .HasForeignKey(m => m.ChannelId)
                .OnDelete(DeleteBehavior.Restrict); // Don't cascade delete messages when channel is deleted
        });

        // Configure TeamMessage entity
        builder.Entity<TeamMessage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Content).IsRequired().HasMaxLength(2000);
            entity.Property(e => e.UserId).IsRequired().HasMaxLength(450);
            entity.Property(e => e.ReferencedEntityType).HasMaxLength(50);

            // Indexes for efficient querying
            entity.HasIndex(e => e.TeamId);
            entity.HasIndex(e => e.ChannelId);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.CreatedDate);
            entity.HasIndex(e => new { e.TeamId, e.CreatedDate });
            entity.HasIndex(e => new { e.ChannelId, e.CreatedDate });
            entity.HasIndex(e => e.IsDeleted);

            // Configure relationship with Team
            entity.HasOne(e => e.Team)
                .WithMany()
                .HasForeignKey(e => e.TeamId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure relationship with User
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict); // Don't delete messages when user is deleted
        });

        // Configure ApplicationVersion entity
        builder.Entity<ApplicationVersion>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Version).IsRequired().HasMaxLength(50);
            entity.Property(e => e.DeployedBy).HasMaxLength(256);
            entity.Property(e => e.MigrationVersion).HasMaxLength(255);
            entity.Property(e => e.ReleaseNotes).HasMaxLength(2000);
            entity.Property(e => e.BuildNumber).HasMaxLength(100);

            // Indexes
            entity.HasIndex(e => e.Version);
            entity.HasIndex(e => e.DeployedDate);
            entity.HasIndex(e => e.IsCurrent);
            entity.HasIndex(e => new { e.Version, e.IsCurrent });
        });

        // Configure AuditEvent entity (NIST AU Family)
        builder.Entity<AuditEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Source).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).IsRequired().HasMaxLength(2000);
            entity.Property(e => e.User).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Resource).HasMaxLength(500);
            entity.Property(e => e.IpAddress).HasMaxLength(50);
            entity.Property(e => e.HostName).HasMaxLength(256);
            entity.Property(e => e.Command).HasMaxLength(1000);
            entity.Property(e => e.OldValue).HasMaxLength(1000);
            entity.Property(e => e.NewValue).HasMaxLength(1000);
            entity.Property(e => e.ImpactNotes).HasMaxLength(2000);
            entity.Property(e => e.RemediationNotes).HasMaxLength(2000);
            entity.Property(e => e.FollowUpRequired).HasMaxLength(500);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).IsRequired().HasMaxLength(256);

            // Indexes for common queries and filtering
            entity.HasIndex(e => e.Category);
            entity.HasIndex(e => e.EventDate);
            entity.HasIndex(e => e.Severity);
            entity.HasIndex(e => e.IsSuccess);
            entity.HasIndex(e => e.CreatedBy);
            entity.HasIndex(e => new { e.Category, e.EventDate });
            entity.HasIndex(e => new { e.Category, e.Severity });
            entity.HasIndex(e => new { e.EventDate, e.Severity });
        });

        // Configure EvidenceFile entity (Evidence Locker)
        builder.Entity<EvidenceFile>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.OriginalFileName).IsRequired().HasMaxLength(500);
            entity.Property(e => e.StoredFileName).IsRequired().HasMaxLength(500);
            entity.Property(e => e.FilePath).IsRequired().HasMaxLength(1000);
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.MimeType).IsRequired().HasMaxLength(200);
            entity.Property(e => e.FileExtension).IsRequired().HasMaxLength(50);
            entity.Property(e => e.FileHash).IsRequired().HasMaxLength(128);
            entity.Property(e => e.Category).HasMaxLength(100);
            entity.Property(e => e.Tags).HasMaxLength(1000);
            entity.Property(e => e.DeletedBy).HasMaxLength(256);
            entity.Property(e => e.DeletedReason).HasMaxLength(1000);
            entity.Property(e => e.UploadedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).IsRequired().HasMaxLength(256);

            // Indexes for common queries
            entity.HasIndex(e => e.OriginalFileName);
            entity.HasIndex(e => e.FileHash);
            entity.HasIndex(e => e.UploadedBy);
            entity.HasIndex(e => e.UploadedDate);
            entity.HasIndex(e => e.IsDeleted);
            entity.HasIndex(e => e.Category);
            entity.HasIndex(e => new { e.IsDeleted, e.UploadedDate });
            entity.HasIndex(e => new { e.Category, e.IsDeleted });

            // Self-referencing relationship for versioning
            entity.HasOne(e => e.PreviousVersion)
                .WithMany()
                .HasForeignKey(e => e.PreviousVersionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure Document entity (Document Center)
        builder.Entity<Document>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.DocumentTitle).IsRequired().HasMaxLength(500);
            entity.Property(e => e.DocumentNumber).HasMaxLength(100);
            entity.Property(e => e.DocumentType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.DocumentOwner).HasMaxLength(256);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.Property(e => e.NextReviewer).HasMaxLength(256);
            entity.Property(e => e.CheckedOutBy).HasMaxLength(256);
            entity.Property(e => e.CheckOutNotes).HasMaxLength(1000);
            entity.Property(e => e.ApprovedBy).HasMaxLength(256);
            entity.Property(e => e.ApprovalNotes).HasMaxLength(2000);
            entity.Property(e => e.AccessLevel).IsRequired().HasMaxLength(50);
            entity.Property(e => e.RelatedDocuments).HasMaxLength(1000);
            entity.Property(e => e.Keywords).HasMaxLength(1000);
            entity.Property(e => e.Summary).HasMaxLength(2000);
            entity.Property(e => e.ComplianceFramework).HasMaxLength(200);
            entity.Property(e => e.ControlReferences).HasMaxLength(1000);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).IsRequired().HasMaxLength(256);

            // Relationship with EvidenceFile
            entity.HasOne(e => e.EvidenceFile)
                .WithMany()
                .HasForeignKey(e => e.EvidenceFileId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relationship with Folder
            entity.HasOne(e => e.Folder)
                .WithMany(f => f.Documents)
                .HasForeignKey(e => e.FolderId)
                .OnDelete(DeleteBehavior.SetNull);

            // Indexes for common queries
            entity.HasIndex(e => e.DocumentTitle);
            entity.HasIndex(e => e.DocumentNumber);
            entity.HasIndex(e => e.DocumentType);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.PublishDate);
            entity.HasIndex(e => e.ReviewDate);
            entity.HasIndex(e => e.IsCheckedOut);
            entity.HasIndex(e => e.AccessLevel);
            entity.HasIndex(e => new { e.Status, e.DocumentType });
            entity.HasIndex(e => new { e.FolderId, e.Status });
        });

        // Configure DocumentFolder entity
        builder.Entity<DocumentFolder>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FolderName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.FolderPath).IsRequired().HasMaxLength(1000);
            entity.Property(e => e.DefaultAccessLevel).HasMaxLength(50);
            entity.Property(e => e.Icon).HasMaxLength(50);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);

            // Self-referencing relationship for hierarchy
            entity.HasOne(e => e.ParentFolder)
                .WithMany(f => f.SubFolders)
                .HasForeignKey(e => e.ParentFolderId)
                .OnDelete(DeleteBehavior.Restrict);

            // Indexes
            entity.HasIndex(e => e.FolderName);
            entity.HasIndex(e => e.FolderPath);
            entity.HasIndex(e => e.ParentFolderId);
            entity.HasIndex(e => new { e.ParentFolderId, e.SortOrder });
        });

        // Configure DocumentPermission entity
        builder.Entity<DocumentPermission>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).HasMaxLength(450);
            entity.Property(e => e.RoleName).HasMaxLength(100);
            entity.Property(e => e.PermissionType).IsRequired().HasMaxLength(50);
            entity.Property(e => e.GrantedBy).IsRequired().HasMaxLength(256);

            // Relationship with Document
            entity.HasOne(e => e.Document)
                .WithMany(d => d.Permissions)
                .HasForeignKey(e => e.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relationship with Folder
            entity.HasOne(e => e.Folder)
                .WithMany(f => f.Permissions)
                .HasForeignKey(e => e.FolderId)
                .OnDelete(DeleteBehavior.Cascade);

            // Indexes
            entity.HasIndex(e => e.DocumentId);
            entity.HasIndex(e => e.FolderId);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.TeamId);
            entity.HasIndex(e => e.RoleName);
            entity.HasIndex(e => e.PermissionType);
        });

        // Configure DocumentReview entity
        builder.Entity<DocumentReview>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ReviewedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ReviewStatus).IsRequired().HasMaxLength(50);
            entity.Property(e => e.ReviewNotes).HasMaxLength(2000);
            entity.Property(e => e.Outcome).HasMaxLength(100);
            entity.Property(e => e.RecommendedActions).HasMaxLength(2000);

            // Relationship with Document
            entity.HasOne(e => e.Document)
                .WithMany(d => d.Reviews)
                .HasForeignKey(e => e.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);

            // Indexes
            entity.HasIndex(e => e.DocumentId);
            entity.HasIndex(e => e.ReviewDate);
            entity.HasIndex(e => e.ReviewStatus);
            entity.HasIndex(e => e.ReviewedBy);
            entity.HasIndex(e => new { e.DocumentId, e.ReviewDate });
        });

        // Configure DocumentComment entity
        builder.Entity<DocumentComment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CommentText).IsRequired().HasMaxLength(4000);
            entity.Property(e => e.CommentType).IsRequired().HasMaxLength(50);
            entity.Property(e => e.ResolvedBy).HasMaxLength(256);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).IsRequired().HasMaxLength(256);

            // Relationship with Document
            entity.HasOne(e => e.Document)
                .WithMany(d => d.Comments)
                .HasForeignKey(e => e.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);

            // Self-referencing relationship for threading
            entity.HasOne(e => e.ParentComment)
                .WithMany(c => c.Replies)
                .HasForeignKey(e => e.ParentCommentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Indexes
            entity.HasIndex(e => e.DocumentId);
            entity.HasIndex(e => e.ParentCommentId);
            entity.HasIndex(e => e.CreatedDate);
            entity.HasIndex(e => e.IsResolved);
            entity.HasIndex(e => new { e.DocumentId, e.CreatedDate });
        });

        // Configure CalendarEvent entity
        builder.Entity<CalendarEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Description).HasMaxLength(4000);
            entity.Property(e => e.EventCategory).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Priority).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Color).HasMaxLength(50);
            entity.Property(e => e.Icon).HasMaxLength(50);
            entity.Property(e => e.TimeZone).HasMaxLength(100);
            entity.Property(e => e.RecurrencePattern).HasMaxLength(100);
            entity.Property(e => e.RecurrenceDaysOfWeek).HasMaxLength(200);
            entity.Property(e => e.CompletionNotes).HasMaxLength(4000);
            entity.Property(e => e.AssignedTo).HasMaxLength(1000);
            entity.Property(e => e.Attendees).HasMaxLength(2000);
            entity.Property(e => e.Location).HasMaxLength(500);
            entity.Property(e => e.MeetingUrl).HasMaxLength(1000);
            entity.Property(e => e.Resources).HasMaxLength(2000);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.DeletedBy).HasMaxLength(256);

            // Relationships with related entities (all optional)
            entity.HasOne(e => e.POAM)
                .WithMany()
                .HasForeignKey(e => e.POAMId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.STP)
                .WithMany()
                .HasForeignKey(e => e.STPId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.Document)
                .WithMany()
                .HasForeignKey(e => e.DocumentId)
                .OnDelete(DeleteBehavior.SetNull);

            // Indexes for common calendar queries
            entity.HasIndex(e => e.EventType);
            entity.HasIndex(e => e.EventCategory);
            entity.HasIndex(e => e.StartDate);
            entity.HasIndex(e => e.EndDate);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.IsCompleted);
            entity.HasIndex(e => e.IsDeleted);
            entity.HasIndex(e => e.POAMId);
            entity.HasIndex(e => e.STPId);
            entity.HasIndex(e => e.DocumentId);
            entity.HasIndex(e => new { e.StartDate, e.EndDate });
            entity.HasIndex(e => new { e.EventType, e.StartDate });
            entity.HasIndex(e => new { e.EventCategory, e.StartDate });
            entity.HasIndex(e => new { e.IsDeleted, e.StartDate });
            entity.HasIndex(e => new { e.Status, e.StartDate });
        });

        // Configure ConMonStrategy entity
        builder.Entity<ConMonStrategy>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.StrategyName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Version).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.Property(e => e.ApprovedBy).HasMaxLength(100);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(100);
            entity.Property(e => e.ModifiedBy).IsRequired().HasMaxLength(100);
            entity.Property(e => e.DeletedBy).HasMaxLength(100);

            // Indexes
            entity.HasIndex(e => e.SiteId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.EffectiveDate);
            entity.HasIndex(e => e.ReviewDate);
            entity.HasIndex(e => e.IsDeleted);
            entity.HasIndex(e => new { e.SiteId, e.Status, e.IsDeleted });

            // Relationship with Site
            entity.HasOne(e => e.Site)
                .WithMany()
                .HasForeignKey(e => e.SiteId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relationship with Requirements
            entity.HasMany(e => e.Requirements)
                .WithOne(r => r.ConMonStrategy)
                .HasForeignKey(r => r.ConMonStrategyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure ConMonRequirement entity
        builder.Entity<ConMonRequirement>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ControlId).IsRequired().HasMaxLength(50);
            entity.Property(e => e.CCINumber).HasMaxLength(20);
            entity.Property(e => e.RequirementName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.TriggerConditions).HasMaxLength(500);
            entity.Property(e => e.RequiredEvidenceTypes).HasMaxLength(500);
            entity.Property(e => e.AssignedTo).HasMaxLength(100);
            entity.Property(e => e.ResponsibleRole).HasMaxLength(100);
            entity.Property(e => e.CalendarEventColor).HasMaxLength(20);
            entity.Property(e => e.Priority).IsRequired().HasMaxLength(20);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.Property(e => e.SuspensionReason).HasMaxLength(500);
            entity.Property(e => e.LastCompletedBy).HasMaxLength(100);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(100);
            entity.Property(e => e.ModifiedBy).IsRequired().HasMaxLength(100);
            entity.Property(e => e.DeletedBy).HasMaxLength(100);

            // Indexes
            entity.HasIndex(e => e.ConMonStrategyId);
            entity.HasIndex(e => e.ControlId);
            entity.HasIndex(e => e.CCINumber);
            entity.HasIndex(e => e.MonitoringType);
            entity.HasIndex(e => e.Frequency);
            entity.HasIndex(e => e.NextDueDate);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.IsActive);
            entity.HasIndex(e => e.IsDeleted);
            entity.HasIndex(e => e.Priority);
            entity.HasIndex(e => new { e.ConMonStrategyId, e.ControlId });
            entity.HasIndex(e => new { e.IsActive, e.IsDeleted, e.NextDueDate });

            // Relationship with ControlImplementation (optional)
            entity.HasOne(e => e.ControlImplementation)
                .WithMany()
                .HasForeignKey(e => e.ControlImplementationId)
                .OnDelete(DeleteBehavior.SetNull);

            // Relationship with Activities
            entity.HasMany(e => e.Activities)
                .WithOne(a => a.ConMonRequirement)
                .HasForeignKey(a => a.ConMonRequirementId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure ConMonActivity entity
        builder.Entity<ConMonActivity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.Property(e => e.CompletedBy).HasMaxLength(100);
            entity.Property(e => e.ReviewedBy).HasMaxLength(100);
            entity.Property(e => e.Result).IsRequired().HasMaxLength(50);
            entity.Property(e => e.EvidenceIds).HasMaxLength(1000);
            entity.Property(e => e.ApprovedBy).HasMaxLength(100);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(100);
            entity.Property(e => e.ModifiedBy).IsRequired().HasMaxLength(100);
            entity.Property(e => e.DeletedBy).HasMaxLength(100);

            // Indexes
            entity.HasIndex(e => e.ConMonRequirementId);
            entity.HasIndex(e => e.CalendarEventId);
            entity.HasIndex(e => e.ScheduledDate);
            entity.HasIndex(e => e.CompletedDate);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.Result);
            entity.HasIndex(e => e.POAMId);
            entity.HasIndex(e => e.IsDeleted);
            entity.HasIndex(e => new { e.ConMonRequirementId, e.ScheduledDate });
            entity.HasIndex(e => new { e.Status, e.ScheduledDate });

            // Relationship with CalendarEvent (optional, one-to-one)
            entity.HasOne(e => e.CalendarEvent)
                .WithOne(c => c.ConMonActivity)
                .HasForeignKey<ConMonActivity>(e => e.CalendarEventId)
                .OnDelete(DeleteBehavior.SetNull);

            // Relationship with POAM (optional)
            entity.HasOne(e => e.POAM)
                .WithMany()
                .HasForeignKey(e => e.POAMId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure Report entity
        builder.Entity<Report>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ReportName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.ReportCategory).IsRequired().HasMaxLength(100);
            entity.Property(e => e.ScheduleFrequency).HasMaxLength(50);
            entity.Property(e => e.OutputFormat).IsRequired().HasMaxLength(50);
            entity.Property(e => e.AccessLevel).IsRequired().HasMaxLength(50);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.DeletedBy).HasMaxLength(256);

            // Indexes for common queries
            entity.HasIndex(e => e.ReportName);
            entity.HasIndex(e => e.ReportType);
            entity.HasIndex(e => e.ReportCategory);
            entity.HasIndex(e => e.IsScheduled);
            entity.HasIndex(e => e.NextRunDate);
            entity.HasIndex(e => e.LastRunDate);
            entity.HasIndex(e => e.IsDeleted);
            entity.HasIndex(e => e.CreatedDate);
            entity.HasIndex(e => new { e.IsDeleted, e.ReportType });
            entity.HasIndex(e => new { e.IsDeleted, e.ReportCategory });
            entity.HasIndex(e => new { e.IsScheduled, e.NextRunDate });

            // Configure relationship with GeneratedReports
            entity.HasMany(e => e.GeneratedReports)
                .WithOne(g => g.Report)
                .HasForeignKey(g => g.ReportId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure GeneratedReport entity
        builder.Entity<GeneratedReport>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.GeneratedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);

            // Indexes for common queries
            entity.HasIndex(e => e.ReportId);
            entity.HasIndex(e => e.EvidenceFileId);
            entity.HasIndex(e => e.GeneratedDate);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.GeneratedBy);
            entity.HasIndex(e => new { e.ReportId, e.GeneratedDate });
            entity.HasIndex(e => new { e.Status, e.GeneratedDate });

            // Configure relationship with EvidenceFile
            entity.HasOne(e => e.EvidenceFile)
                .WithMany()
                .HasForeignKey(e => e.EvidenceFileId)
                .OnDelete(DeleteBehavior.Restrict); // Don't delete evidence when generated report is deleted
        });

        // Configure KnowledgeArticle entity
        builder.Entity<KnowledgeArticle>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.Summary).HasMaxLength(500);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Tags).HasMaxLength(500);
            entity.Property(e => e.AuthorId).HasMaxLength(256);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);
            entity.Property(e => e.DeletedBy).HasMaxLength(256);

            // Indexes for common queries
            entity.HasIndex(e => e.Title);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.TeamId);
            entity.HasIndex(e => e.CategoryId);
            entity.HasIndex(e => e.AuthorId);
            entity.HasIndex(e => e.CreatedDate);
            entity.HasIndex(e => e.IsDeleted);
            entity.HasIndex(e => e.IsPinned);
            entity.HasIndex(e => new { e.TeamId, e.Status, e.IsDeleted });
            entity.HasIndex(e => new { e.CategoryId, e.Status });

            // Relationships
            entity.HasOne(e => e.Team)
                .WithMany()
                .HasForeignKey(e => e.TeamId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Category)
                .WithMany(c => c.Articles)
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.Author)
                .WithMany()
                .HasForeignKey(e => e.AuthorId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasMany(e => e.Versions)
                .WithOne(v => v.Article)
                .HasForeignKey(v => v.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.Permissions)
                .WithOne(p => p.Article)
                .HasForeignKey(p => p.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.Comments)
                .WithOne(c => c.Article)
                .HasForeignKey(c => c.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.Links)
                .WithOne(l => l.Article)
                .HasForeignKey(l => l.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure KnowledgeCategory entity
        builder.Entity<KnowledgeCategory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Color).HasMaxLength(50);
            entity.Property(e => e.Icon).HasMaxLength(50);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.TeamId);
            entity.HasIndex(e => e.ParentCategoryId);
            entity.HasIndex(e => e.IsActive);
            entity.HasIndex(e => e.DisplayOrder);
            entity.HasIndex(e => new { e.TeamId, e.IsActive });

            // Relationships
            entity.HasOne(e => e.Team)
                .WithMany()
                .HasForeignKey(e => e.TeamId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ParentCategory)
                .WithMany(c => c.SubCategories)
                .HasForeignKey(e => e.ParentCategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure ArticleVersion entity
        builder.Entity<ArticleVersion>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.Summary).HasMaxLength(500);
            entity.Property(e => e.ChangeNotes).HasMaxLength(500);
            entity.Property(e => e.CreatedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.ArticleId);
            entity.HasIndex(e => e.VersionNumber);
            entity.HasIndex(e => e.CreatedDate);
            entity.HasIndex(e => e.IsCurrentVersion);
            entity.HasIndex(e => new { e.ArticleId, e.VersionNumber });
            entity.HasIndex(e => new { e.ArticleId, e.IsCurrentVersion });

            // Relationship with User
            entity.HasOne(e => e.CreatedByUser)
                .WithMany()
                .HasForeignKey(e => e.CreatedBy)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure ArticlePermission entity
        builder.Entity<ArticlePermission>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).HasMaxLength(256);
            entity.Property(e => e.PermissionLevel).IsRequired().HasMaxLength(50);
            entity.Property(e => e.GrantedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.ArticleId);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.TeamId);
            entity.HasIndex(e => e.PermissionLevel);
            entity.HasIndex(e => new { e.ArticleId, e.UserId });
            entity.HasIndex(e => new { e.ArticleId, e.TeamId });

            // Relationships
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Team)
                .WithMany()
                .HasForeignKey(e => e.TeamId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure ArticleComment entity
        builder.Entity<ArticleComment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Content).IsRequired().HasMaxLength(2000);
            entity.Property(e => e.UserId).HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);
            entity.Property(e => e.DeletedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.ArticleId);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.ParentCommentId);
            entity.HasIndex(e => e.CreatedDate);
            entity.HasIndex(e => e.IsDeleted);
            entity.HasIndex(e => new { e.ArticleId, e.CreatedDate });
            entity.HasIndex(e => new { e.ArticleId, e.IsDeleted });

            // Relationships
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.ParentComment)
                .WithMany(c => c.Replies)
                .HasForeignKey(e => e.ParentCommentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure ArticleLink entity
        builder.Entity<ArticleLink>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EntityType).IsRequired().HasMaxLength(50);
            entity.Property(e => e.DisplayText).HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.ArticleId);
            entity.HasIndex(e => e.EntityType);
            entity.HasIndex(e => e.EntityId);
            entity.HasIndex(e => e.DisplayOrder);
            entity.HasIndex(e => new { e.ArticleId, e.EntityType });
            entity.HasIndex(e => new { e.EntityType, e.EntityId });
        });

        // Configure ArticleTemplate entity
        builder.Entity<ArticleTemplate>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.Icon).HasMaxLength(50);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes
            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.TeamId);
            entity.HasIndex(e => e.CategoryId);
            entity.HasIndex(e => e.IsActive);
            entity.HasIndex(e => e.UsageCount);
            entity.HasIndex(e => new { e.TeamId, e.IsActive });

            // Relationships
            entity.HasOne(e => e.Team)
                .WithMany()
                .HasForeignKey(e => e.TeamId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.Category)
                .WithMany()
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure SystemSetting entity (Banner System)
        builder.Entity<SystemSetting>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SettingKey).IsRequired().HasMaxLength(100);
            entity.Property(e => e.SettingValue);
            entity.Property(e => e.SettingType).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.LastModifiedBy).IsRequired().HasMaxLength(256);

            // Unique constraint on SettingKey
            entity.HasIndex(e => e.SettingKey).IsUnique();
        });

        // Configure WarningBanner entity (Banner System)
        builder.Entity<WarningBanner>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Message).IsRequired();
            entity.Property(e => e.BannerType).IsRequired().HasMaxLength(50);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ModifiedBy).HasMaxLength(256);

            // Indexes for efficient querying
            entity.HasIndex(e => e.IsActive);
            entity.HasIndex(e => e.DisplayOrder);
            entity.HasIndex(e => e.ExpirationDate);
            entity.HasIndex(e => e.BannerType);
            entity.HasIndex(e => new { e.IsActive, e.DisplayOrder });
        });
    }
}
