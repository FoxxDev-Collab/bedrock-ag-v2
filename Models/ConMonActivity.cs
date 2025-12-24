using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

/// <summary>
/// Continuous Monitoring Activity - Records completion of a monitoring requirement
/// Links to evidence, findings, and calendar events
/// </summary>
public class ConMonActivity
{
    public int Id { get; set; }

    // Links
    public int ConMonRequirementId { get; set; }
    public virtual ConMonRequirement? ConMonRequirement { get; set; }

    public int? CalendarEventId { get; set; }
    public virtual CalendarEvent? CalendarEvent { get; set; } // Link to scheduled event

    // Activity Details
    public DateTime ScheduledDate { get; set; } // When it was supposed to happen
    public DateTime? CompletedDate { get; set; } // When it actually happened

    [MaxLength(50)]
    public string Status { get; set; } = "Scheduled"; // Scheduled, In Progress, Completed, Overdue, Skipped

    [MaxLength(100)]
    public string? CompletedBy { get; set; }

    [MaxLength(100)]
    public string? ReviewedBy { get; set; } // Who reviewed the results
    public DateTime? ReviewedDate { get; set; }

    // Results
    [MaxLength(50)]
    public string Result { get; set; } = "Pending"; // Pending, Pass, Fail, Partial, N/A
    public string? Findings { get; set; } // What was found
    public string? Notes { get; set; }

    // Evidence Links
    public string? EvidenceIds { get; set; } // Comma-separated IDs from EvidenceFile
    public int EvidenceCount { get; set; } = 0;

    // Issues/POA&Ms
    public bool IssuesIdentified { get; set; } = false;
    public int? POAMId { get; set; } // If findings resulted in a POA&M
    public virtual POAM? POAM { get; set; }

    // Metrics
    public int DaysOverdue { get; set; } = 0; // If completed late
    public TimeSpan? Duration { get; set; } // How long it took

    // Approval
    public bool RequiresApproval { get; set; } = false;

    [MaxLength(100)]
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovalDate { get; set; }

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

    // Helper Properties
    public string StatusBadgeVariant
    {
        get
        {
            return Status switch
            {
                "Completed" => "success",
                "In Progress" => "primary",
                "Overdue" => "danger",
                "Skipped" => "warning",
                "Scheduled" => "secondary",
                _ => "secondary"
            };
        }
    }

    public string ResultBadgeVariant
    {
        get
        {
            return Result switch
            {
                "Pass" => "success",
                "Fail" => "danger",
                "Partial" => "warning",
                "N/A" => "secondary",
                "Pending" => "secondary",
                _ => "secondary"
            };
        }
    }

    public bool IsOverdue => Status != "Completed" && Status != "Skipped" && ScheduledDate < DateTime.UtcNow;
}
