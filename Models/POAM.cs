namespace Compliance_Tracker.Models;

/// <summary>
/// Plan of Action and Milestones - Professional ATO Package Standard
/// Represents a formal remediation plan for security weaknesses or non-compliant controls
/// </summary>
public class POAM
{
    public int Id { get; set; }

    // Identification
    public string POAMNumber { get; set; } = string.Empty; // e.g., POAM-2025-001
    public string Title { get; set; } = string.Empty;
    public int SiteId { get; set; }
    public virtual Site? Site { get; set; }

    // Control References
    public string ControlId { get; set; } = string.Empty; // NIST control (e.g., AC-2, SC-7)
    public string? CCIReferences { get; set; } // Comma-separated CCI numbers
    public string? VulnerabilityIds { get; set; } // Comma-separated Vuln IDs from STIGs

    // Weakness/Finding Description
    public string WeaknessDescription { get; set; } = string.Empty; // What is wrong/non-compliant
    public string WeaknessSource { get; set; } = "Manual"; // Manual, STIG Scan, Assessment, Audit, Penetration Test

    // Risk Assessment (ATO Package Required)
    public string RiskLevel { get; set; } = "Medium"; // Critical, High, Medium, Low
    public string Likelihood { get; set; } = "Medium"; // Very High, High, Medium, Low, Very Low
    public string Impact { get; set; } = "Medium"; // Very High, High, Medium, Low, Very Low
    public string RiskAssessment { get; set; } = string.Empty; // Detailed risk analysis
    public bool AffectsConfidentiality { get; set; }
    public bool AffectsIntegrity { get; set; }
    public bool AffectsAvailability { get; set; }

    // Mitigation Strategy
    public string MitigationStrategy { get; set; } = string.Empty; // How we will fix it
    public string MitigationType { get; set; } = "Remediation"; // Remediation, Risk Acceptance, Mitigation, Transfer
    public string? TemporaryMitigations { get; set; } // Compensating controls in place
    public string? ResourcesRequired { get; set; } // Personnel, budget, tools needed

    // Schedule (Project Timeline)
    public DateTime? ScheduledStartDate { get; set; }
    public DateTime? ScheduledCompletionDate { get; set; }
    public DateTime? ActualStartDate { get; set; }
    public DateTime? ActualCompletionDate { get; set; }
    public DateTime? ExtensionRequestDate { get; set; }
    public string? ExtensionJustification { get; set; }

    // Status Tracking - Unified Task Board Workflow
    /// <summary>
    /// Workflow status aligned with Task Board.
    /// Values: To Do, In Progress, In Review, Done, Blocked
    /// </summary>
    public string Status { get; set; } = "To Do";

    /// <summary>
    /// Resolution type when Status = "Done".
    /// Values: Completed, Risk Accepted, False Positive, Cancelled, null (for non-Done statuses)
    /// </summary>
    public string? ResolutionType { get; set; }

    /// <summary>
    /// Auto-calculated progress based on milestone completion.
    /// Returns (CompletedMilestones / TotalMilestones) * 100.
    /// Returns 0 if no milestones exist.
    /// </summary>
    public int PercentComplete
    {
        get
        {
            if (Milestones == null || !Milestones.Any())
                return 0;

            var totalMilestones = Milestones.Count;
            var completedMilestones = Milestones.Count(m => m.Status == "Done");

            return totalMilestones > 0 ? (int)Math.Round((double)completedMilestones / totalMilestones * 100) : 0;
        }
    }

    public string? StatusComments { get; set; }
    public DateTime? LastReviewDate { get; set; }
    public string? ReviewedBy { get; set; }

    // Assignment and Accountability
    public string? AssignedTo { get; set; } // Individual or team assigned to work on this POAM (denormalized cache)
    public string? AssignedToUserId { get; set; } // FK to ApplicationUser
    public virtual ApplicationUser? AssignedToUser { get; set; }
    public int? AssignedToTeamId { get; set; } // FK to Team
    public virtual Team? AssignedToTeam { get; set; }

    // Cost Tracking
    public decimal? EstimatedCost { get; set; }
    public decimal? ActualCost { get; set; }
    public string? CostJustification { get; set; }

    // Dependencies and Blockers
    public string? Dependencies { get; set; } // What must happen first
    public string? Blockers { get; set; } // What's preventing progress
    public string? RelatedPOAMs { get; set; } // Comma-separated POAM IDs

    // Evidence and Documentation
    public string? EvidenceOfCompletion { get; set; } // How we'll prove it's fixed
    public string? CompletionNotes { get; set; }
    public string? ClosureJustification { get; set; }

    // Test and Validation
    public string? TestPlan { get; set; } // How to verify the fix works
    public string? TestResults { get; set; }
    public DateTime? TestDate { get; set; }
    public string? TestedBy { get; set; }

    // ATO Package Metadata
    public string? ATOPackageVersion { get; set; } // Which ATO package version this belongs to
    public DateTime? SubmittedToAO { get; set; } // When submitted to Authorizing Official
    public DateTime? ApprovedByAO { get; set; } // When AO approved closure
    public string? AOComments { get; set; }

    // Audit Trail
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    public string ModifiedBy { get; set; } = string.Empty;

    // Navigation Properties
    public virtual ICollection<Milestone> Milestones { get; set; } = new List<Milestone>();
    public virtual ICollection<POAMComment> Comments { get; set; } = new List<POAMComment>();
    public virtual ICollection<POAMAttachment> Attachments { get; set; } = new List<POAMAttachment>();
    public virtual ICollection<POAMEvidence> EvidenceLinks { get; set; } = new List<POAMEvidence>();

    /// <summary>
    /// Normalized vulnerability links (replaces comma-separated VulnerabilityIds)
    /// </summary>
    public virtual ICollection<POAMVulnerability> LinkedVulnerabilities { get; set; } = new List<POAMVulnerability>();
}

/// <summary>
/// Comments/Updates on a POAM for audit trail and collaboration
/// </summary>
public class POAMComment
{
    public int Id { get; set; }
    public int POAMId { get; set; }
    public virtual POAM? POAM { get; set; }

    public string CommentText { get; set; } = string.Empty;
    public string CommentType { get; set; } = "General"; // General, Status Update, Risk Update, Escalation, AO Response

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;
}

/// <summary>
/// Attachments/Evidence for POAMs
/// </summary>
public class POAMAttachment
{
    public int Id { get; set; }
    public int POAMId { get; set; }
    public virtual POAM? POAM { get; set; }

    public string FileName { get; set; } = string.Empty;
    public string? FileDescription { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty; // Evidence, Test Results, Approval, Screenshot, etc.
    public long FileSize { get; set; }

    public DateTime UploadedDate { get; set; } = DateTime.UtcNow;
    public string UploadedBy { get; set; } = string.Empty;
}

/// <summary>
/// DTO for user selection in dropdowns
/// </summary>
public class UserDto
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
}
