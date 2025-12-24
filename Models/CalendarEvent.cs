namespace Compliance_Tracker.Models;

/// <summary>
/// Calendar Event - Unified calendar system for all compliance activities
/// Supports POA&M milestones, STP dates, document reviews, training, assessments, and custom events
/// </summary>
public class CalendarEvent
{
    public int Id { get; set; }

    // Event Identification
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public CalendarEventType EventType { get; set; }
    public string EventCategory { get; set; } = string.Empty; // "POA&M", "STP", "Document", "Training", "Assessment", "Custom"

    // Date & Time
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsAllDay { get; set; } = true;
    public string? TimeZone { get; set; } // For future time zone support

    // Recurrence Support
    public bool IsRecurring { get; set; } = false;
    public string? RecurrencePattern { get; set; } // "Daily", "Weekly", "Monthly", "Yearly"
    public int? RecurrenceInterval { get; set; } // Every N days/weeks/months
    public DateTime? RecurrenceEndDate { get; set; }
    public string? RecurrenceDaysOfWeek { get; set; } // Comma-separated: "Monday,Wednesday,Friday"

    // Visual Styling
    public string Color { get; set; } = "#3b82f6"; // Default blue color
    public string? Icon { get; set; } // Lucide icon name

    // Related Entities (nullable - not all events link to entities)
    public int? POAMId { get; set; }
    public virtual POAM? POAM { get; set; }

    public int? STPId { get; set; }
    public virtual SecurityTestPlan? STP { get; set; }

    public int? DocumentId { get; set; }
    public virtual Document? Document { get; set; }

    public int? ConMonActivityId { get; set; }
    public virtual ConMonActivity? ConMonActivity { get; set; }

    // Event Status
    public string Status { get; set; } = "Scheduled"; // Scheduled, Completed, Cancelled, Overdue
    public bool IsCompleted { get; set; } = false;
    public DateTime? CompletedDate { get; set; }
    public string? CompletionNotes { get; set; }

    // Notifications & Reminders
    public bool SendReminder { get; set; } = true;
    public int? ReminderDaysBefore { get; set; } = 7;
    public DateTime? LastReminderSent { get; set; }

    // Participants
    public string? AssignedTo { get; set; } // Username or comma-separated list
    public string? Attendees { get; set; } // Comma-separated usernames

    // Location & Resources
    public string? Location { get; set; }
    public string? MeetingUrl { get; set; }
    public string? Resources { get; set; }

    // Priority
    public string Priority { get; set; } = "Medium"; // Low, Medium, High, Critical

    // Audit Trail
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    public string ModifiedBy { get; set; } = string.Empty;

    // Soft Delete
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedDate { get; set; }
    public string? DeletedBy { get; set; }

    // Helper Properties
    public string StatusBadgeVariant
    {
        get
        {
            return Status switch
            {
                "Completed" => "success",
                "Cancelled" => "secondary",
                "Overdue" => "danger",
                "In Progress" => "warning",
                _ => "primary"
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

    public bool IsOverdue => !IsCompleted && StartDate < DateTime.UtcNow;

    public string FormattedDateRange
    {
        get
        {
            if (IsAllDay)
            {
                if (EndDate.HasValue && EndDate.Value.Date != StartDate.Date)
                {
                    return $"{StartDate:MMM dd} - {EndDate.Value:MMM dd, yyyy}";
                }
                return StartDate.ToString("MMMM dd, yyyy");
            }
            else
            {
                if (EndDate.HasValue)
                {
                    return $"{StartDate:MMM dd, yyyy h:mm tt} - {EndDate.Value:h:mm tt}";
                }
                return StartDate.ToString("MMMM dd, yyyy h:mm tt");
            }
        }
    }
}

/// <summary>
/// Calendar Event Types - Categorizes different types of compliance events
/// </summary>
public enum CalendarEventType
{
    // POA&M Related
    POAMMilestone,
    POAMDueDate,
    POAMReview,

    // STP Related
    STPScheduled,
    STPCompleted,
    STPRetest,

    // Document Related
    DocumentReview,
    DocumentExpiration,
    DocumentApproval,

    // Training & Certifications
    Training,
    CertificationExpiration,
    CertificationRenewal,

    // Assessments & Audits
    SecurityAssessment,
    VulnerabilityScan,
    PenetrationTest,
    ComplianceAudit,
    InternalAudit,
    ExternalAudit,

    // Incident Response
    IncidentResponseDrill,
    TabletopExercise,
    DisasterRecoveryTest,

    // Maintenance & Operations
    SystemMaintenance,
    PatchingSchedule,
    BackupVerification,

    // Meetings & Reviews
    Meeting,
    StatusReview,
    ExecutiveReview,
    ChangeControlBoard,

    // Deadlines & Milestones
    Deadline,
    Milestone,
    Deliverable,

    // Continuous Monitoring
    ContinuousMonitoring,
    MonitoringAssessment,
    MonitoringReview,

    // Custom
    Custom,
    Other
}
