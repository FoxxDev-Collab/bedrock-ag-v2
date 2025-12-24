using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

/// <summary>
/// Continuous Monitoring Strategy - SSP Attachment 13
/// Defines the overall continuous monitoring approach for a site per NIST 800-53 CA-7
/// </summary>
public class ConMonStrategy
{
    public int Id { get; set; }

    // Site Association
    public int SiteId { get; set; }
    public virtual Site? Site { get; set; }

    // Strategy Metadata
    [Required]
    [MaxLength(200)]
    public string StrategyName { get; set; } = "Continuous Monitoring Strategy";

    [MaxLength(50)]
    public string Version { get; set; } = "1.0";

    public DateTime EffectiveDate { get; set; } = DateTime.UtcNow;

    public DateTime? ReviewDate { get; set; } // Annual review required

    [MaxLength(50)]
    public string Status { get; set; } = "Draft"; // Draft, Approved, Active, Archived

    // Strategy Overview (Free text for SSP)
    public string? Objective { get; set; } // Overall monitoring objectives
    public string? Scope { get; set; } // What systems/controls are monitored
    public string? Methodology { get; set; } // How monitoring is performed
    public string? Roles { get; set; } // Who is responsible (ISSM, ISSO, Auditor)

    // Monitoring Frequency Defaults (can be overridden per control)
    public int DefaultAssessmentFrequencyDays { get; set; } = 365; // Annual by default
    public int DefaultVulnScanFrequencyDays { get; set; } = 30; // Monthly
    public int DefaultReviewFrequencyDays { get; set; } = 90; // Quarterly

    // Alerting Thresholds
    public int DaysPriorToAlert { get; set; } = 7; // Alert 7 days before due
    public bool AutoCreateCalendarEvents { get; set; } = true;

    // Approval Tracking
    [MaxLength(100)]
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovalDate { get; set; }
    public string? ApprovalComments { get; set; }

    // Audit Trail
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    [Required]
    [MaxLength(100)]
    public string CreatedBy { get; set; } = string.Empty;

    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;

    [Required]
    [MaxLength(100)]
    public string ModifiedBy { get; set; } = string.Empty;

    // Soft Delete
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedDate { get; set; }

    [MaxLength(100)]
    public string? DeletedBy { get; set; }

    // Navigation
    public virtual ICollection<ConMonRequirement> Requirements { get; set; } = new List<ConMonRequirement>();

    // Helper Properties
    public string StatusBadgeVariant
    {
        get
        {
            return Status switch
            {
                "Active" => "success",
                "Approved" => "primary",
                "Draft" => "warning",
                "Archived" => "secondary",
                _ => "secondary"
            };
        }
    }

    public int ActiveRequirementsCount => Requirements?.Count(r => r.IsActive && !r.IsDeleted) ?? 0;
    public int OverdueRequirementsCount => Requirements?.Count(r => r.IsActive && !r.IsDeleted && r.NextDueDate.HasValue && r.NextDueDate.Value < DateTime.UtcNow) ?? 0;
}
