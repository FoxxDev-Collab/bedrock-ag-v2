namespace Compliance_Tracker.Models;

/// <summary>
/// Main Analytics Dashboard view model - contains all section data
/// </summary>
public class AnalyticsDashboardViewModel
{
    public ExecutiveSummaryViewModel ExecutiveSummary { get; set; } = new();
    public POAMAnalyticsViewModel POAMAnalytics { get; set; } = new();
    public VulnerabilityAnalyticsViewModel VulnerabilityAnalytics { get; set; } = new();
    public ControlComplianceViewModel ControlCompliance { get; set; } = new();
    public ConMonExecutionViewModel ConMonExecution { get; set; } = new();
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Executive Summary - Top-level KPIs for leadership
/// </summary>
public class ExecutiveSummaryViewModel
{
    // Overall Compliance Rate
    public double OverallComplianceRate { get; set; }
    public double ComplianceTrend { get; set; } // Positive = improving, Negative = declining
    public string ComplianceTrendDirection => ComplianceTrend >= 0 ? "up" : "down";

    // Security Score (0-100)
    public double SecurityScore { get; set; }
    public double SecurityScoreTrend { get; set; }
    public string SecurityScoreTrendDirection => SecurityScoreTrend >= 0 ? "up" : "down";

    // Open POAMs
    public int OpenPOAMCount { get; set; }
    public int HighRiskPOAMCount { get; set; }
    public int CriticalRiskPOAMCount { get; set; }

    // CAT I Findings
    public int CATIFindingsCount { get; set; }
    public int CATITrend { get; set; } // Change from last period (negative = improvement)
    public string CATITrendDirection => CATITrend <= 0 ? "up" : "down"; // Inverse - less is better

    // Overdue ConMon
    public int OverdueConMonCount { get; set; }

    // POAMs Closed This Month
    public int POAMsClosedThisMonth { get; set; }
    public int POAMsClosedLastMonth { get; set; }

    // Total assets being monitored
    public int TotalAssets { get; set; }
    public int TotalControls { get; set; }
}

/// <summary>
/// POA&M Analytics - Age distribution, status, risk levels, and closure metrics
/// </summary>
public class POAMAnalyticsViewModel
{
    // Age Distribution
    public POAMAgeDistribution AgeDistribution { get; set; } = new();

    // Status Breakdown
    public int ToDoCount { get; set; }
    public int InProgressCount { get; set; }
    public int InReviewCount { get; set; }
    public int BlockedCount { get; set; }
    public int DoneCount { get; set; }

    // Risk Level Distribution
    public int CriticalRiskCount { get; set; }
    public int HighRiskCount { get; set; }
    public int MediumRiskCount { get; set; }
    public int LowRiskCount { get; set; }

    // Closure Metrics
    public int ClosedThisMonth { get; set; }
    public int ClosedLastMonth { get; set; }
    public double AverageDaysToClose { get; set; }
    public double MedianDaysToClose { get; set; }

    // Overdue POAMs List (top 10)
    public List<OverduePOAMItem> OverduePOAMs { get; set; } = new();

    // Total count
    public int TotalPOAMs { get; set; }
}

public class POAMAgeDistribution
{
    public int Under30Days { get; set; }
    public int Days30To60 { get; set; }
    public int Days60To90 { get; set; }
    public int Over90Days { get; set; }

    public int Total => Under30Days + Days30To60 + Days60To90 + Over90Days;

    public double Under30DaysPercent => Total > 0 ? (double)Under30Days / Total * 100 : 0;
    public double Days30To60Percent => Total > 0 ? (double)Days30To60 / Total * 100 : 0;
    public double Days60To90Percent => Total > 0 ? (double)Days60To90 / Total * 100 : 0;
    public double Over90DaysPercent => Total > 0 ? (double)Over90Days / Total * 100 : 0;
}

public class OverduePOAMItem
{
    public int Id { get; set; }
    public string POAMNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string RiskLevel { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public int DaysOverdue { get; set; }
    public string AssignedTo { get; set; } = string.Empty;

    public string RiskBadgeClass => RiskLevel switch
    {
        "Critical" => "bg-danger",
        "High" => "bg-warning text-dark",
        "Medium" => "bg-primary",
        "Low" => "bg-secondary",
        _ => "bg-secondary"
    };
}

/// <summary>
/// Vulnerability Analytics - CAT distribution, remediation velocity, trends
/// </summary>
public class VulnerabilityAnalyticsViewModel
{
    // CAT Distribution
    public int CATICount { get; set; }
    public int CATIICount { get; set; }
    public int CATIIICount { get; set; }
    public int TotalFindings { get; set; }

    // Status Distribution
    public int OpenCount { get; set; }
    public int RemediatedCount { get; set; }
    public int NotReviewedCount { get; set; }

    // 30-Day Trends
    public int NewFindingsLast30Days { get; set; }
    public int RemediatedLast30Days { get; set; }
    public int NetChange => NewFindingsLast30Days - RemediatedLast30Days;
    public string NetChangeTrend => NetChange <= 0 ? "positive" : "negative";

    // Remediation Velocity
    public double AvgDaysToRemediate { get; set; }
    public double AvgDaysToRemediateCATI { get; set; }
    public double AvgDaysToRemediateCATII { get; set; }
    public double AvgDaysToRemediateCATIII { get; set; }

    // Top Affected Assets (top 5)
    public List<TopAffectedAsset> TopAffectedAssets { get; set; } = new();

    // By Benchmark (all benchmarks)
    public List<VulnerabilityByBenchmark> ByBenchmark { get; set; } = new();
}

public class TopAffectedAsset
{
    public int AssetId { get; set; }
    public string AssetName { get; set; } = string.Empty;
    public int TotalFindings { get; set; }
    public int CATICount { get; set; }
    public int CATIICount { get; set; }
    public int CATIIICount { get; set; }
}

public class VulnerabilityByBenchmark
{
    public string BenchmarkId { get; set; } = string.Empty;
    public string BenchmarkTitle { get; set; } = string.Empty;
    public int TotalRules { get; set; }
    public int OpenFindings { get; set; }
    public double CompliancePercent => TotalRules > 0 ? Math.Round((double)(TotalRules - OpenFindings) / TotalRules * 100, 1) : 100;
}

/// <summary>
/// Control Compliance - RMF step progress, implementation status, CCI coverage
/// </summary>
public class ControlComplianceViewModel
{
    // RMF Step Progress (percentage complete for each step)
    public RMFStepProgress RMFProgress { get; set; } = new();

    // Implementation Status Counts
    public int ImplementedCount { get; set; }
    public int PartiallyImplementedCount { get; set; }
    public int PlannedCount { get; set; }
    public int NotImplementedCount { get; set; }
    public int NotApplicableCount { get; set; }

    // Compliance Status Counts
    public int CompliantCount { get; set; }
    public int NonCompliantCount { get; set; }
    public int UnknownCount { get; set; }

    // CCI Coverage
    public int TotalCCIs { get; set; }
    public int AssessedCCIs { get; set; }
    public int SatisfiedCCIs { get; set; }
    public double CCICoveragePercent => TotalCCIs > 0 ? Math.Round((double)AssessedCCIs / TotalCCIs * 100, 1) : 0;
    public double CCISatisfiedPercent => AssessedCCIs > 0 ? Math.Round((double)SatisfiedCCIs / AssessedCCIs * 100, 1) : 0;

    // Control Families (all families)
    public List<ControlFamilyCompliance> ControlFamilies { get; set; } = new();

    // Total controls
    public int TotalControls { get; set; }
}

public class RMFStepProgress
{
    public double CategorizePercent { get; set; }
    public double SelectPercent { get; set; }
    public double ImplementPercent { get; set; }
    public double AssessPercent { get; set; }
    public double AuthorizePercent { get; set; }
    public double MonitorPercent { get; set; }

    public int CategorizeComplete { get; set; }
    public int SelectComplete { get; set; }
    public int ImplementComplete { get; set; }
    public int AssessComplete { get; set; }
    public int AuthorizeComplete { get; set; }
    public int MonitorComplete { get; set; }

    public int TotalControls { get; set; }
}

public class ControlFamilyCompliance
{
    public string FamilyId { get; set; } = string.Empty; // e.g., "AC", "AU", "CA"
    public string FamilyName { get; set; } = string.Empty; // e.g., "Access Control"
    public int TotalControls { get; set; }
    public int ImplementedControls { get; set; }
    public int CompliantControls { get; set; }
    public double ImplementationPercent => TotalControls > 0 ? Math.Round((double)ImplementedControls / TotalControls * 100, 1) : 0;
    public double CompliancePercent => TotalControls > 0 ? Math.Round((double)CompliantControls / TotalControls * 100, 1) : 0;
}

/// <summary>
/// ConMon Execution - Schedule adherence, upcoming due dates, overdue activities
/// </summary>
public class ConMonExecutionViewModel
{
    // Schedule Adherence
    public int ScheduledCount { get; set; }
    public int CompletedCount { get; set; }
    public int OverdueCount { get; set; }
    public int SkippedCount { get; set; }
    public double AdherenceRate => ScheduledCount > 0 ? Math.Round((double)CompletedCount / ScheduledCount * 100, 1) : 100;

    // Upcoming Activities
    public int DueThisWeek { get; set; }
    public int DueThisMonth { get; set; }
    public int DueNextMonth { get; set; }

    // Results Summary
    public int PassCount { get; set; }
    public int FailCount { get; set; }
    public int PartialCount { get; set; }
    public int PendingCount { get; set; }

    // By Frequency
    public ConMonByFrequency ByFrequency { get; set; } = new();

    // Overdue Activities (top 10)
    public List<OverdueConMonItem> OverdueActivities { get; set; } = new();

    // Recent Completions (last 10)
    public List<RecentConMonCompletion> RecentCompletions { get; set; } = new();

    // Total requirements
    public int TotalRequirements { get; set; }
    public int ActiveRequirements { get; set; }
}

public class ConMonByFrequency
{
    public int ContinuousCount { get; set; }
    public int DailyCount { get; set; }
    public int WeeklyCount { get; set; }
    public int MonthlyCount { get; set; }
    public int QuarterlyCount { get; set; }
    public int AnnualCount { get; set; }
    public int OtherCount { get; set; }
}

public class OverdueConMonItem
{
    public int RequirementId { get; set; }
    public string RequirementName { get; set; } = string.Empty;
    public string ControlId { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public int DaysOverdue { get; set; }
    public string Priority { get; set; } = string.Empty;
    public string AssignedTo { get; set; } = string.Empty;

    public string PriorityBadgeClass => Priority switch
    {
        "Critical" => "bg-danger",
        "High" => "bg-warning text-dark",
        "Medium" => "bg-primary",
        "Low" => "bg-secondary",
        _ => "bg-secondary"
    };
}

public class RecentConMonCompletion
{
    public int ActivityId { get; set; }
    public string RequirementName { get; set; } = string.Empty;
    public DateTime CompletedDate { get; set; }
    public string Result { get; set; } = string.Empty;
    public string CompletedBy { get; set; } = string.Empty;

    public string ResultBadgeClass => Result switch
    {
        "Pass" => "bg-success",
        "Fail" => "bg-danger",
        "Partial" => "bg-warning text-dark",
        _ => "bg-secondary"
    };
}

/// <summary>
/// NIST Control Family mapping
/// </summary>
public static class NISTControlFamilies
{
    public static Dictionary<string, string> Families { get; } = new()
    {
        ["AC"] = "Access Control",
        ["AT"] = "Awareness and Training",
        ["AU"] = "Audit and Accountability",
        ["CA"] = "Assessment, Authorization, and Monitoring",
        ["CM"] = "Configuration Management",
        ["CP"] = "Contingency Planning",
        ["IA"] = "Identification and Authentication",
        ["IR"] = "Incident Response",
        ["MA"] = "Maintenance",
        ["MP"] = "Media Protection",
        ["PE"] = "Physical and Environmental Protection",
        ["PL"] = "Planning",
        ["PM"] = "Program Management",
        ["PS"] = "Personnel Security",
        ["PT"] = "PII Processing and Transparency",
        ["RA"] = "Risk Assessment",
        ["SA"] = "System and Services Acquisition",
        ["SC"] = "System and Communications Protection",
        ["SI"] = "System and Information Integrity",
        ["SR"] = "Supply Chain Risk Management"
    };

    public static string GetFamilyName(string controlId)
    {
        if (string.IsNullOrEmpty(controlId) || controlId.Length < 2)
            return "Unknown";

        var familyId = controlId.Substring(0, 2).ToUpperInvariant();
        return Families.TryGetValue(familyId, out var name) ? name : "Unknown";
    }

    public static string GetFamilyId(string controlId)
    {
        if (string.IsNullOrEmpty(controlId) || controlId.Length < 2)
            return "??";

        return controlId.Substring(0, 2).ToUpperInvariant();
    }
}
