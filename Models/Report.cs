using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

/// <summary>
/// Report - Report template/definition for generating compliance and security reports
/// NIST 800-53 CA-7: Continuous Monitoring - Automated reporting
/// </summary>
public class Report
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string ReportName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public ReportType ReportType { get; set; }

    [MaxLength(100)]
    public string ReportCategory { get; set; } = "General";

    public string? ReportDefinition { get; set; } // JSON configuration for report parameters

    // Scheduling
    public bool IsScheduled { get; set; } = false;
    public string? ScheduleFrequency { get; set; } // Daily, Weekly, Monthly, Quarterly
    public DateTime? NextRunDate { get; set; }
    public DateTime? LastRunDate { get; set; }

    // Output Settings
    [MaxLength(50)]
    public string OutputFormat { get; set; } = "Excel"; // Excel, PDF, CSV
    public bool AutoSave { get; set; } = true; // Automatically save to Evidence Locker

    // Permissions
    [MaxLength(50)]
    public string AccessLevel { get; set; } = "Internal"; // Public, Internal, Confidential, Restricted
    public bool IsPublic { get; set; } = false;

    // Navigation Properties
    public virtual ICollection<GeneratedReport> GeneratedReports { get; set; } = new List<GeneratedReport>();

    // Audit Trail
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    [MaxLength(256)]
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    [MaxLength(256)]
    public string ModifiedBy { get; set; } = string.Empty;

    // Soft Delete
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedDate { get; set; }
    [MaxLength(256)]
    public string? DeletedBy { get; set; }

    // Helper Properties
    public string TypeBadgeVariant => ReportType switch
    {
        ReportType.Compliance => "primary",
        ReportType.Security => "danger",
        ReportType.Asset => "info",
        ReportType.Audit => "warning",
        ReportType.POAMSummary => "success",
        ReportType.STPSummary => "info",
        ReportType.VulnerabilitySummary => "danger",
        ReportType.Custom => "secondary",
        _ => "secondary"
    };

    public string AccessLevelBadgeVariant => AccessLevel switch
    {
        "Public" => "success",
        "Internal" => "primary",
        "Confidential" => "warning",
        "Restricted" => "danger",
        _ => "secondary"
    };

    public string FormattedLastRun => LastRunDate.HasValue
        ? LastRunDate.Value.ToString("MMM dd, yyyy HH:mm")
        : "Never";

    public string FormattedNextRun => NextRunDate.HasValue
        ? NextRunDate.Value.ToString("MMM dd, yyyy HH:mm")
        : "Not Scheduled";
}

/// <summary>
/// GeneratedReport - Instance of a report that has been generated
/// Links to Evidence Locker for file storage
/// </summary>
public class GeneratedReport
{
    public int Id { get; set; }

    public int ReportId { get; set; }
    public virtual Report? Report { get; set; }

    public int? EvidenceFileId { get; set; }
    public virtual EvidenceFile? EvidenceFile { get; set; }

    public DateTime GeneratedDate { get; set; } = DateTime.UtcNow;
    [MaxLength(256)]
    public string GeneratedBy { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Status { get; set; } = "Completed"; // Generating, Completed, Failed
    public string? ErrorMessage { get; set; }

    public string? Parameters { get; set; } // JSON snapshot of parameters used for this generation

    // Helper Properties
    public string StatusBadgeVariant => Status switch
    {
        "Generating" => "warning",
        "Completed" => "success",
        "Failed" => "danger",
        _ => "secondary"
    };

    public string FormattedGeneratedDate => GeneratedDate.ToString("MMM dd, yyyy HH:mm");
}

/// <summary>
/// ReportType - Types of reports available in the system
/// </summary>
public enum ReportType
{
    Compliance,              // Overall compliance status reports
    Security,                // Security posture and findings
    Asset,                   // Asset inventory and management
    Audit,                   // Audit trail and activity logs
    POAMSummary,            // POA&M summary and statistics
    STPSummary,             // STP summary and test results
    VulnerabilitySummary,   // Vulnerability findings and trends
    Custom                  // User-defined custom reports
}
