namespace Compliance_Tracker.Models;

/// <summary>
/// Result of analyzing an import for protected rules.
/// Contains summary statistics and detailed protection information.
/// </summary>
public class ImportAnalysisResult
{
    /// <summary>
    /// Total number of rules in the import
    /// </summary>
    public int TotalRules { get; set; }

    /// <summary>
    /// Number of rules that are protected (have active STP or POAM)
    /// </summary>
    public int ProtectedRules { get; set; }

    /// <summary>
    /// Number of new rules not currently in STIGLibrary
    /// </summary>
    public int NewRules { get; set; }

    /// <summary>
    /// Number of rules safe to update (no protection)
    /// </summary>
    public int SafeToUpdateRules { get; set; }

    /// <summary>
    /// Detailed information about each protected rule
    /// </summary>
    public List<RuleProtectionInfo> ProtectedItems { get; set; } = new();

    /// <summary>
    /// Rules that have active STPs
    /// </summary>
    public int RulesWithActiveSTP { get; set; }

    /// <summary>
    /// Rules that have active POAMs
    /// </summary>
    public int RulesWithActivePOAM { get; set; }

    /// <summary>
    /// Whether admin override was used
    /// </summary>
    public bool AdminOverrideUsed { get; set; }

    /// <summary>
    /// User who performed the analysis/import
    /// </summary>
    public string? AnalyzedBy { get; set; }

    /// <summary>
    /// When the analysis was performed
    /// </summary>
    public DateTime AnalyzedDate { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Protection information for a single rule/vulnerability.
/// </summary>
public class RuleProtectionInfo
{
    /// <summary>
    /// The vulnerability ID (V-XXXXXX)
    /// </summary>
    public string VulnId { get; set; } = string.Empty;

    /// <summary>
    /// The rule ID (SV-XXXXXX_rule)
    /// </summary>
    public string RuleId { get; set; } = string.Empty;

    /// <summary>
    /// The rule title from the import
    /// </summary>
    public string RuleTitle { get; set; } = string.Empty;

    /// <summary>
    /// Severity level (high, medium, low)
    /// </summary>
    public string? Severity { get; set; }

    /// <summary>
    /// Whether this rule has an active STP test case
    /// </summary>
    public bool HasActiveSTP { get; set; }

    /// <summary>
    /// Information about active STPs protecting this rule
    /// </summary>
    public List<STPProtectionInfo> STPs { get; set; } = new();

    /// <summary>
    /// Whether this rule has an active POAM
    /// </summary>
    public bool HasActivePOAM { get; set; }

    /// <summary>
    /// POAM numbers protecting this rule
    /// </summary>
    public List<string> POAMNumbers { get; set; } = new();

    /// <summary>
    /// Human-readable explanation of why this rule is protected
    /// </summary>
    public string ProtectionReason { get; set; } = string.Empty;

    /// <summary>
    /// Whether the rule is protected by any mechanism
    /// </summary>
    public bool IsProtected => HasActiveSTP || HasActivePOAM;

    /// <summary>
    /// The benchmark this rule belongs to
    /// </summary>
    public string? BenchmarkId { get; set; }
}

/// <summary>
/// Information about an STP protecting a rule.
/// </summary>
public class STPProtectionInfo
{
    /// <summary>
    /// STP number (e.g., STP-2025-001)
    /// </summary>
    public string STPNumber { get; set; } = string.Empty;

    /// <summary>
    /// STP title
    /// </summary>
    public string STPTitle { get; set; } = string.Empty;

    /// <summary>
    /// Test case status (To Do, In Progress, In Review, Done, Blocked)
    /// </summary>
    public string TestStatus { get; set; } = string.Empty;

    /// <summary>
    /// If the STP test case is linked to a POAM
    /// </summary>
    public string? LinkedPOAMNumber { get; set; }

    /// <summary>
    /// Who is assigned to this test case
    /// </summary>
    public string? AssignedTo { get; set; }

    /// <summary>
    /// The STP ID for linking
    /// </summary>
    public int STPId { get; set; }

    /// <summary>
    /// The test case ID for linking
    /// </summary>
    public int TestCaseId { get; set; }
}

/// <summary>
/// Information about a POAM protecting a rule.
/// </summary>
public class POAMProtectionInfo
{
    /// <summary>
    /// POAM number (e.g., POAM-2025-001)
    /// </summary>
    public string POAMNumber { get; set; } = string.Empty;

    /// <summary>
    /// POAM title
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// POAM status (To Do, In Progress, In Review, Done, Blocked)
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Risk level (Critical, High, Medium, Low)
    /// </summary>
    public string RiskLevel { get; set; } = string.Empty;

    /// <summary>
    /// Scheduled completion date
    /// </summary>
    public DateTime? DueDate { get; set; }

    /// <summary>
    /// The POAM ID for linking
    /// </summary>
    public int POAMId { get; set; }
}
