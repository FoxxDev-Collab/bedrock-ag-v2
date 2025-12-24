namespace Compliance_Tracker.Models;

/// <summary>
/// Security Test Plan - NIST control-first testing approach
/// Organizes testing by controls, then CCIs, then related STIGs
/// </summary>
public class SecurityTestPlan
{
    public int Id { get; set; }

    // Identification
    public string STPNumber { get; set; } = string.Empty; // STP-2025-001
    public string Title { get; set; } = string.Empty;
    public int SiteId { get; set; }
    public virtual Site? Site { get; set; }
    public int AssetId { get; set; }
    public virtual Asset? Asset { get; set; }

    // Scope and Objectives
    public string TestObjective { get; set; } = string.Empty; // What we're trying to validate
    public string TestEnvironment { get; set; } = "Production"; // Production, Test, Dev, Lab

    // Schedule
    public DateTime? TestingPeriodStart { get; set; }
    public DateTime? TestingPeriodEnd { get; set; }

    // Status Tracking - Unified Task Board Workflow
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

    public int PercentComplete { get; set; } = 0;

    // Assignment and Review
    public string? CreatedBy { get; set; } // ISSO who created it
    public string? ReviewedBy { get; set; } // ISSO/ISSM who reviews results
    public string? ApprovedBy { get; set; } // Optional AO approval
    public DateTime? ReviewDate { get; set; }
    public DateTime? ApprovalDate { get; set; }

    // Notes and Documentation
    public string? Notes { get; set; }
    public string? ReviewNotes { get; set; }

    // Audit Trail
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    public string ModifiedBy { get; set; } = string.Empty;

    // Navigation Properties
    public virtual ICollection<STPControlScope> ControlScopes { get; set; } = new List<STPControlScope>();
    public virtual ICollection<STPTestCase> TestCases { get; set; } = new List<STPTestCase>();
    public virtual ICollection<STPActivityLog> ActivityLogs { get; set; } = new List<STPActivityLog>();
}

/// <summary>
/// Summary of test coverage for each NIST control in the STP
/// </summary>
public class STPControlScope
{
    public int Id { get; set; }
    public int STPId { get; set; }
    public virtual SecurityTestPlan? STP { get; set; }

    // Control Information
    public string ControlId { get; set; } = string.Empty; // AC-2, SC-7, etc.
    public string ControlName { get; set; } = string.Empty;
    public string ControlFamily { get; set; } = string.Empty; // AC, SC, etc.

    // Statistics (calculated from test cases)
    public int TotalCCIs { get; set; }
    public int TotalTestCases { get; set; }
    public int PassedTestCases { get; set; }
    public int FailedTestCases { get; set; }
    public int InProgressTestCases { get; set; }
    public int NotStartedTestCases { get; set; }
    public int NotApplicableTestCases { get; set; }

    // Completion
    public int CompletionPercentage { get; set; }
}

/// <summary>
/// Individual test case for a specific CCI
/// One test case per CCI, with links to all related STIGs
/// </summary>
public class STPTestCase
{
    public int Id { get; set; }
    public int STPId { get; set; }
    public virtual SecurityTestPlan? STP { get; set; }

    // Control and CCI Information (for grouping/display)
    public string ControlId { get; set; } = string.Empty; // For grouping (AC-2, SC-7)
    public string CCINumber { get; set; } = string.Empty; // CCI-000015, etc.
    public string CCIDefinition { get; set; } = string.Empty;

    // STIG Vulnerability Information (ONE test case per vulnerability)
    public string VulnId { get; set; } = string.Empty; // V-220697, etc.
    public string? RuleId { get; set; } // SV-220697r569187_rule
    public string? VulnTitle { get; set; } // STIG title/description
    public string? Severity { get; set; } // high, medium, low

    // Link to AssetFinding (for real-time compliance updates)
    public int FindingId { get; set; }
    public virtual AssetFinding? Finding { get; set; }

    // Test Planning
    public string TestMethod { get; set; } = "Examine"; // Examine, Interview, Test, Automated
    public string? TestProcedure { get; set; } // Step-by-step how to test this CCI
    public string? ExpectedResult { get; set; } // What should happen if compliant

    // Test Execution - Unified Task Board Workflow
    /// <summary>
    /// Workflow status aligned with Task Board.
    /// Values: To Do, In Progress, In Review, Done, Blocked
    /// </summary>
    public string TestStatus { get; set; } = "To Do";

    /// <summary>
    /// Test result when TestStatus = "Done".
    /// Values: Pass, Fail, Not Applicable, null (for non-Done statuses)
    /// </summary>
    public string? TestResult { get; set; }

    public string? AssignedTo { get; set; } // Team member (nullable - open assignment) - denormalized cache
    public string? AssignedToUserId { get; set; } // FK to ApplicationUser
    public virtual ApplicationUser? AssignedToUser { get; set; }
    public int? AssignedToTeamId { get; set; } // FK to Team
    public virtual Team? AssignedToTeam { get; set; }
    public DateTime? TestDate { get; set; }
    public string? TestedBy { get; set; }
    public string? ActualResult { get; set; } // What actually happened
    public string? Notes { get; set; }

    // If Failed
    public string? RecommendedAction { get; set; }
    public bool POAMCreated { get; set; }
    public int? POAMId { get; set; } // Link to POAM if created
    public virtual POAM? POAM { get; set; }

    // Evidence
    public bool HasEvidence { get; set; }
    public virtual ICollection<STPEvidence> Evidence { get; set; } = new List<STPEvidence>();
    public virtual ICollection<STPTestCaseEvidence> EvidenceLinks { get; set; } = new List<STPTestCaseEvidence>();

    // Audit Trail
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    public string ModifiedBy { get; set; } = string.Empty;
}

/// <summary>
/// Evidence and documentation for test cases
/// </summary>
public class STPEvidence
{
    public int Id { get; set; }
    public int STPTestCaseId { get; set; }
    public virtual STPTestCase? STPTestCase { get; set; }

    public string FileName { get; set; } = string.Empty;
    public string? FileDescription { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty; // Screenshot, Log, Configuration, Document, etc.
    public long FileSize { get; set; }

    public DateTime UploadedDate { get; set; } = DateTime.UtcNow;
    public string UploadedBy { get; set; } = string.Empty;
}

/// <summary>
/// Activity log for collaboration and audit trail
/// </summary>
public class STPActivityLog
{
    public int Id { get; set; }
    public int STPId { get; set; }
    public virtual SecurityTestPlan? STP { get; set; }

    public string ActivityType { get; set; } = string.Empty; // Created, ControlAdded, TestAssigned, TestCompleted, ReviewRequested, Approved, etc.
    public string Description { get; set; } = string.Empty;
    public string? RelatedData { get; set; } // JSON for additional context

    public string PerformedBy { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
