namespace Compliance_Tracker.Models;

/// <summary>
/// Individual milestone/task within a POA&M
/// Represents specific actionable steps to remediate a security weakness
/// </summary>
public class Milestone
{
    public int Id { get; set; }

    // Link to parent POAM
    public int? POAMId { get; set; }
    public virtual POAM? POAM { get; set; }

    // Legacy: Link to ControlImplementation (for backwards compatibility - will be phased out)
    public int? ControlImplementationId { get; set; }
    public virtual ControlImplementation? ControlImplementation { get; set; }

    // Milestone details
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>
    /// Workflow status aligned with Task Board.
    /// Values: To Do, In Progress, In Review, Done, Blocked
    /// </summary>
    public string Status { get; set; } = "To Do";

    /// <summary>
    /// Resolution type when Status = "Done".
    /// Values: Completed, Cancelled, null (for non-Done statuses)
    /// </summary>
    public string? ResolutionType { get; set; }

    public int Priority { get; set; } = 3; // 1=Critical, 2=High, 3=Medium, 4=Low

    // Dates
    public DateTime? ScheduledStartDate { get; set; }
    public DateTime? ScheduledCompletionDate { get; set; }
    public DateTime? ActualStartDate { get; set; }
    public DateTime? ActualCompletionDate { get; set; }

    // Assignment
    public string? AssignedTo { get; set; } // Denormalized cache
    public string? AssignedToUserId { get; set; } // FK to ApplicationUser
    public virtual ApplicationUser? AssignedToUser { get; set; }
    public string? Team { get; set; } // Denormalized cache
    public int? AssignedToTeamId { get; set; } // FK to Team
    public virtual Team? AssignedToTeam { get; set; }

    // Completion notes
    public string? CompletionNotes { get; set; }

    // Dependencies
    public string? DependsOn { get; set; } // Comma-separated milestone IDs or descriptions
    public string? Blockers { get; set; }

    // Resources
    public decimal? EstimatedCost { get; set; }
    public decimal? ActualCost { get; set; }
    public string? ResourcesRequired { get; set; }

    // Audit trail
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    public string ModifiedBy { get; set; } = string.Empty;
}
