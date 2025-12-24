namespace Compliance_Tracker.Models;

/// <summary>
/// Summary of findings for a single asset (used in Index view)
/// </summary>
public class AssetFindingsSummary
{
    public Asset Asset { get; set; } = null!;
    public int TotalFindings { get; set; }
    public int UniqueStigs { get; set; }
    public int OpenFindings { get; set; }
    public int PassedFindings { get; set; }
    public int NotApplicable { get; set; }
    public int NotChecked { get; set; }
    public int CatIFindings { get; set; }
    public int CatIIFindings { get; set; }
    public int CatIIIFindings { get; set; }
    public DateTime? LastScanDate { get; set; }

    public double CompliancePercentage
    {
        get
        {
            var applicable = TotalFindings - NotApplicable;
            if (applicable == 0) return 0;
            return Math.Round((double)PassedFindings / applicable * 100, 1);
        }
    }
}

/// <summary>
/// Grouped findings by STIG/Benchmark (used in Details view)
/// </summary>
public class StigFindingsGroup
{
    public string BenchmarkId { get; set; } = string.Empty;
    public List<AssetFinding> Findings { get; set; } = new();
    public int TotalFindings { get; set; }
    public int OpenFindings { get; set; }
    public int PassedFindings { get; set; }
    public int NotApplicable { get; set; }
    public int NotChecked { get; set; }
    public int CatIFindings { get; set; }
    public int CatIIFindings { get; set; }
    public int CatIIIFindings { get; set; }

    public double CompliancePercentage
    {
        get
        {
            var applicable = TotalFindings - NotApplicable;
            if (applicable == 0) return 0;
            return Math.Round((double)PassedFindings / applicable * 100, 1);
        }
    }
}

/// <summary>
/// Checklist item combining finding with STIG Library data
/// </summary>
public class ChecklistItem
{
    public AssetFinding Finding { get; set; } = null!;
    public STIGLibrary? STIGLibraryItem { get; set; }
    public bool HasSTIGData { get; set; }
}

/// <summary>
/// NIST control mapping for a finding
/// </summary>
public class NISTMapping
{
    public AssetFinding Finding { get; set; } = null!;
    public List<CCIControl> CCIs { get; set; } = new();
    public List<string> NISTControls { get; set; } = new();
}

/// <summary>
/// Grouped findings by NIST control
/// </summary>
public class NISTControlGroup
{
    public string ControlIdentifier { get; set; } = string.Empty;
    public List<AssetFinding> Findings { get; set; } = new();
    public int TotalFindings { get; set; }
    public int OpenFindings { get; set; }
    public int PassedFindings { get; set; }
}

/// <summary>
/// Request model for bulk setting manual override on findings
/// </summary>
public class BulkManualOverrideRequest
{
    public List<int> FindingIds { get; set; } = new();
    public bool Enabled { get; set; }
    public string? Reason { get; set; }
}

/// <summary>
/// Import preview information for an asset
/// </summary>
public class ImportPreviewResult
{
    public int AssetId { get; set; }
    public string AssetName { get; set; } = string.Empty;
    public string? SiteName { get; set; }
    public int TotalFindings { get; set; }
    public int ProtectedFindings { get; set; }
    public int STPLinkedFindings { get; set; }
    public List<ProtectedFindingInfo> ProtectedDetails { get; set; } = new();
    public List<STPLinkedFindingInfo> STPDetails { get; set; } = new();
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Information about a protected finding
/// </summary>
public class ProtectedFindingInfo
{
    public int Id { get; set; }
    public string? VulnId { get; set; }
    public string? BenchmarkId { get; set; }
    public string Result { get; set; } = string.Empty;
    public DateTime? ManualOverrideDate { get; set; }
    public string? ManualOverrideBy { get; set; }
    public string Reason { get; set; } = string.Empty;
    public bool HasSTP { get; set; }
}

/// <summary>
/// Information about an STP-linked finding
/// </summary>
public class STPLinkedFindingInfo
{
    public int Id { get; set; }
    public string? VulnId { get; set; }
    public string? BenchmarkId { get; set; }
    public string Result { get; set; } = string.Empty;
    public string? STPName { get; set; }
    public string? TestStatus { get; set; }
    public string? TestResult { get; set; }
    public string? TestedBy { get; set; }
    public DateTime? TestDate { get; set; }
}
