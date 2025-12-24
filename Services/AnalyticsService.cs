using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;

namespace Compliance_Tracker.Services;

/// <summary>
/// Interface for Analytics Service
/// </summary>
public interface IAnalyticsService
{
    Task<AnalyticsDashboardViewModel> GetDashboardDataAsync();
    Task<ExecutiveSummaryViewModel> GetExecutiveSummaryAsync();
    Task<POAMAnalyticsViewModel> GetPOAMAnalyticsAsync();
    Task<VulnerabilityAnalyticsViewModel> GetVulnerabilityAnalyticsAsync();
    Task<ControlComplianceViewModel> GetControlComplianceAsync();
    Task<ConMonExecutionViewModel> GetConMonExecutionAsync();
    Task<byte[]> ExportPOAMAnalyticsAsync();
    Task<byte[]> ExportVulnerabilityAnalyticsAsync();
    Task<byte[]> ExportControlComplianceAsync();
    Task<byte[]> ExportConMonExecutionAsync();
    Task<byte[]> ExportAllAnalyticsAsync();
}

/// <summary>
/// Analytics Service - Provides comprehensive RMF/Compliance analytics and Excel exports
/// </summary>
public class AnalyticsService : IAnalyticsService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AnalyticsService> _logger;

    // Excel styling colors
    private const string PrimaryBlue = "#0066cc";
    private const string SuccessGreen = "#28a745";
    private const string DangerRed = "#dc3545";
    private const string WarningOrange = "#fd7e14";
    private const string HeaderGray = "#343a40";
    private const string LightGray = "#f8f9fa";

    public AnalyticsService(ApplicationDbContext context, ILogger<AnalyticsService> logger)
    {
        _context = context;
        _logger = logger;
    }

    #region Dashboard Data Methods

    /// <summary>
    /// Gets all dashboard data in a single call
    /// </summary>
    public async Task<AnalyticsDashboardViewModel> GetDashboardDataAsync()
    {
        _logger.LogInformation("Generating complete analytics dashboard data");

        var dashboard = new AnalyticsDashboardViewModel
        {
            ExecutiveSummary = await GetExecutiveSummaryAsync(),
            POAMAnalytics = await GetPOAMAnalyticsAsync(),
            VulnerabilityAnalytics = await GetVulnerabilityAnalyticsAsync(),
            ControlCompliance = await GetControlComplianceAsync(),
            ConMonExecution = await GetConMonExecutionAsync(),
            GeneratedAt = DateTime.UtcNow
        };

        return dashboard;
    }

    /// <summary>
    /// Gets Executive Summary KPIs
    /// </summary>
    public async Task<ExecutiveSummaryViewModel> GetExecutiveSummaryAsync()
    {
        var summary = new ExecutiveSummaryViewModel();

        // Get total assets
        summary.TotalAssets = await _context.Assets.CountAsync();

        // Get control implementations for compliance rate
        var controlImplementations = await _context.ControlImplementations
            .AsNoTracking()
            .ToListAsync();

        summary.TotalControls = controlImplementations.Count;

        // Calculate overall compliance rate
        var compliantControls = controlImplementations.Count(c => c.ComplianceStatus == "Compliant");
        var totalAssessed = controlImplementations.Count(c => c.ComplianceStatus != "Unknown" && c.ComplianceStatus != "Not Applicable");
        summary.OverallComplianceRate = totalAssessed > 0 ? Math.Round((double)compliantControls / totalAssessed * 100, 1) : 0;

        // Get POAMs
        var poams = await _context.POAMs.AsNoTracking().ToListAsync();
        var openPOAMs = poams.Where(p => p.Status != "Done").ToList();
        summary.OpenPOAMCount = openPOAMs.Count;
        summary.HighRiskPOAMCount = openPOAMs.Count(p => p.RiskLevel == "High");
        summary.CriticalRiskPOAMCount = openPOAMs.Count(p => p.RiskLevel == "Critical");

        // POAMs closed this month and last month
        var now = DateTime.UtcNow;
        var startOfMonth = new DateTime(now.Year, now.Month, 1);
        var startOfLastMonth = startOfMonth.AddMonths(-1);

        summary.POAMsClosedThisMonth = poams.Count(p =>
            p.Status == "Done" &&
            p.ActualCompletionDate.HasValue &&
            p.ActualCompletionDate.Value >= startOfMonth);

        summary.POAMsClosedLastMonth = poams.Count(p =>
            p.Status == "Done" &&
            p.ActualCompletionDate.HasValue &&
            p.ActualCompletionDate.Value >= startOfLastMonth &&
            p.ActualCompletionDate.Value < startOfMonth);

        // Get CAT I findings
        var findings = await _context.AssetFindings.AsNoTracking().ToListAsync();
        var catIFindings = findings.Where(f => f.CAT == "CAT I" && f.Result == "fail" && !f.IsRemediated).ToList();
        summary.CATIFindingsCount = catIFindings.Count;

        // Calculate trend for CAT I (compare to 30 days ago)
        var thirtyDaysAgo = DateTime.UtcNow.AddDays(-30);
        var catINewLast30 = findings.Count(f => f.CAT == "CAT I" && f.FirstDetectedDate >= thirtyDaysAgo);
        var catIRemediatedLast30 = findings.Count(f => f.CAT == "CAT I" && f.IsRemediated && f.RemediatedDate >= thirtyDaysAgo);
        summary.CATITrend = catINewLast30 - catIRemediatedLast30;

        // Get overdue ConMon activities
        var overdueConMon = await _context.ConMonRequirements
            .AsNoTracking()
            .Where(r => r.IsActive && !r.IsDeleted && r.NextDueDate.HasValue && r.NextDueDate.Value < DateTime.UtcNow)
            .CountAsync();
        summary.OverdueConMonCount = overdueConMon;

        // Calculate security score (0-100)
        summary.SecurityScore = CalculateSecurityScore(
            summary.OverallComplianceRate,
            summary.CATIFindingsCount,
            summary.OpenPOAMCount,
            summary.CriticalRiskPOAMCount,
            summary.OverdueConMonCount);

        return summary;
    }

    /// <summary>
    /// Gets POA&M Analytics data
    /// </summary>
    public async Task<POAMAnalyticsViewModel> GetPOAMAnalyticsAsync()
    {
        var analytics = new POAMAnalyticsViewModel();

        var poams = await _context.POAMs
            .AsNoTracking()
            .Include(p => p.Site)
            .ToListAsync();

        analytics.TotalPOAMs = poams.Count;

        // Status breakdown
        analytics.ToDoCount = poams.Count(p => p.Status == "To Do");
        analytics.InProgressCount = poams.Count(p => p.Status == "In Progress");
        analytics.InReviewCount = poams.Count(p => p.Status == "In Review");
        analytics.BlockedCount = poams.Count(p => p.Status == "Blocked");
        analytics.DoneCount = poams.Count(p => p.Status == "Done");

        // Risk level distribution
        var openPOAMs = poams.Where(p => p.Status != "Done").ToList();
        analytics.CriticalRiskCount = openPOAMs.Count(p => p.RiskLevel == "Critical");
        analytics.HighRiskCount = openPOAMs.Count(p => p.RiskLevel == "High");
        analytics.MediumRiskCount = openPOAMs.Count(p => p.RiskLevel == "Medium");
        analytics.LowRiskCount = openPOAMs.Count(p => p.RiskLevel == "Low");

        // Age distribution (based on creation date for open POAMs)
        var now = DateTime.UtcNow;
        analytics.AgeDistribution = new POAMAgeDistribution
        {
            Under30Days = openPOAMs.Count(p => (now - p.CreatedDate).TotalDays < 30),
            Days30To60 = openPOAMs.Count(p => (now - p.CreatedDate).TotalDays >= 30 && (now - p.CreatedDate).TotalDays < 60),
            Days60To90 = openPOAMs.Count(p => (now - p.CreatedDate).TotalDays >= 60 && (now - p.CreatedDate).TotalDays < 90),
            Over90Days = openPOAMs.Count(p => (now - p.CreatedDate).TotalDays >= 90)
        };

        // Closure metrics
        var startOfMonth = new DateTime(now.Year, now.Month, 1);
        var startOfLastMonth = startOfMonth.AddMonths(-1);

        var closedPOAMs = poams.Where(p => p.Status == "Done" && p.ActualCompletionDate.HasValue).ToList();
        analytics.ClosedThisMonth = closedPOAMs.Count(p => p.ActualCompletionDate!.Value >= startOfMonth);
        analytics.ClosedLastMonth = closedPOAMs.Count(p => p.ActualCompletionDate!.Value >= startOfLastMonth && p.ActualCompletionDate!.Value < startOfMonth);

        // Calculate average and median days to close
        var daysToClose = closedPOAMs
            .Where(p => p.ActualCompletionDate.HasValue)
            .Select(p => (p.ActualCompletionDate!.Value - p.CreatedDate).TotalDays)
            .ToList();

        if (daysToClose.Any())
        {
            analytics.AverageDaysToClose = Math.Round(daysToClose.Average(), 1);
            var sorted = daysToClose.OrderBy(d => d).ToList();
            var mid = sorted.Count / 2;
            analytics.MedianDaysToClose = sorted.Count % 2 == 0
                ? Math.Round((sorted[mid - 1] + sorted[mid]) / 2, 1)
                : Math.Round(sorted[mid], 1);
        }

        // Overdue POAMs (top 10)
        analytics.OverduePOAMs = openPOAMs
            .Where(p => p.ScheduledCompletionDate.HasValue && p.ScheduledCompletionDate.Value < now)
            .OrderByDescending(p => (now - p.ScheduledCompletionDate!.Value).TotalDays)
            .Take(10)
            .Select(p => new OverduePOAMItem
            {
                Id = p.Id,
                POAMNumber = p.POAMNumber,
                Title = p.Title,
                RiskLevel = p.RiskLevel,
                DueDate = p.ScheduledCompletionDate!.Value,
                DaysOverdue = (int)(now - p.ScheduledCompletionDate.Value).TotalDays,
                AssignedTo = p.AssignedTo ?? "Unassigned"
            })
            .ToList();

        return analytics;
    }

    /// <summary>
    /// Gets Vulnerability Analytics data
    /// </summary>
    public async Task<VulnerabilityAnalyticsViewModel> GetVulnerabilityAnalyticsAsync()
    {
        var analytics = new VulnerabilityAnalyticsViewModel();

        var findings = await _context.AssetFindings
            .AsNoTracking()
            .Include(f => f.Asset)
            .ToListAsync();

        var openFindings = findings.Where(f => !f.IsRemediated && f.Result == "fail").ToList();

        analytics.TotalFindings = openFindings.Count;

        // CAT distribution
        analytics.CATICount = openFindings.Count(f => f.CAT == "CAT I");
        analytics.CATIICount = openFindings.Count(f => f.CAT == "CAT II");
        analytics.CATIIICount = openFindings.Count(f => f.CAT == "CAT III");

        // Status distribution
        analytics.OpenCount = openFindings.Count;
        analytics.RemediatedCount = findings.Count(f => f.IsRemediated);
        analytics.NotReviewedCount = findings.Count(f => f.Result == "notchecked" || f.Result == "unknown");

        // 30-day trends
        var thirtyDaysAgo = DateTime.UtcNow.AddDays(-30);
        analytics.NewFindingsLast30Days = findings.Count(f => f.FirstDetectedDate >= thirtyDaysAgo);
        analytics.RemediatedLast30Days = findings.Count(f => f.IsRemediated && f.RemediatedDate >= thirtyDaysAgo);

        // Remediation velocity
        var remediatedFindings = findings.Where(f => f.IsRemediated && f.RemediatedDate.HasValue).ToList();
        if (remediatedFindings.Any())
        {
            var allDays = remediatedFindings.Select(f => (f.RemediatedDate!.Value - f.FirstDetectedDate).TotalDays).ToList();
            analytics.AvgDaysToRemediate = Math.Round(allDays.Average(), 1);

            var catIDays = remediatedFindings.Where(f => f.CAT == "CAT I").Select(f => (f.RemediatedDate!.Value - f.FirstDetectedDate).TotalDays).ToList();
            analytics.AvgDaysToRemediateCATI = catIDays.Any() ? Math.Round(catIDays.Average(), 1) : 0;

            var catIIDays = remediatedFindings.Where(f => f.CAT == "CAT II").Select(f => (f.RemediatedDate!.Value - f.FirstDetectedDate).TotalDays).ToList();
            analytics.AvgDaysToRemediateCATII = catIIDays.Any() ? Math.Round(catIIDays.Average(), 1) : 0;

            var catIIIDays = remediatedFindings.Where(f => f.CAT == "CAT III").Select(f => (f.RemediatedDate!.Value - f.FirstDetectedDate).TotalDays).ToList();
            analytics.AvgDaysToRemediateCATIII = catIIIDays.Any() ? Math.Round(catIIIDays.Average(), 1) : 0;
        }

        // Top affected assets (top 5)
        analytics.TopAffectedAssets = openFindings
            .Where(f => f.Asset != null)
            .GroupBy(f => new { f.AssetId, f.Asset!.Name })
            .Select(g => new TopAffectedAsset
            {
                AssetId = g.Key.AssetId,
                AssetName = g.Key.Name ?? "Unknown",
                TotalFindings = g.Count(),
                CATICount = g.Count(f => f.CAT == "CAT I"),
                CATIICount = g.Count(f => f.CAT == "CAT II"),
                CATIIICount = g.Count(f => f.CAT == "CAT III")
            })
            .OrderByDescending(a => a.CATICount)
            .ThenByDescending(a => a.TotalFindings)
            .Take(5)
            .ToList();

        // By benchmark
        var benchmarks = await _context.Benchmarks.AsNoTracking().ToListAsync();
        analytics.ByBenchmark = openFindings
            .Where(f => !string.IsNullOrEmpty(f.BenchmarkId))
            .GroupBy(f => f.BenchmarkId)
            .Select(g =>
            {
                var benchmark = benchmarks.FirstOrDefault(b => b.BenchmarkId == g.Key);
                return new VulnerabilityByBenchmark
                {
                    BenchmarkId = g.Key ?? "",
                    BenchmarkTitle = benchmark?.Title ?? g.Key ?? "Unknown",
                    TotalRules = benchmark?.TotalRules ?? 0,
                    OpenFindings = g.Count()
                };
            })
            .OrderByDescending(b => b.OpenFindings)
            .Take(10)
            .ToList();

        return analytics;
    }

    /// <summary>
    /// Gets Control Compliance data
    /// </summary>
    public async Task<ControlComplianceViewModel> GetControlComplianceAsync()
    {
        var analytics = new ControlComplianceViewModel();

        var controls = await _context.ControlImplementations
            .AsNoTracking()
            .ToListAsync();

        analytics.TotalControls = controls.Count;

        // Implementation status
        analytics.ImplementedCount = controls.Count(c => c.ImplementationStatus == "Implemented");
        analytics.PartiallyImplementedCount = controls.Count(c => c.ImplementationStatus == "Partially Implemented");
        analytics.PlannedCount = controls.Count(c => c.ImplementationStatus == "Planned");
        analytics.NotImplementedCount = controls.Count(c => c.ImplementationStatus == "Not Implemented");
        analytics.NotApplicableCount = controls.Count(c => c.ImplementationStatus == "Not Applicable");

        // Compliance status
        analytics.CompliantCount = controls.Count(c => c.ComplianceStatus == "Compliant");
        analytics.NonCompliantCount = controls.Count(c => c.ComplianceStatus == "Non-Compliant");
        analytics.UnknownCount = controls.Count(c => c.ComplianceStatus == "Unknown");

        // RMF Step Progress
        var totalControls = controls.Count > 0 ? controls.Count : 1;
        analytics.RMFProgress = new RMFStepProgress
        {
            TotalControls = controls.Count,
            CategorizeComplete = controls.Count(c => c.CategorizeStatus == "Complete"),
            SelectComplete = controls.Count(c => c.SelectStatus == "Complete"),
            ImplementComplete = controls.Count(c => c.ImplementStatus == "Complete"),
            AssessComplete = controls.Count(c => c.AssessStatus == "Complete"),
            AuthorizeComplete = controls.Count(c => c.AuthorizeStatus == "Complete"),
            MonitorComplete = controls.Count(c => c.MonitorStatus == "Complete"),
            CategorizePercent = Math.Round((double)controls.Count(c => c.CategorizeStatus == "Complete") / totalControls * 100, 1),
            SelectPercent = Math.Round((double)controls.Count(c => c.SelectStatus == "Complete") / totalControls * 100, 1),
            ImplementPercent = Math.Round((double)controls.Count(c => c.ImplementStatus == "Complete") / totalControls * 100, 1),
            AssessPercent = Math.Round((double)controls.Count(c => c.AssessStatus == "Complete") / totalControls * 100, 1),
            AuthorizePercent = Math.Round((double)controls.Count(c => c.AuthorizeStatus == "Complete") / totalControls * 100, 1),
            MonitorPercent = Math.Round((double)controls.Count(c => c.MonitorStatus == "Complete") / totalControls * 100, 1)
        };

        // CCI Coverage
        var cciAssessments = await _context.CCIAssessments.AsNoTracking().ToListAsync();
        analytics.TotalCCIs = cciAssessments.Count;
        analytics.AssessedCCIs = cciAssessments.Count(c => c.Status != "Not Assessed");
        analytics.SatisfiedCCIs = cciAssessments.Count(c => c.Status == "Compliant");

        // Control families
        analytics.ControlFamilies = controls
            .GroupBy(c => NISTControlFamilies.GetFamilyId(c.ControlId))
            .Select(g => new ControlFamilyCompliance
            {
                FamilyId = g.Key,
                FamilyName = NISTControlFamilies.GetFamilyName(g.First().ControlId),
                TotalControls = g.Count(),
                ImplementedControls = g.Count(c => c.ImplementationStatus == "Implemented"),
                CompliantControls = g.Count(c => c.ComplianceStatus == "Compliant")
            })
            .OrderBy(f => f.FamilyId)
            .ToList();

        return analytics;
    }

    /// <summary>
    /// Gets ConMon Execution data
    /// </summary>
    public async Task<ConMonExecutionViewModel> GetConMonExecutionAsync()
    {
        var analytics = new ConMonExecutionViewModel();

        var requirements = await _context.ConMonRequirements
            .AsNoTracking()
            .Where(r => !r.IsDeleted)
            .ToListAsync();

        var activities = await _context.ConMonActivities
            .AsNoTracking()
            .Include(a => a.ConMonRequirement)
            .Where(a => !a.IsDeleted)
            .ToListAsync();

        analytics.TotalRequirements = requirements.Count;
        analytics.ActiveRequirements = requirements.Count(r => r.IsActive);

        // Schedule adherence (based on activities)
        analytics.ScheduledCount = activities.Count(a => a.Status == "Scheduled" || a.Status == "Completed" || a.Status == "Overdue");
        analytics.CompletedCount = activities.Count(a => a.Status == "Completed");
        analytics.OverdueCount = activities.Count(a => a.Status == "Overdue" || a.IsOverdue);
        analytics.SkippedCount = activities.Count(a => a.Status == "Skipped");

        // Results summary
        analytics.PassCount = activities.Count(a => a.Result == "Pass");
        analytics.FailCount = activities.Count(a => a.Result == "Fail");
        analytics.PartialCount = activities.Count(a => a.Result == "Partial");
        analytics.PendingCount = activities.Count(a => a.Result == "Pending");

        // Upcoming due dates
        var now = DateTime.UtcNow;
        var endOfWeek = now.AddDays(7);
        var endOfMonth = new DateTime(now.Year, now.Month, 1).AddMonths(1);
        var endOfNextMonth = endOfMonth.AddMonths(1);

        analytics.DueThisWeek = requirements.Count(r => r.IsActive && r.NextDueDate.HasValue && r.NextDueDate.Value <= endOfWeek && r.NextDueDate.Value > now);
        analytics.DueThisMonth = requirements.Count(r => r.IsActive && r.NextDueDate.HasValue && r.NextDueDate.Value <= endOfMonth && r.NextDueDate.Value > now);
        analytics.DueNextMonth = requirements.Count(r => r.IsActive && r.NextDueDate.HasValue && r.NextDueDate.Value > endOfMonth && r.NextDueDate.Value <= endOfNextMonth);

        // By frequency
        analytics.ByFrequency = new ConMonByFrequency
        {
            ContinuousCount = requirements.Count(r => r.Frequency == MonitoringFrequency.Continuous),
            DailyCount = requirements.Count(r => r.Frequency == MonitoringFrequency.Daily),
            WeeklyCount = requirements.Count(r => r.Frequency == MonitoringFrequency.Weekly),
            MonthlyCount = requirements.Count(r => r.Frequency == MonitoringFrequency.Monthly),
            QuarterlyCount = requirements.Count(r => r.Frequency == MonitoringFrequency.Quarterly),
            AnnualCount = requirements.Count(r => r.Frequency == MonitoringFrequency.Annual || r.Frequency == MonitoringFrequency.SemiAnnual),
            OtherCount = requirements.Count(r => r.Frequency == MonitoringFrequency.OnChange || r.Frequency == MonitoringFrequency.Custom || r.Frequency == MonitoringFrequency.Biennial || r.Frequency == MonitoringFrequency.Triennial)
        };

        // Overdue activities (top 10)
        analytics.OverdueActivities = requirements
            .Where(r => r.IsActive && r.NextDueDate.HasValue && r.NextDueDate.Value < now)
            .OrderByDescending(r => (now - r.NextDueDate!.Value).TotalDays)
            .Take(10)
            .Select(r => new OverdueConMonItem
            {
                RequirementId = r.Id,
                RequirementName = r.RequirementName,
                ControlId = r.ControlId,
                ScheduledDate = r.NextDueDate!.Value,
                DaysOverdue = (int)(now - r.NextDueDate.Value).TotalDays,
                Priority = r.Priority,
                AssignedTo = r.AssignedTo ?? "Unassigned"
            })
            .ToList();

        // Recent completions (last 10)
        analytics.RecentCompletions = activities
            .Where(a => a.Status == "Completed" && a.CompletedDate.HasValue)
            .OrderByDescending(a => a.CompletedDate)
            .Take(10)
            .Select(a => new RecentConMonCompletion
            {
                ActivityId = a.Id,
                RequirementName = a.ConMonRequirement?.RequirementName ?? "Unknown",
                CompletedDate = a.CompletedDate!.Value,
                Result = a.Result,
                CompletedBy = a.CompletedBy ?? "Unknown"
            })
            .ToList();

        return analytics;
    }

    #endregion

    #region Excel Export Methods

    /// <summary>
    /// Exports POA&M Analytics to Excel
    /// </summary>
    public async Task<byte[]> ExportPOAMAnalyticsAsync()
    {
        var data = await GetPOAMAnalyticsAsync();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("POA&M Analytics");

        AddExcelHeader(ws, "POA&M Analytics Report", "Plan of Action and Milestones Analysis");

        int row = 5;

        // Summary section
        ws.Cell(row, 1).Value = "Summary";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 1).Style.Font.FontSize = 14;
        row++;

        AddSummaryRow(ws, ref row, "Total POA&Ms", data.TotalPOAMs.ToString());
        AddSummaryRow(ws, ref row, "Average Days to Close", $"{data.AverageDaysToClose:F1} days");
        AddSummaryRow(ws, ref row, "Closed This Month", data.ClosedThisMonth.ToString());
        AddSummaryRow(ws, ref row, "Closed Last Month", data.ClosedLastMonth.ToString());

        row += 2;

        // Status breakdown
        ws.Cell(row, 1).Value = "Status Breakdown";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        AddStatusTable(ws, ref row, new Dictionary<string, int>
        {
            ["To Do"] = data.ToDoCount,
            ["In Progress"] = data.InProgressCount,
            ["In Review"] = data.InReviewCount,
            ["Blocked"] = data.BlockedCount,
            ["Done"] = data.DoneCount
        });

        row += 2;

        // Risk distribution
        ws.Cell(row, 1).Value = "Risk Level Distribution (Open POA&Ms)";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        AddStatusTable(ws, ref row, new Dictionary<string, int>
        {
            ["Critical"] = data.CriticalRiskCount,
            ["High"] = data.HighRiskCount,
            ["Medium"] = data.MediumRiskCount,
            ["Low"] = data.LowRiskCount
        });

        row += 2;

        // Age distribution
        ws.Cell(row, 1).Value = "Age Distribution (Open POA&Ms)";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        AddStatusTable(ws, ref row, new Dictionary<string, int>
        {
            ["< 30 Days"] = data.AgeDistribution.Under30Days,
            ["30-60 Days"] = data.AgeDistribution.Days30To60,
            ["60-90 Days"] = data.AgeDistribution.Days60To90,
            ["> 90 Days"] = data.AgeDistribution.Over90Days
        });

        row += 2;

        // Overdue POAMs table
        if (data.OverduePOAMs.Any())
        {
            ws.Cell(row, 1).Value = "Overdue POA&Ms";
            ws.Cell(row, 1).Style.Font.Bold = true;
            row++;

            var headerRow = row;
            ws.Cell(row, 1).Value = "POA&M Number";
            ws.Cell(row, 2).Value = "Title";
            ws.Cell(row, 3).Value = "Risk Level";
            ws.Cell(row, 4).Value = "Due Date";
            ws.Cell(row, 5).Value = "Days Overdue";
            ws.Cell(row, 6).Value = "Assigned To";
            row++;

            foreach (var poam in data.OverduePOAMs)
            {
                ws.Cell(row, 1).Value = poam.POAMNumber;
                ws.Cell(row, 2).Value = poam.Title;
                ws.Cell(row, 3).Value = poam.RiskLevel;
                ws.Cell(row, 4).Value = poam.DueDate.ToString("yyyy-MM-dd");
                ws.Cell(row, 5).Value = poam.DaysOverdue;
                ws.Cell(row, 6).Value = poam.AssignedTo;

                if (poam.RiskLevel == "Critical" || poam.RiskLevel == "High")
                    ws.Cell(row, 3).Style.Font.FontColor = XLColor.FromHtml(DangerRed);

                row++;
            }

            FormatTableRange(ws, headerRow, 1, row - 1, 6);
        }

        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>
    /// Exports Vulnerability Analytics to Excel
    /// </summary>
    public async Task<byte[]> ExportVulnerabilityAnalyticsAsync()
    {
        var data = await GetVulnerabilityAnalyticsAsync();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Vulnerability Analytics");

        AddExcelHeader(ws, "Vulnerability Analytics Report", "Security Findings and Remediation Analysis");

        int row = 5;

        // Summary
        ws.Cell(row, 1).Value = "Summary";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 1).Style.Font.FontSize = 14;
        row++;

        AddSummaryRow(ws, ref row, "Total Open Findings", data.TotalFindings.ToString());
        AddSummaryRow(ws, ref row, "CAT I Findings", data.CATICount.ToString());
        AddSummaryRow(ws, ref row, "CAT II Findings", data.CATIICount.ToString());
        AddSummaryRow(ws, ref row, "CAT III Findings", data.CATIIICount.ToString());
        AddSummaryRow(ws, ref row, "Avg Days to Remediate", $"{data.AvgDaysToRemediate:F1} days");

        row += 2;

        // 30-day trends
        ws.Cell(row, 1).Value = "30-Day Trends";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        AddSummaryRow(ws, ref row, "New Findings", data.NewFindingsLast30Days.ToString());
        AddSummaryRow(ws, ref row, "Remediated", data.RemediatedLast30Days.ToString());
        AddSummaryRow(ws, ref row, "Net Change", data.NetChange.ToString());

        row += 2;

        // Top affected assets
        if (data.TopAffectedAssets.Any())
        {
            ws.Cell(row, 1).Value = "Top Affected Assets";
            ws.Cell(row, 1).Style.Font.Bold = true;
            row++;

            var headerRow = row;
            ws.Cell(row, 1).Value = "Asset Name";
            ws.Cell(row, 2).Value = "Total";
            ws.Cell(row, 3).Value = "CAT I";
            ws.Cell(row, 4).Value = "CAT II";
            ws.Cell(row, 5).Value = "CAT III";
            row++;

            foreach (var asset in data.TopAffectedAssets)
            {
                ws.Cell(row, 1).Value = asset.AssetName;
                ws.Cell(row, 2).Value = asset.TotalFindings;
                ws.Cell(row, 3).Value = asset.CATICount;
                ws.Cell(row, 4).Value = asset.CATIICount;
                ws.Cell(row, 5).Value = asset.CATIIICount;

                if (asset.CATICount > 0)
                    ws.Cell(row, 3).Style.Font.FontColor = XLColor.FromHtml(DangerRed);

                row++;
            }

            FormatTableRange(ws, headerRow, 1, row - 1, 5);
        }

        row += 2;

        // By benchmark
        if (data.ByBenchmark.Any())
        {
            ws.Cell(row, 1).Value = "Findings by Benchmark";
            ws.Cell(row, 1).Style.Font.Bold = true;
            row++;

            var headerRow = row;
            ws.Cell(row, 1).Value = "Benchmark";
            ws.Cell(row, 2).Value = "Total Rules";
            ws.Cell(row, 3).Value = "Open Findings";
            ws.Cell(row, 4).Value = "Compliance %";
            row++;

            foreach (var benchmark in data.ByBenchmark)
            {
                ws.Cell(row, 1).Value = benchmark.BenchmarkTitle;
                ws.Cell(row, 2).Value = benchmark.TotalRules;
                ws.Cell(row, 3).Value = benchmark.OpenFindings;
                ws.Cell(row, 4).Value = $"{benchmark.CompliancePercent:F1}%";
                row++;
            }

            FormatTableRange(ws, headerRow, 1, row - 1, 4);
        }

        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>
    /// Exports Control Compliance to Excel
    /// </summary>
    public async Task<byte[]> ExportControlComplianceAsync()
    {
        var data = await GetControlComplianceAsync();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Control Compliance");

        AddExcelHeader(ws, "Control Compliance Report", "RMF Control Implementation and Assessment Status");

        int row = 5;

        // Summary
        ws.Cell(row, 1).Value = "Summary";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 1).Style.Font.FontSize = 14;
        row++;

        AddSummaryRow(ws, ref row, "Total Controls", data.TotalControls.ToString());
        AddSummaryRow(ws, ref row, "Implemented", data.ImplementedCount.ToString());
        AddSummaryRow(ws, ref row, "Compliant", data.CompliantCount.ToString());
        AddSummaryRow(ws, ref row, "CCI Coverage", $"{data.CCICoveragePercent:F1}%");

        row += 2;

        // RMF Step Progress
        ws.Cell(row, 1).Value = "RMF Step Progress";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        AddStatusTable(ws, ref row, new Dictionary<string, int>
        {
            ["Categorize"] = data.RMFProgress.CategorizeComplete,
            ["Select"] = data.RMFProgress.SelectComplete,
            ["Implement"] = data.RMFProgress.ImplementComplete,
            ["Assess"] = data.RMFProgress.AssessComplete,
            ["Authorize"] = data.RMFProgress.AuthorizeComplete,
            ["Monitor"] = data.RMFProgress.MonitorComplete
        }, data.RMFProgress.TotalControls);

        row += 2;

        // Implementation status
        ws.Cell(row, 1).Value = "Implementation Status";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        AddStatusTable(ws, ref row, new Dictionary<string, int>
        {
            ["Implemented"] = data.ImplementedCount,
            ["Partially Implemented"] = data.PartiallyImplementedCount,
            ["Planned"] = data.PlannedCount,
            ["Not Implemented"] = data.NotImplementedCount,
            ["Not Applicable"] = data.NotApplicableCount
        });

        row += 2;

        // Control families
        if (data.ControlFamilies.Any())
        {
            ws.Cell(row, 1).Value = "Control Family Compliance";
            ws.Cell(row, 1).Style.Font.Bold = true;
            row++;

            var headerRow = row;
            ws.Cell(row, 1).Value = "Family";
            ws.Cell(row, 2).Value = "Family Name";
            ws.Cell(row, 3).Value = "Total";
            ws.Cell(row, 4).Value = "Implemented";
            ws.Cell(row, 5).Value = "Compliant";
            ws.Cell(row, 6).Value = "Compliance %";
            row++;

            foreach (var family in data.ControlFamilies)
            {
                ws.Cell(row, 1).Value = family.FamilyId;
                ws.Cell(row, 2).Value = family.FamilyName;
                ws.Cell(row, 3).Value = family.TotalControls;
                ws.Cell(row, 4).Value = family.ImplementedControls;
                ws.Cell(row, 5).Value = family.CompliantControls;
                ws.Cell(row, 6).Value = $"{family.CompliancePercent:F1}%";

                if (family.CompliancePercent >= 80)
                    ws.Cell(row, 6).Style.Font.FontColor = XLColor.FromHtml(SuccessGreen);
                else if (family.CompliancePercent < 50)
                    ws.Cell(row, 6).Style.Font.FontColor = XLColor.FromHtml(DangerRed);

                row++;
            }

            FormatTableRange(ws, headerRow, 1, row - 1, 6);
        }

        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>
    /// Exports ConMon Execution to Excel
    /// </summary>
    public async Task<byte[]> ExportConMonExecutionAsync()
    {
        var data = await GetConMonExecutionAsync();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("ConMon Execution");

        AddExcelHeader(ws, "Continuous Monitoring Report", "ConMon Schedule Adherence and Execution Analysis");

        int row = 5;

        // Summary
        ws.Cell(row, 1).Value = "Summary";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 1).Style.Font.FontSize = 14;
        row++;

        AddSummaryRow(ws, ref row, "Total Requirements", data.TotalRequirements.ToString());
        AddSummaryRow(ws, ref row, "Active Requirements", data.ActiveRequirements.ToString());
        AddSummaryRow(ws, ref row, "Adherence Rate", $"{data.AdherenceRate:F1}%");
        AddSummaryRow(ws, ref row, "Overdue Activities", data.OverdueCount.ToString());

        row += 2;

        // Upcoming
        ws.Cell(row, 1).Value = "Upcoming Activities";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        AddSummaryRow(ws, ref row, "Due This Week", data.DueThisWeek.ToString());
        AddSummaryRow(ws, ref row, "Due This Month", data.DueThisMonth.ToString());
        AddSummaryRow(ws, ref row, "Due Next Month", data.DueNextMonth.ToString());

        row += 2;

        // Results summary
        ws.Cell(row, 1).Value = "Activity Results";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        AddStatusTable(ws, ref row, new Dictionary<string, int>
        {
            ["Pass"] = data.PassCount,
            ["Fail"] = data.FailCount,
            ["Partial"] = data.PartialCount,
            ["Pending"] = data.PendingCount
        });

        row += 2;

        // Overdue activities
        if (data.OverdueActivities.Any())
        {
            ws.Cell(row, 1).Value = "Overdue Activities";
            ws.Cell(row, 1).Style.Font.Bold = true;
            row++;

            var headerRow = row;
            ws.Cell(row, 1).Value = "Requirement";
            ws.Cell(row, 2).Value = "Control ID";
            ws.Cell(row, 3).Value = "Scheduled Date";
            ws.Cell(row, 4).Value = "Days Overdue";
            ws.Cell(row, 5).Value = "Priority";
            ws.Cell(row, 6).Value = "Assigned To";
            row++;

            foreach (var item in data.OverdueActivities)
            {
                ws.Cell(row, 1).Value = item.RequirementName;
                ws.Cell(row, 2).Value = item.ControlId;
                ws.Cell(row, 3).Value = item.ScheduledDate.ToString("yyyy-MM-dd");
                ws.Cell(row, 4).Value = item.DaysOverdue;
                ws.Cell(row, 5).Value = item.Priority;
                ws.Cell(row, 6).Value = item.AssignedTo;

                if (item.Priority == "Critical" || item.Priority == "High")
                    ws.Cell(row, 5).Style.Font.FontColor = XLColor.FromHtml(DangerRed);

                row++;
            }

            FormatTableRange(ws, headerRow, 1, row - 1, 6);
        }

        row += 2;

        // Recent completions
        if (data.RecentCompletions.Any())
        {
            ws.Cell(row, 1).Value = "Recent Completions";
            ws.Cell(row, 1).Style.Font.Bold = true;
            row++;

            var headerRow = row;
            ws.Cell(row, 1).Value = "Requirement";
            ws.Cell(row, 2).Value = "Completed Date";
            ws.Cell(row, 3).Value = "Result";
            ws.Cell(row, 4).Value = "Completed By";
            row++;

            foreach (var item in data.RecentCompletions)
            {
                ws.Cell(row, 1).Value = item.RequirementName;
                ws.Cell(row, 2).Value = item.CompletedDate.ToString("yyyy-MM-dd HH:mm");
                ws.Cell(row, 3).Value = item.Result;
                ws.Cell(row, 4).Value = item.CompletedBy;

                if (item.Result == "Pass")
                    ws.Cell(row, 3).Style.Font.FontColor = XLColor.FromHtml(SuccessGreen);
                else if (item.Result == "Fail")
                    ws.Cell(row, 3).Style.Font.FontColor = XLColor.FromHtml(DangerRed);

                row++;
            }

            FormatTableRange(ws, headerRow, 1, row - 1, 4);
        }

        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>
    /// Exports all analytics to a multi-sheet Excel workbook
    /// </summary>
    public async Task<byte[]> ExportAllAnalyticsAsync()
    {
        var dashboard = await GetDashboardDataAsync();

        using var workbook = new XLWorkbook();

        // Executive Summary sheet
        var summarySheet = workbook.Worksheets.Add("Executive Summary");
        AddExcelHeader(summarySheet, "RMF Compliance Analytics", "Executive Summary Dashboard");

        int row = 5;
        summarySheet.Cell(row, 1).Value = "Key Performance Indicators";
        summarySheet.Cell(row, 1).Style.Font.Bold = true;
        summarySheet.Cell(row, 1).Style.Font.FontSize = 14;
        row++;

        AddSummaryRow(summarySheet, ref row, "Overall Compliance Rate", $"{dashboard.ExecutiveSummary.OverallComplianceRate:F1}%");
        AddSummaryRow(summarySheet, ref row, "Security Score", $"{dashboard.ExecutiveSummary.SecurityScore:F1}/100");
        AddSummaryRow(summarySheet, ref row, "Open POA&Ms", dashboard.ExecutiveSummary.OpenPOAMCount.ToString());
        AddSummaryRow(summarySheet, ref row, "High/Critical Risk POA&Ms", $"{dashboard.ExecutiveSummary.HighRiskPOAMCount + dashboard.ExecutiveSummary.CriticalRiskPOAMCount}");
        AddSummaryRow(summarySheet, ref row, "CAT I Findings", dashboard.ExecutiveSummary.CATIFindingsCount.ToString());
        AddSummaryRow(summarySheet, ref row, "Overdue ConMon Activities", dashboard.ExecutiveSummary.OverdueConMonCount.ToString());
        AddSummaryRow(summarySheet, ref row, "POA&Ms Closed This Month", dashboard.ExecutiveSummary.POAMsClosedThisMonth.ToString());
        AddSummaryRow(summarySheet, ref row, "Total Assets Monitored", dashboard.ExecutiveSummary.TotalAssets.ToString());
        AddSummaryRow(summarySheet, ref row, "Total Controls", dashboard.ExecutiveSummary.TotalControls.ToString());

        row += 2;
        summarySheet.Cell(row, 1).Value = $"Report Generated: {dashboard.GeneratedAt:yyyy-MM-dd HH:mm:ss} UTC";
        summarySheet.Cell(row, 1).Style.Font.Italic = true;

        summarySheet.Columns().AdjustToContents();

        // Add individual sheets using the export methods (inline for efficiency)
        await AddPOAMSheetAsync(workbook, dashboard.POAMAnalytics);
        await AddVulnerabilitySheetAsync(workbook, dashboard.VulnerabilityAnalytics);
        await AddControlComplianceSheetAsync(workbook, dashboard.ControlCompliance);
        await AddConMonSheetAsync(workbook, dashboard.ConMonExecution);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    #endregion

    #region Helper Methods

    private double CalculateSecurityScore(double complianceRate, int catIFindings, int openPOAMs, int criticalPOAMs, int overdueConMon)
    {
        // Start with compliance rate as base (0-40 points)
        double score = complianceRate * 0.4;

        // CAT I findings penalty (up to -30 points)
        score -= Math.Min(catIFindings * 3, 30);

        // Open POA&M penalty (up to -15 points)
        score -= Math.Min(openPOAMs * 0.5, 15);

        // Critical POA&M extra penalty (up to -10 points)
        score -= Math.Min(criticalPOAMs * 2, 10);

        // Overdue ConMon penalty (up to -5 points)
        score -= Math.Min(overdueConMon * 1, 5);

        // Add base points for having a working system (20 points)
        score += 20;

        return Math.Max(0, Math.Min(100, Math.Round(score, 1)));
    }

    private void AddExcelHeader(IXLWorksheet ws, string title, string subtitle)
    {
        ws.Cell(1, 1).Value = title;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 18;
        ws.Cell(1, 1).Style.Font.FontColor = XLColor.White;
        ws.Cell(1, 1).Style.Fill.BackgroundColor = XLColor.FromHtml(PrimaryBlue);
        ws.Range(1, 1, 1, 6).Merge();
        ws.Row(1).Height = 30;

        ws.Cell(2, 1).Value = subtitle;
        ws.Cell(2, 1).Style.Font.Italic = true;
        ws.Cell(2, 1).Style.Fill.BackgroundColor = XLColor.FromHtml(LightGray);
        ws.Range(2, 1, 2, 6).Merge();

        ws.Cell(3, 1).Value = $"Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC";
        ws.Cell(3, 1).Style.Font.FontSize = 9;
    }

    private void AddSummaryRow(IXLWorksheet ws, ref int row, string label, string value)
    {
        ws.Cell(row, 1).Value = label;
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 2).Value = value;
        ws.Cell(row, 2).Style.Font.FontColor = XLColor.FromHtml(PrimaryBlue);
        row++;
    }

    private void AddStatusTable(IXLWorksheet ws, ref int row, Dictionary<string, int> items, int? total = null)
    {
        var headerRow = row;
        ws.Cell(row, 1).Value = "Status";
        ws.Cell(row, 2).Value = "Count";
        if (total.HasValue)
            ws.Cell(row, 3).Value = "Percent";
        row++;

        foreach (var item in items)
        {
            ws.Cell(row, 1).Value = item.Key;
            ws.Cell(row, 2).Value = item.Value;
            if (total.HasValue && total.Value > 0)
                ws.Cell(row, 3).Value = $"{(double)item.Value / total.Value * 100:F1}%";
            row++;
        }

        FormatTableRange(ws, headerRow, 1, row - 1, total.HasValue ? 3 : 2);
    }

    private void FormatTableRange(IXLWorksheet ws, int startRow, int startCol, int endRow, int endCol)
    {
        var range = ws.Range(startRow, startCol, endRow, endCol);

        // Header styling
        var headerRange = ws.Range(startRow, startCol, startRow, endCol);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Font.FontColor = XLColor.White;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml(HeaderGray);

        // Add borders
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
    }

    private Task AddPOAMSheetAsync(XLWorkbook workbook, POAMAnalyticsViewModel data)
    {
        var ws = workbook.Worksheets.Add("POA&M Analytics");
        AddExcelHeader(ws, "POA&M Analytics", "Plan of Action and Milestones Analysis");

        int row = 5;

        // Status breakdown
        ws.Cell(row, 1).Value = "Status Breakdown";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        AddStatusTable(ws, ref row, new Dictionary<string, int>
        {
            ["To Do"] = data.ToDoCount,
            ["In Progress"] = data.InProgressCount,
            ["In Review"] = data.InReviewCount,
            ["Blocked"] = data.BlockedCount,
            ["Done"] = data.DoneCount
        }, data.TotalPOAMs);

        row += 2;

        // Risk distribution
        ws.Cell(row, 1).Value = "Risk Distribution (Open)";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        AddStatusTable(ws, ref row, new Dictionary<string, int>
        {
            ["Critical"] = data.CriticalRiskCount,
            ["High"] = data.HighRiskCount,
            ["Medium"] = data.MediumRiskCount,
            ["Low"] = data.LowRiskCount
        });

        ws.Columns().AdjustToContents();
        return Task.CompletedTask;
    }

    private Task AddVulnerabilitySheetAsync(XLWorkbook workbook, VulnerabilityAnalyticsViewModel data)
    {
        var ws = workbook.Worksheets.Add("Vulnerabilities");
        AddExcelHeader(ws, "Vulnerability Analytics", "Security Findings Analysis");

        int row = 5;

        ws.Cell(row, 1).Value = "CAT Distribution";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        AddStatusTable(ws, ref row, new Dictionary<string, int>
        {
            ["CAT I"] = data.CATICount,
            ["CAT II"] = data.CATIICount,
            ["CAT III"] = data.CATIIICount
        }, data.TotalFindings);

        ws.Columns().AdjustToContents();
        return Task.CompletedTask;
    }

    private Task AddControlComplianceSheetAsync(XLWorkbook workbook, ControlComplianceViewModel data)
    {
        var ws = workbook.Worksheets.Add("Control Compliance");
        AddExcelHeader(ws, "Control Compliance", "RMF Control Implementation Status");

        int row = 5;

        ws.Cell(row, 1).Value = "Implementation Status";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        AddStatusTable(ws, ref row, new Dictionary<string, int>
        {
            ["Implemented"] = data.ImplementedCount,
            ["Partially Implemented"] = data.PartiallyImplementedCount,
            ["Planned"] = data.PlannedCount,
            ["Not Implemented"] = data.NotImplementedCount,
            ["Not Applicable"] = data.NotApplicableCount
        }, data.TotalControls);

        ws.Columns().AdjustToContents();
        return Task.CompletedTask;
    }

    private Task AddConMonSheetAsync(XLWorkbook workbook, ConMonExecutionViewModel data)
    {
        var ws = workbook.Worksheets.Add("ConMon Execution");
        AddExcelHeader(ws, "ConMon Execution", "Continuous Monitoring Schedule Adherence");

        int row = 5;

        ws.Cell(row, 1).Value = "Schedule Adherence";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;

        AddSummaryRow(ws, ref row, "Adherence Rate", $"{data.AdherenceRate:F1}%");
        AddSummaryRow(ws, ref row, "Completed", data.CompletedCount.ToString());
        AddSummaryRow(ws, ref row, "Overdue", data.OverdueCount.ToString());
        AddSummaryRow(ws, ref row, "Skipped", data.SkippedCount.ToString());

        ws.Columns().AdjustToContents();
        return Task.CompletedTask;
    }

    #endregion
}
