using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

/// <summary>
/// Comparison between two scan results for the same asset
/// </summary>
public class ScanComparisonModel
{
    public AssetScan? OlderScan { get; set; }
    public AssetScan? NewerScan { get; set; }
    public Asset? Asset { get; set; }
    public List<FindingComparison> FindingComparisons { get; set; } = new();
    
    // Summary statistics
    public int TotalFindings { get; set; }
    public int Improved { get; set; } // fail -> pass
    public int Degraded { get; set; } // pass -> fail
    public int New { get; set; } // Not in older scan
    public int Removed { get; set; } // Not in newer scan
    public int Unchanged { get; set; }
    
    // Severity breakdown of changes
    public int CriticalChanged { get; set; }
    public int HighChanged { get; set; }
    public int MediumChanged { get; set; }
    public int LowChanged { get; set; }
}

/// <summary>
/// Comparison of a single finding between two scans
/// </summary>
public class FindingComparison
{
    public string? VulnId { get; set; }
    public string? RuleId { get; set; }
    public string? RuleTitle { get; set; }
    public string? Severity { get; set; }
    public string? CAT { get; set; }
    
    public AssetFinding? OlderFinding { get; set; }
    public AssetFinding? NewerFinding { get; set; }
    
    public ComparisonStatus Status { get; set; }
    public string? ChangeDescription { get; set; }
    
    // Optional STIG Library reference
    public STIGLibrary? STIGData { get; set; }
}

public enum ComparisonStatus
{
    Improved,     // fail -> pass or notchecked -> pass
    Degraded,     // pass -> fail or pass -> notchecked
    New,          // Not in older scan
    Removed,      // Not in newer scan
    Unchanged,    // Same result in both
    Modified      // Other changes (message, metadata)
}

/// <summary>
/// Comparison between two versions of the same STIG benchmark
/// </summary>
public class BenchmarkComparisonModel
{
    public Benchmark? OlderBenchmark { get; set; }
    public Benchmark? NewerBenchmark { get; set; }
    public List<RuleComparison> RuleComparisons { get; set; } = new();
    
    // Summary statistics
    public int TotalRulesOlder { get; set; }
    public int TotalRulesNewer { get; set; }
    public int AddedRules { get; set; }
    public int RemovedRules { get; set; }
    public int ModifiedRules { get; set; }
    public int UnchangedRules { get; set; }
    
    // Severity changes
    public int SeverityUpgrades { get; set; } // low/medium -> high
    public int SeverityDowngrades { get; set; } // high -> medium/low
    
    // Content changes
    public int CheckContentChanged { get; set; }
    public int FixTextChanged { get; set; }
    public int DescriptionChanged { get; set; }
}

/// <summary>
/// Comparison of a single STIG rule between two benchmark versions
/// </summary>
public class RuleComparison
{
    public string VulnId { get; set; } = string.Empty;
    public string RuleId { get; set; } = string.Empty;
    public string RuleTitle { get; set; } = string.Empty;
    
    public STIGLibrary? OlderRule { get; set; }
    public STIGLibrary? NewerRule { get; set; }
    
    public RuleComparisonStatus Status { get; set; }
    public List<string> Changes { get; set; } = new();
    
    // Specific change flags
    public bool SeverityChanged { get; set; }
    public bool CATChanged { get; set; }
    public bool CheckContentChanged { get; set; }
    public bool FixTextChanged { get; set; }
    public bool VulnDiscussionChanged { get; set; }
    public bool CCIChanged { get; set; }
}

public enum RuleComparisonStatus
{
    Added,
    Removed,
    Modified,
    Unchanged
}

/// <summary>
/// Historical trending data for an asset across multiple scans
/// </summary>
public class ScanTrendAnalysis
{
    public Asset? Asset { get; set; }
    public List<ScanSnapshot> Snapshots { get; set; } = new();
    public Dictionary<string, List<DataPoint>> TrendData { get; set; } = new();
    
    // Overall trends
    public TrendDirection ComplianceTrend { get; set; }
    public TrendDirection CriticalFindingsTrend { get; set; }
    public TrendDirection OpenFindingsTrend { get; set; }
}

public class ScanSnapshot
{
    public DateTime ScanDate { get; set; }
    public int TotalFindings { get; set; }
    public int PassCount { get; set; }
    public int FailCount { get; set; }
    public int NotCheckedCount { get; set; }
    public int CATICount { get; set; }
    public int CATIICount { get; set; }
    public int CATIIICount { get; set; }
    public double CompliancePercentage { get; set; }
}

public class DataPoint
{
    public DateTime Date { get; set; }
    public decimal Value { get; set; }
    public string? Label { get; set; }
}

public enum TrendDirection
{
    Improving,
    Declining,
    Stable,
    Insufficient // Not enough data
}

/// <summary>
/// Benchmark version history with comparison capabilities
/// </summary>
public class BenchmarkVersionHistory
{
    public string BenchmarkId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<BenchmarkVersionInfo> Versions { get; set; } = new();
    public BenchmarkVersionInfo? CurrentVersion { get; set; }
}

public class BenchmarkVersionInfo
{
    public int Id { get; set; }
    public string Version { get; set; } = string.Empty;
    public string? Release { get; set; }
    public DateTime? BenchmarkDate { get; set; }
    public DateTime ImportDate { get; set; }
    public string? ImportedBy { get; set; }
    public bool IsCurrent { get; set; }
    public int TotalRules { get; set; }
    public int RulesAddedSincePrevious { get; set; }
    public int RulesRemovedSincePrevious { get; set; }
    public int RulesModifiedSincePrevious { get; set; }
}

/// <summary>
/// Filter options for comparisons
/// </summary>
public class ComparisonFilterOptions
{
    public bool ShowOnlyChanges { get; set; } = true;
    public bool ShowAdded { get; set; } = true;
    public bool ShowRemoved { get; set; } = true;
    public bool ShowModified { get; set; } = true;
    public bool ShowUnchanged { get; set; } = false;

    public List<string> Severities { get; set; } = new();
    public List<string> Categories { get; set; } = new();
    public string? SearchTerm { get; set; }
}

/// <summary>
/// Comparison between two checklists (point-in-time snapshots)
/// Can compare same asset at different times, or different assets with same STIG
/// </summary>
public class ChecklistComparisonModel
{
    public Asset? LeftAsset { get; set; }
    public Asset? RightAsset { get; set; }
    public string? BenchmarkId { get; set; }
    public string? BenchmarkTitle { get; set; }

    // Scan dates being compared
    public DateTime? LeftScanDate { get; set; }
    public DateTime? RightScanDate { get; set; }
    public string? LeftLabel { get; set; }
    public string? RightLabel { get; set; }

    public List<ChecklistFindingComparison> FindingComparisons { get; set; } = new();

    // Summary statistics
    public int TotalFindings { get; set; }
    public int MatchingResults { get; set; }
    public int DifferentResults { get; set; }
    public int OnlyInLeft { get; set; }
    public int OnlyInRight { get; set; }

    // Status breakdown
    public int LeftPassCount { get; set; }
    public int LeftFailCount { get; set; }
    public int LeftNotCheckedCount { get; set; }
    public int RightPassCount { get; set; }
    public int RightFailCount { get; set; }
    public int RightNotCheckedCount { get; set; }

    // Severity breakdown of differences
    public int CATIDifferences { get; set; }
    public int CATIIDifferences { get; set; }
    public int CATIIIDifferences { get; set; }
}

/// <summary>
/// Comparison of a single finding between two checklists
/// </summary>
public class ChecklistFindingComparison
{
    public string? VulnId { get; set; }
    public string? RuleId { get; set; }
    public string? RuleTitle { get; set; }
    public string? Severity { get; set; }
    public string? CAT { get; set; }

    public AssetFinding? LeftFinding { get; set; }
    public AssetFinding? RightFinding { get; set; }

    public ChecklistComparisonStatus Status { get; set; }
    public string? DifferenceDescription { get; set; }

    // STIG Library reference for rule details
    public STIGLibrary? STIGData { get; set; }
}

public enum ChecklistComparisonStatus
{
    Same,           // Both have same result
    Different,      // Different results between left and right
    OnlyLeft,       // Only exists in left checklist
    OnlyRight,      // Only exists in right checklist
    BothPass,       // Both pass (subset of Same)
    BothFail,       // Both fail (subset of Same)
    BothNotChecked  // Both not checked (subset of Same)
}

/// <summary>
/// Selection model for choosing checklists to compare
/// </summary>
public class ChecklistSelectionModel
{
    public List<AssetChecklistInfo> AvailableChecklists { get; set; } = new();
    public int? LeftAssetId { get; set; }
    public int? RightAssetId { get; set; }
    public string? BenchmarkId { get; set; }
}

/// <summary>
/// Info about an asset's checklist for selection UI
/// </summary>
public class AssetChecklistInfo
{
    public int AssetId { get; set; }
    public string? AssetName { get; set; }
    public string? SiteName { get; set; }
    public string? BenchmarkId { get; set; }
    public string? BenchmarkTitle { get; set; }
    public string? BenchmarkVersion { get; set; }
    public DateTime? LastScanDate { get; set; }
    public int TotalFindings { get; set; }
    public int PassCount { get; set; }
    public int FailCount { get; set; }
    public int NotCheckedCount { get; set; }
    public double CompliancePercentage { get; set; }
}
