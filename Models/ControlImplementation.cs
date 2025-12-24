namespace Compliance_Tracker.Models;

/// <summary>
/// Tracks implementation status and RMF process for a NIST control at a site
/// </summary>
public class ControlImplementation
{
    public int Id { get; set; }

    // Control identification
    public string ControlId { get; set; } = string.Empty;
    public int SiteId { get; set; }
    public virtual Site? Site { get; set; }

    // RMF Steps
    public string CategorizeStatus { get; set; } = "Not Started"; // Not Started, In Progress, Complete
    public string SelectStatus { get; set; } = "Not Started";
    public string ImplementStatus { get; set; } = "Not Started";
    public string AssessStatus { get; set; } = "Not Started";
    public string AuthorizeStatus { get; set; } = "Not Started";
    public string MonitorStatus { get; set; } = "Not Started";

    // Overall status
    public string ImplementationStatus { get; set; } = "Not Implemented"; // Not Implemented, Planned, Partially Implemented, Implemented, Not Applicable
    public string ComplianceStatus { get; set; } = "Unknown"; // Unknown, Compliant, Non-Compliant, Not Applicable

    // Implementation details
    public string? ImplementationDescription { get; set; }
    public string? ResponsibleParty { get; set; }
    public DateTime? TargetCompletionDate { get; set; }
    public DateTime? ActualCompletionDate { get; set; }

    // Assessment details
    public string? AssessmentMethod { get; set; } // Examine, Interview, Test
    public DateTime? LastAssessmentDate { get; set; }
    public string? AssessmentFindings { get; set; }
    public string? Assessor { get; set; }

    // POA&M tracking
    public bool HasPOAM { get; set; }
    public string? POAMDescription { get; set; }
    public DateTime? POAMDueDate { get; set; }

    // Audit trail
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    public string ModifiedBy { get; set; } = string.Empty;

    // Notes and documentation
    public string? Notes { get; set; }
    public virtual ICollection<ControlEvidence> Evidence { get; set; } = new List<ControlEvidence>();
    public virtual ICollection<Milestone> Milestones { get; set; } = new List<Milestone>();
}

/// <summary>
/// Evidence and documentation for control implementation
/// </summary>
public class ControlEvidence
{
    public int Id { get; set; }
    public int ControlImplementationId { get; set; }
    public virtual ControlImplementation? ControlImplementation { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string EvidenceType { get; set; } = "Document"; // Document, Screenshot, Log, Configuration, Other
    public string? FilePath { get; set; }
    public string? URL { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;
}
