namespace Compliance_Tracker.Models;

/// <summary>
/// Link table between POAMs and Evidence Files
/// Allows POAMs to reference evidence stored in the Evidence Locker
/// </summary>
public class POAMEvidence
{
    public int Id { get; set; }

    // POAM Reference
    public int POAMId { get; set; }
    public virtual POAM? POAM { get; set; }

    // Evidence File Reference
    public int EvidenceFileId { get; set; }
    public virtual EvidenceFile? EvidenceFile { get; set; }

    // Link Metadata
    public string LinkType { get; set; } = "General"; // General, Evidence of Completion, Test Results, Mitigation, Screenshot, etc.
    public string? Notes { get; set; } // Why this evidence is linked to this POAM

    // Audit Trail
    public DateTime LinkedDate { get; set; } = DateTime.UtcNow;
    public string LinkedBy { get; set; } = string.Empty;
}
