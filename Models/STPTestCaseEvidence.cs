namespace Compliance_Tracker.Models;

/// <summary>
/// Link table between STP Test Cases and Evidence Files
/// Allows test cases to reference evidence stored in the Evidence Locker
/// </summary>
public class STPTestCaseEvidence
{
    public int Id { get; set; }

    // STP Test Case Reference
    public int STPTestCaseId { get; set; }
    public virtual STPTestCase? STPTestCase { get; set; }

    // Evidence File Reference
    public int EvidenceFileId { get; set; }
    public virtual EvidenceFile? EvidenceFile { get; set; }

    // Link Metadata
    public string LinkType { get; set; } = "General"; // General, Test Results, Screenshot, Log, Configuration, etc.
    public string? Notes { get; set; } // Why this evidence is linked to this test case

    // Audit Trail
    public DateTime LinkedDate { get; set; } = DateTime.UtcNow;
    public string LinkedBy { get; set; } = string.Empty;
}
