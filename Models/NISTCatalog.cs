namespace Compliance_Tracker.Models;

/// <summary>
/// Model representing the NIST 800-53 Rev 5 catalog structure
/// </summary>
public class NISTCatalogControl
{
    public string ControlId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ControlText { get; set; } = string.Empty;
    public string Discussion { get; set; } = string.Empty;
    public List<string> RelatedControls { get; set; } = new();
    public List<NISTCatalogCCI> CCIs { get; set; } = new();
}

public class NISTCatalogCCI
{
    public string CCI { get; set; } = string.Empty;
    public string Definition { get; set; } = string.Empty;
}

/// <summary>
/// ViewModel for displaying NIST catalog with compliance scores by site
/// </summary>
public class NISTCatalogViewModel
{
    public NISTCatalogControl Control { get; set; } = null!;
    public Dictionary<int, SiteComplianceScore> SiteScores { get; set; } = new();
    public int TotalFindings { get; set; }
    public double OverallCompliance { get; set; }
}

public class SiteComplianceScore
{
    public int SiteId { get; set; }
    public string SiteName { get; set; } = string.Empty;
    public int TotalFindings { get; set; }
    public int PassedFindings { get; set; }
    public int FailedFindings { get; set; }
    public int NotApplicable { get; set; }
    public int NotChecked { get; set; }
    public List<string> AffectedAssets { get; set; } = new();

    // Control Status (manually set)
    public string? ControlStatus { get; set; } // From ControlStatus table
    public bool IsManualOverride { get; set; }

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
