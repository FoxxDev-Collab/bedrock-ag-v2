using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

/// <summary>
/// Continuous Monitoring Requirement - Defines monitoring for a specific control
/// Based on control catalog requirements (e.g., CA-2: assess annually, RA-5: scan monthly)
/// </summary>
public class ConMonRequirement
{
    public int Id { get; set; }

    // Links
    public int ConMonStrategyId { get; set; }
    public virtual ConMonStrategy? ConMonStrategy { get; set; }

    [Required]
    [MaxLength(50)]
    public string ControlId { get; set; } = string.Empty; // e.g., "CA-2", "RA-5"

    [MaxLength(20)]
    public string? CCINumber { get; set; } // Optional link to specific CCI

    // Optional: Link to ControlImplementation for RMF Monitor step
    public int? ControlImplementationId { get; set; }
    public virtual ControlImplementation? ControlImplementation { get; set; }

    // Requirement Details
    [Required]
    [MaxLength(200)]
    public string RequirementName { get; set; } = string.Empty; // "Security Assessment", "Vuln Scan", "Control Review"

    public string? RequirementDescription { get; set; } // Detailed description from catalog

    // Monitoring Type (Based on NIST Assessment Methods)
    public MonitoringType MonitoringType { get; set; } // Assessment, Scan, Review, Test, Audit
    public AssessmentMethod AssessmentMethod { get; set; } // Examine, Interview, Test (NIST 800-53A)

    // Frequency & Scheduling
    public MonitoringFrequency Frequency { get; set; } // Daily, Weekly, Monthly, Quarterly, Annual, OnChange
    public int FrequencyIntervalDays { get; set; } // Numeric representation
    public DateTime? StartDate { get; set; } // When monitoring begins
    public DateTime? NextDueDate { get; set; } // Calculated next due date

    // Continuous or Event-Based
    public bool IsContinuous { get; set; } = false; // True for real-time monitoring (SI-4)
    public bool IsEventTriggered { get; set; } = false; // True for "on change" monitoring

    [MaxLength(500)]
    public string? TriggerConditions { get; set; } // Description of what triggers monitoring

    // Evidence Requirements
    [MaxLength(500)]
    public string? RequiredEvidenceTypes { get; set; } // "Scan Report, Assessment Report, Interview Notes"
    public bool RequiresEvidence { get; set; } = true;
    public int? MinimumEvidenceCount { get; set; } = 1;

    // Assignment
    [MaxLength(100)]
    public string? AssignedTo { get; set; } // Username or role

    [MaxLength(100)]
    public string? ResponsibleRole { get; set; } // ISSM, ISSO, Auditor, Admin

    // Auto-Calendar Creation
    public bool AutoCreateCalendarEvent { get; set; } = true;
    public CalendarEventType CalendarEventType { get; set; } = CalendarEventType.ContinuousMonitoring;

    [MaxLength(20)]
    public string? CalendarEventColor { get; set; }
    public int? ReminderDaysBefore { get; set; } = 7;

    // Criticality
    [MaxLength(20)]
    public string Priority { get; set; } = "Medium"; // Low, Medium, High, Critical
    public bool IsMandatory { get; set; } = true; // Can monitoring be skipped?

    // Status
    public bool IsActive { get; set; } = true;

    [MaxLength(50)]
    public string Status { get; set; } = "Active"; // Active, Suspended, Completed

    [MaxLength(500)]
    public string? SuspensionReason { get; set; }

    // Metrics
    public int CompletionCount { get; set; } = 0; // How many times completed
    public DateTime? LastCompletedDate { get; set; }

    [MaxLength(100)]
    public string? LastCompletedBy { get; set; }
    public int OverdueCount { get; set; } = 0; // How many times was it overdue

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
    public virtual ICollection<ConMonActivity> Activities { get; set; } = new List<ConMonActivity>();

    // Helper Properties
    public string StatusBadgeVariant
    {
        get
        {
            return Status switch
            {
                "Active" => "success",
                "Suspended" => "warning",
                "Completed" => "secondary",
                _ => "secondary"
            };
        }
    }

    public string PriorityBadgeVariant
    {
        get
        {
            return Priority switch
            {
                "Critical" => "danger",
                "High" => "warning",
                "Medium" => "primary",
                "Low" => "secondary",
                _ => "secondary"
            };
        }
    }

    public bool IsOverdue => IsActive && NextDueDate.HasValue && NextDueDate.Value < DateTime.UtcNow;

    public string FrequencyDisplay
    {
        get
        {
            return Frequency switch
            {
                MonitoringFrequency.Continuous => "Continuous",
                MonitoringFrequency.Daily => "Daily",
                MonitoringFrequency.Weekly => "Weekly",
                MonitoringFrequency.Monthly => "Monthly",
                MonitoringFrequency.Quarterly => "Quarterly",
                MonitoringFrequency.SemiAnnual => "Semi-Annual",
                MonitoringFrequency.Annual => "Annual",
                MonitoringFrequency.Biennial => "Biennial",
                MonitoringFrequency.Triennial => "Triennial",
                MonitoringFrequency.OnChange => "On Change",
                MonitoringFrequency.Custom => $"Every {FrequencyIntervalDays} days",
                _ => "Unknown"
            };
        }
    }
}

// Enums
public enum MonitoringType
{
    SecurityAssessment,      // CA-2: Formal security assessment
    VulnerabilityScan,       // RA-5: Automated vulnerability scanning
    ConfigurationReview,     // CM-6: Review configuration settings
    LogReview,               // AU-6: Review audit logs
    AccessReview,            // AC-2: Review user accounts/permissions
    IncidentReview,          // IR-4: Review security incidents
    PlanReview,              // PL-2: Review security plans
    PerformanceMonitoring,   // SI-4: Real-time system monitoring
    ComplianceAudit,         // CA-7: Overall compliance check
    PenetrationTest,         // CA-8: Penetration testing
    BackupVerification,      // CP-9: Verify backups
    ContingencyTest,         // CP-4: Test contingency plans
    TrainingCompletion,      // AT-2: Verify training completion
    PatchManagement,         // SI-2: Verify patches applied
    ChangeControl,           // CM-3: Review change requests
    Custom                   // User-defined monitoring
}

public enum AssessmentMethod
{
    Examine,      // Review documents, configs, logs
    Interview,    // Talk to personnel
    Test,         // Hands-on testing
    Automated,    // Automated scanning/monitoring
    Hybrid        // Combination of methods
}

public enum MonitoringFrequency
{
    Continuous,   // Real-time (SI-4)
    Daily,
    Weekly,
    Monthly,
    Quarterly,
    SemiAnnual,
    Annual,
    Biennial,     // Every 2 years
    Triennial,    // Every 3 years (CA-2 for moderate systems)
    OnChange,     // Event-triggered
    Custom
}
