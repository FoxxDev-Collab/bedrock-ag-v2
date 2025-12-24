namespace Compliance_Tracker.Models;

/// <summary>
/// Risk assessment for a specific CCI at a site
/// </summary>
public class CCIAssessment
{
    public int Id { get; set; }

    // Identification
    public string CCINumber { get; set; } = string.Empty;
    public string ControlId { get; set; } = string.Empty; // e.g., AC-2
    public int SiteId { get; set; }
    public virtual Site? Site { get; set; }

    // Compliance Status
    public string Status { get; set; } = "Not Assessed"; // Not Assessed, Compliant, Non-Compliant, Not-Applicable, Inherited

    // CIA Triad
    public bool AffectsConfidentiality { get; set; }
    public bool AffectsIntegrity { get; set; }
    public bool AffectsAvailability { get; set; }

    // Risk Assessment
    public string? RiskAssessmentNotes { get; set; } // Large text field for risk assessment steps

    // Audit trail
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    public string ModifiedBy { get; set; } = string.Empty;
}

/// <summary>
/// Overall control status at a site (auto-calculated from CCIs)
/// </summary>
public class ControlStatus
{
    public int Id { get; set; }

    public string ControlId { get; set; } = string.Empty;
    public int SiteId { get; set; }
    public virtual Site? Site { get; set; }

    // Overall status - automatically set to lowest CCI status
    public string Status { get; set; } = "Not Assessed"; // Not Assessed, Compliant, Non-Compliant, Not-Applicable, Inherited

    // Can also be manually overridden
    public bool IsManualOverride { get; set; }
    public string? OverrideReason { get; set; }

    // Audit trail
    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    public string ModifiedBy { get; set; } = string.Empty;
}
