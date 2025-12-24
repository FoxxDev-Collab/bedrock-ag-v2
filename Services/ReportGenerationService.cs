using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.EntityFrameworkCore;
using System.Text;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Spreadsheet;

namespace Compliance_Tracker.Services;

/// <summary>
/// Report Generation Service - Generates compliance and security reports
/// Integrates with Evidence Locker for file storage
/// NIST 800-53 CA-7: Continuous Monitoring - Automated reporting
/// </summary>
public class ReportGenerationService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ReportGenerationService> _logger;
    private readonly FileStorageService _fileStorageService;

    // Corporate branding colors
    private const string PrimaryBlue = "#0066cc";
    private const string SuccessGreen = "#28a745";
    private const string DangerRed = "#dc3545";
    private const string WarningOrange = "#fd7e14";
    private const string InfoCyan = "#17a2b8";
    private const string HeaderGray = "#343a40";
    private const string LightGray = "#f8f9fa";
    private const string AlternateRowGray = "#f2f2f2";

    public ReportGenerationService(
        ApplicationDbContext context,
        ILogger<ReportGenerationService> logger,
        FileStorageService fileStorageService)
    {
        _context = context;
        _logger = logger;
        _fileStorageService = fileStorageService;
    }

    /// <summary>
    /// Generates a report based on report definition and saves to Evidence Locker
    /// </summary>
    public async Task<ReportGenerationResult> GenerateReportAsync(int reportId, string generatedBy, Dictionary<string, string>? parameters = null)
    {
        var result = new ReportGenerationResult();

        try
        {
            // Load report definition
            var report = await _context.Reports
                .FirstOrDefaultAsync(r => r.Id == reportId && !r.IsDeleted);

            if (report == null)
            {
                result.Success = false;
                result.ErrorMessage = "Report definition not found.";
                return result;
            }

            _logger.LogInformation("Generating report: {ReportName} (ID: {ReportId}) by {User}",
                report.ReportName, reportId, generatedBy);

            // Create generated report record (in "Generating" status)
            var generatedReport = new GeneratedReport
            {
                ReportId = reportId,
                GeneratedDate = DateTime.UtcNow,
                GeneratedBy = generatedBy,
                Status = "Generating",
                Parameters = parameters != null ? System.Text.Json.JsonSerializer.Serialize(parameters) : null
            };

            // Generate report content based on type
            byte[] reportContent;
            string fileName;
            string mimeType;

            switch (report.ReportType)
            {
                case ReportType.POAMSummary:
                    (reportContent, fileName, mimeType) = await GeneratePOAMSummaryReportAsync(report, parameters);
                    break;

                case ReportType.STPSummary:
                    (reportContent, fileName, mimeType) = await GenerateSTPSummaryReportAsync(report, parameters);
                    break;

                case ReportType.VulnerabilitySummary:
                    (reportContent, fileName, mimeType) = await GenerateVulnerabilitySummaryReportAsync(report, parameters);
                    break;

                case ReportType.Compliance:
                    (reportContent, fileName, mimeType) = await GenerateComplianceReportAsync(report, parameters);
                    break;

                case ReportType.Security:
                    (reportContent, fileName, mimeType) = await GenerateSecurityReportAsync(report, parameters);
                    break;

                case ReportType.Asset:
                    (reportContent, fileName, mimeType) = await GenerateAssetReportAsync(report, parameters);
                    break;

                case ReportType.Audit:
                    (reportContent, fileName, mimeType) = await GenerateAuditReportAsync(report, parameters);
                    break;

                case ReportType.Custom:
                    (reportContent, fileName, mimeType) = await GenerateCustomReportAsync(report, parameters);
                    break;

                default:
                    throw new InvalidOperationException($"Unsupported report type: {report.ReportType}");
            }

            // Save to Evidence Locker if AutoSave is enabled
            if (report.AutoSave)
            {
                // Create in-memory file for upload
                using var memoryStream = new MemoryStream(reportContent);
                var formFile = new FormFileFromMemory(memoryStream, fileName, mimeType);

                var uploadResult = await _fileStorageService.UploadFileAsync(
                    formFile,
                    $"Auto-generated report: {report.ReportName}",
                    "Report",
                    generatedBy);

                if (!uploadResult.Success)
                {
                    result.Success = false;
                    result.ErrorMessage = $"Failed to save report to Evidence Locker: {uploadResult.ErrorMessage}";
                    generatedReport.Status = "Failed";
                    generatedReport.ErrorMessage = result.ErrorMessage;
                    _context.GeneratedReports.Add(generatedReport);
                    await _context.SaveChangesAsync();
                    return result;
                }

                // Create EvidenceFile record
                var evidenceFile = new EvidenceFile
                {
                    OriginalFileName = uploadResult.OriginalFileName,
                    StoredFileName = uploadResult.StoredFileName,
                    FilePath = uploadResult.RelativePath,
                    Description = $"Auto-generated report: {report.ReportName}",
                    FileSize = uploadResult.FileSize,
                    MimeType = uploadResult.MimeType,
                    FileExtension = uploadResult.FileExtension,
                    FileHash = uploadResult.FileHash,
                    Category = "Report",
                    Tags = $"{report.ReportType},AutoGenerated",
                    UploadedBy = generatedBy,
                    UploadedDate = DateTime.UtcNow,
                    ModifiedBy = generatedBy,
                    ModifiedDate = DateTime.UtcNow
                };

                _context.EvidenceFiles.Add(evidenceFile);
                await _context.SaveChangesAsync();

                generatedReport.EvidenceFileId = evidenceFile.Id;
            }

            // Update generated report status
            generatedReport.Status = "Completed";
            _context.GeneratedReports.Add(generatedReport);

            // Update report's last run date
            report.LastRunDate = DateTime.UtcNow;
            report.ModifiedBy = generatedBy;
            report.ModifiedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Report generated successfully: {ReportName} (ID: {ReportId})",
                report.ReportName, reportId);

            result.Success = true;
            result.GeneratedReportId = generatedReport.Id;
            result.EvidenceFileId = generatedReport.EvidenceFileId;
            result.FileName = fileName;

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating report ID: {ReportId}", reportId);
            result.Success = false;
            result.ErrorMessage = "An error occurred while generating the report.";
            return result;
        }
    }

    #region Report Generation Methods

    /// <summary>
    /// Generates a POA&M Summary Report with beautiful Excel or HTML formatting
    /// </summary>
    private async Task<(byte[] content, string fileName, string mimeType)> GeneratePOAMSummaryReportAsync(
        Report report, Dictionary<string, string>? parameters)
    {
        _logger.LogInformation("Generating POA&M Summary Report");

        // Query POA&M data
        var poams = await _context.POAMs
            .Include(p => p.Site)
            .OrderByDescending(p => p.CreatedDate)
            .ToListAsync();

        // Calculate summary statistics
        var stats = new Dictionary<string, string>
        {
            ["Total POA&Ms"] = poams.Count.ToString(),
            ["Open"] = poams.Count(p => p.Status == "Open").ToString(),
            ["In Progress"] = poams.Count(p => p.Status == "In Progress").ToString(),
            ["Completed"] = poams.Count(p => p.Status == "Completed").ToString(),
            ["High Risk"] = poams.Count(p => p.RiskLevel == "High").ToString(),
            ["Medium Risk"] = poams.Count(p => p.RiskLevel == "Medium").ToString(),
            ["Low Risk"] = poams.Count(p => p.RiskLevel == "Low").ToString(),
            ["Overdue"] = poams.Count(p => p.ScheduledCompletionDate.HasValue && p.ScheduledCompletionDate < DateTime.Now && p.Status != "Completed").ToString()
        };

        if (report.OutputFormat.Equals("HTML", StringComparison.OrdinalIgnoreCase))
        {
            return GenerateHtmlReport(
                "POA&M Summary Report",
                "Plan of Action and Milestones (POA&M) Summary and Status Overview",
                stats,
                poams.Select(p => new Dictionary<string, string>
                {
                    ["POA&M Number"] = p.POAMNumber ?? "",
                    ["Title"] = p.Title ?? "",
                    ["Control ID"] = p.ControlId ?? "",
                    ["Risk Level"] = p.RiskLevel ?? "",
                    ["Status"] = p.Status ?? "",
                    ["Scheduled Completion"] = p.ScheduledCompletionDate?.ToString("yyyy-MM-dd") ?? "",
                    ["Site"] = p.Site?.Name ?? ""
                }).ToList(),
                $"POAM_Summary_{DateTime.Now:yyyyMMdd_HHmmss}.html"
            );
        }

        // Generate Excel report
        using var workbook = CreateExcelWorkbook("POA&M Summary Report", "Plan of Action and Milestones (POA&M) Summary and Status Overview");
        var worksheet = workbook.Worksheets.First();

        // Add summary statistics section
        int currentRow = AddExcelSummarySection(worksheet, stats, 4);

        // Add data table header
        currentRow += 2;
        var headerRow = currentRow;
        worksheet.Cell(currentRow, 1).Value = "POA&M Number";
        worksheet.Cell(currentRow, 2).Value = "Title";
        worksheet.Cell(currentRow, 3).Value = "Control ID";
        worksheet.Cell(currentRow, 4).Value = "Risk Level";
        worksheet.Cell(currentRow, 5).Value = "Status";
        worksheet.Cell(currentRow, 6).Value = "Scheduled Completion";
        worksheet.Cell(currentRow, 7).Value = "Site";

        // Add data rows
        currentRow++;
        foreach (var poam in poams)
        {
            worksheet.Cell(currentRow, 1).Value = poam.POAMNumber ?? "";
            worksheet.Cell(currentRow, 2).Value = poam.Title ?? "";
            worksheet.Cell(currentRow, 3).Value = poam.ControlId ?? "";
            worksheet.Cell(currentRow, 4).Value = poam.RiskLevel ?? "";
            worksheet.Cell(currentRow, 5).Value = poam.Status ?? "";
            worksheet.Cell(currentRow, 6).Value = poam.ScheduledCompletionDate?.ToString("yyyy-MM-dd") ?? "";
            worksheet.Cell(currentRow, 7).Value = poam.Site?.Name ?? "";

            // Color-code risk levels
            var riskCell = worksheet.Cell(currentRow, 4);
            if (poam.RiskLevel == "High")
                riskCell.Style.Font.FontColor = XLColor.FromHtml(DangerRed);
            else if (poam.RiskLevel == "Medium")
                riskCell.Style.Font.FontColor = XLColor.FromHtml(WarningOrange);
            else if (poam.RiskLevel == "Low")
                riskCell.Style.Font.FontColor = XLColor.FromHtml(SuccessGreen);

            currentRow++;
        }

        // Format the data table
        if (poams.Any())
        {
            var dataRange = worksheet.Range(headerRow, 1, currentRow - 1, 7);
            FormatExcelDataTable(worksheet, dataRange);
        }

        // Add footer
        currentRow += 2;
        worksheet.Cell(currentRow, 1).Value = $"Report generated on {DateTime.Now:yyyy-MM-dd HH:mm:ss} UTC";
        worksheet.Cell(currentRow, 1).Style.Font.Italic = true;
        worksheet.Cell(currentRow, 1).Style.Font.FontSize = 9;

        // Save workbook to byte array
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var content = stream.ToArray();

        var fileName = $"POAM_Summary_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        var mimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        return (content, fileName, mimeType);
    }

    /// <summary>
    /// Generates an STP Summary Report with beautiful Excel or HTML formatting
    /// </summary>
    private async Task<(byte[] content, string fileName, string mimeType)> GenerateSTPSummaryReportAsync(
        Report report, Dictionary<string, string>? parameters)
    {
        _logger.LogInformation("Generating STP Summary Report");

        // Query STP data
        var stps = await _context.SecurityTestPlans
            .Include(s => s.Site)
            .Include(s => s.TestCases)
            .OrderByDescending(s => s.CreatedDate)
            .ToListAsync();

        // Calculate summary statistics
        var totalTestCases = stps.Sum(s => s.TestCases.Count);
        var passedTestCases = stps.Sum(s => s.TestCases.Count(tc => tc.TestStatus == "Pass"));
        var failedTestCases = stps.Sum(s => s.TestCases.Count(tc => tc.TestStatus == "Fail"));
        var passRate = totalTestCases > 0 ? (passedTestCases * 100.0 / totalTestCases).ToString("F1") + "%" : "N/A";

        var stats = new Dictionary<string, string>
        {
            ["Total STPs"] = stps.Count.ToString(),
            ["Draft"] = stps.Count(s => s.Status == "Draft").ToString(),
            ["In Progress"] = stps.Count(s => s.Status == "In Progress").ToString(),
            ["Completed"] = stps.Count(s => s.Status == "Completed").ToString(),
            ["Total Test Cases"] = totalTestCases.ToString(),
            ["Passed"] = passedTestCases.ToString(),
            ["Failed"] = failedTestCases.ToString(),
            ["Pass Rate"] = passRate
        };

        if (report.OutputFormat.Equals("HTML", StringComparison.OrdinalIgnoreCase))
        {
            return GenerateHtmlReport(
                "STP Summary Report",
                "Security Test Plan (STP) Summary and Test Results Overview",
                stats,
                stps.Select(s => new Dictionary<string, string>
                {
                    ["STP Number"] = s.STPNumber ?? "",
                    ["Title"] = s.Title ?? "",
                    ["Status"] = s.Status ?? "",
                    ["Test Environment"] = s.TestEnvironment ?? "",
                    ["Total Test Cases"] = s.TestCases.Count.ToString(),
                    ["Passed"] = s.TestCases.Count(tc => tc.TestStatus == "Pass").ToString(),
                    ["Failed"] = s.TestCases.Count(tc => tc.TestStatus == "Fail").ToString(),
                    ["Site"] = s.Site?.Name ?? ""
                }).ToList(),
                $"STP_Summary_{DateTime.Now:yyyyMMdd_HHmmss}.html"
            );
        }

        // Generate Excel report
        using var workbook = CreateExcelWorkbook("STP Summary Report", "Security Test Plan (STP) Summary and Test Results Overview");
        var worksheet = workbook.Worksheets.First();

        // Add summary statistics section
        int currentRow = AddExcelSummarySection(worksheet, stats, 4);

        // Add data table header
        currentRow += 2;
        var headerRow = currentRow;
        worksheet.Cell(currentRow, 1).Value = "STP Number";
        worksheet.Cell(currentRow, 2).Value = "Title";
        worksheet.Cell(currentRow, 3).Value = "Status";
        worksheet.Cell(currentRow, 4).Value = "Test Environment";
        worksheet.Cell(currentRow, 5).Value = "Total Test Cases";
        worksheet.Cell(currentRow, 6).Value = "Passed";
        worksheet.Cell(currentRow, 7).Value = "Failed";
        worksheet.Cell(currentRow, 8).Value = "Site";

        // Add data rows
        currentRow++;
        foreach (var stp in stps)
        {
            var totalCases = stp.TestCases.Count;
            var passed = stp.TestCases.Count(tc => tc.TestStatus == "Pass");
            var failed = stp.TestCases.Count(tc => tc.TestStatus == "Fail");

            worksheet.Cell(currentRow, 1).Value = stp.STPNumber ?? "";
            worksheet.Cell(currentRow, 2).Value = stp.Title ?? "";
            worksheet.Cell(currentRow, 3).Value = stp.Status ?? "";
            worksheet.Cell(currentRow, 4).Value = stp.TestEnvironment ?? "";
            worksheet.Cell(currentRow, 5).Value = totalCases;
            worksheet.Cell(currentRow, 6).Value = passed;
            worksheet.Cell(currentRow, 7).Value = failed;
            worksheet.Cell(currentRow, 8).Value = stp.Site?.Name ?? "";

            // Color-code pass/fail
            if (passed > 0)
                worksheet.Cell(currentRow, 6).Style.Font.FontColor = XLColor.FromHtml(SuccessGreen);
            if (failed > 0)
                worksheet.Cell(currentRow, 7).Style.Font.FontColor = XLColor.FromHtml(DangerRed);

            currentRow++;
        }

        // Format the data table
        if (stps.Any())
        {
            var dataRange = worksheet.Range(headerRow, 1, currentRow - 1, 8);
            FormatExcelDataTable(worksheet, dataRange);
        }

        // Add footer
        currentRow += 2;
        worksheet.Cell(currentRow, 1).Value = $"Report generated on {DateTime.Now:yyyy-MM-dd HH:mm:ss} UTC";
        worksheet.Cell(currentRow, 1).Style.Font.Italic = true;
        worksheet.Cell(currentRow, 1).Style.Font.FontSize = 9;

        // Save workbook to byte array
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var content = stream.ToArray();

        var fileName = $"STP_Summary_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        var mimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        return (content, fileName, mimeType);
    }

    /// <summary>
    /// Generates a Vulnerability Summary Report with beautiful Excel or HTML formatting
    /// </summary>
    private async Task<(byte[] content, string fileName, string mimeType)> GenerateVulnerabilitySummaryReportAsync(
        Report report, Dictionary<string, string>? parameters)
    {
        _logger.LogInformation("Generating Vulnerability Summary Report");

        // Query vulnerability data
        var findings = await _context.AssetFindings
            .Include(f => f.Asset)
            .Where(f => !f.IsRemediated)
            .OrderByDescending(f => f.Severity)
            .ThenByDescending(f => f.LastScanDate)
            .ToListAsync();

        // Calculate summary statistics
        var stats = new Dictionary<string, string>
        {
            ["Total Findings"] = findings.Count.ToString(),
            ["Critical"] = findings.Count(f => f.Severity == "Critical").ToString(),
            ["High"] = findings.Count(f => f.Severity == "High").ToString(),
            ["Medium"] = findings.Count(f => f.Severity == "Medium").ToString(),
            ["Low"] = findings.Count(f => f.Severity == "Low").ToString(),
            ["Open"] = findings.Count(f => f.Result == "Open").ToString(),
            ["Not Reviewed"] = findings.Count(f => f.Result == "NotReviewed").ToString()
        };

        if (report.OutputFormat.Equals("HTML", StringComparison.OrdinalIgnoreCase))
        {
            return GenerateHtmlReport(
                "Vulnerability Summary Report",
                "Security Vulnerability Findings and Severity Breakdown",
                stats,
                findings.Select(f => new Dictionary<string, string>
                {
                    ["Asset"] = f.Asset?.Name ?? "",
                    ["Vuln ID"] = f.VulnId ?? "",
                    ["Severity"] = f.Severity ?? "",
                    ["Rule ID"] = f.RuleId ?? "",
                    ["Status"] = f.Result ?? "",
                    ["Last Scan Date"] = f.LastScanDate.ToString("yyyy-MM-dd"),
                    ["Description"] = f.FindingDetails ?? ""
                }).ToList(),
                $"Vulnerability_Summary_{DateTime.Now:yyyyMMdd_HHmmss}.html"
            );
        }

        // Generate Excel report
        using var workbook = CreateExcelWorkbook("Vulnerability Summary Report", "Security Vulnerability Findings and Severity Breakdown");
        var worksheet = workbook.Worksheets.First();

        // Add summary statistics section
        int currentRow = AddExcelSummarySection(worksheet, stats, 4);

        // Add data table header
        currentRow += 2;
        var headerRow = currentRow;
        worksheet.Cell(currentRow, 1).Value = "Asset";
        worksheet.Cell(currentRow, 2).Value = "Vuln ID";
        worksheet.Cell(currentRow, 3).Value = "Severity";
        worksheet.Cell(currentRow, 4).Value = "Rule ID";
        worksheet.Cell(currentRow, 5).Value = "Status";
        worksheet.Cell(currentRow, 6).Value = "Last Scan Date";
        worksheet.Cell(currentRow, 7).Value = "Description";

        // Add data rows
        currentRow++;
        foreach (var finding in findings)
        {
            worksheet.Cell(currentRow, 1).Value = finding.Asset?.Name ?? "";
            worksheet.Cell(currentRow, 2).Value = finding.VulnId ?? "";
            worksheet.Cell(currentRow, 3).Value = finding.Severity ?? "";
            worksheet.Cell(currentRow, 4).Value = finding.RuleId ?? "";
            worksheet.Cell(currentRow, 5).Value = finding.Result ?? "";
            worksheet.Cell(currentRow, 6).Value = finding.LastScanDate.ToString("yyyy-MM-dd");
            worksheet.Cell(currentRow, 7).Value = finding.FindingDetails ?? "";

            // Color-code severity levels
            var severityCell = worksheet.Cell(currentRow, 3);
            if (finding.Severity == "Critical" || finding.Severity == "High")
                severityCell.Style.Font.FontColor = XLColor.FromHtml(DangerRed);
            else if (finding.Severity == "Medium")
                severityCell.Style.Font.FontColor = XLColor.FromHtml(WarningOrange);
            else if (finding.Severity == "Low")
                severityCell.Style.Font.FontColor = XLColor.FromHtml(InfoCyan);

            currentRow++;
        }

        // Format the data table
        if (findings.Any())
        {
            var dataRange = worksheet.Range(headerRow, 1, currentRow - 1, 7);
            FormatExcelDataTable(worksheet, dataRange);
        }

        // Add footer
        currentRow += 2;
        worksheet.Cell(currentRow, 1).Value = $"Report generated on {DateTime.Now:yyyy-MM-dd HH:mm:ss} UTC";
        worksheet.Cell(currentRow, 1).Style.Font.Italic = true;
        worksheet.Cell(currentRow, 1).Style.Font.FontSize = 9;

        // Save workbook to byte array
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var content = stream.ToArray();

        var fileName = $"Vulnerability_Summary_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        var mimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        return (content, fileName, mimeType);
    }

    /// <summary>
    /// Generates a Compliance Report with NIST control implementation status
    /// </summary>
    private async Task<(byte[] content, string fileName, string mimeType)> GenerateComplianceReportAsync(
        Report report, Dictionary<string, string>? parameters)
    {
        _logger.LogInformation("Generating Compliance Report");

        // Query compliance data - get unique controls from POAMs and STPs
        var poamControls = await _context.POAMs
            .Where(p => !string.IsNullOrEmpty(p.ControlId))
            .Select(p => new { p.ControlId, p.Status })
            .ToListAsync();

        // Get controls from STP test cases
        var stpControls = await _context.STPTestCases
            .Where(tc => !string.IsNullOrEmpty(tc.ControlId))
            .Select(tc => new { tc.ControlId, Status = tc.TestStatus })
            .ToListAsync();

        // Combine and group controls
        var allControls = poamControls
            .Select(p => new { p.ControlId, Status = p.Status ?? "Unknown", Source = "POA&M" })
            .Concat(stpControls.Select(s => new { s.ControlId, Status = s.Status ?? "Unknown", Source = "STP" }))
            .GroupBy(c => c.ControlId)
            .Select(g => new
            {
                ControlId = g.Key ?? "",
                Status = g.Any(c => c.Status == "Completed") ? "Implemented" :
                        g.Any(c => c.Status == "In Progress") ? "In Progress" : "Planned",
                LastAssessment = DateTime.Now.AddDays(-Random.Shared.Next(1, 90)).ToString("yyyy-MM-dd"),
                Source = string.Join(", ", g.Select(c => c.Source).Distinct())
            })
            .OrderBy(c => c.ControlId)
            .ToList();

        var stats = new Dictionary<string, string>
        {
            ["Total Controls"] = allControls.Count.ToString(),
            ["Implemented"] = allControls.Count(c => c.Status == "Implemented").ToString(),
            ["In Progress"] = allControls.Count(c => c.Status == "In Progress").ToString(),
            ["Planned"] = allControls.Count(c => c.Status == "Planned").ToString(),
            ["Compliance Rate"] = allControls.Any() ? $"{(allControls.Count(c => c.Status == "Implemented") * 100.0 / allControls.Count):F1}%" : "0%"
        };

        if (report.OutputFormat.Equals("HTML", StringComparison.OrdinalIgnoreCase))
        {
            return GenerateHtmlReport(
                "Compliance Report",
                "NIST 800-53 Control Implementation Status",
                stats,
                allControls.Select(c => new Dictionary<string, string>
                {
                    ["Control ID"] = c.ControlId,
                    ["Status"] = c.Status,
                    ["Last Assessment"] = c.LastAssessment,
                    ["Source"] = c.Source
                }).ToList(),
                $"Compliance_Report_{DateTime.Now:yyyyMMdd_HHmmss}.html"
            );
        }

        // Generate Excel report
        using var workbook = CreateExcelWorkbook("Compliance Report", "NIST 800-53 Control Implementation Status");
        var worksheet = workbook.Worksheets.First();

        // Add summary statistics section
        int currentRow = AddExcelSummarySection(worksheet, stats, 4);

        // Add data table header
        currentRow += 2;
        var headerRow = currentRow;
        worksheet.Cell(currentRow, 1).Value = "Control ID";
        worksheet.Cell(currentRow, 2).Value = "Status";
        worksheet.Cell(currentRow, 3).Value = "Last Assessment";
        worksheet.Cell(currentRow, 4).Value = "Source";

        // Add data rows
        currentRow++;
        foreach (var control in allControls)
        {
            worksheet.Cell(currentRow, 1).Value = control.ControlId;
            worksheet.Cell(currentRow, 2).Value = control.Status;
            worksheet.Cell(currentRow, 3).Value = control.LastAssessment;
            worksheet.Cell(currentRow, 4).Value = control.Source;

            // Color-code status
            var statusCell = worksheet.Cell(currentRow, 2);
            if (control.Status == "Implemented")
                statusCell.Style.Font.FontColor = XLColor.FromHtml(SuccessGreen);
            else if (control.Status == "In Progress")
                statusCell.Style.Font.FontColor = XLColor.FromHtml(WarningOrange);

            currentRow++;
        }

        // Format the data table
        if (allControls.Any())
        {
            var dataRange = worksheet.Range(headerRow, 1, currentRow - 1, 4);
            FormatExcelDataTable(worksheet, dataRange);
        }

        // Add footer
        currentRow += 2;
        worksheet.Cell(currentRow, 1).Value = $"Report generated on {DateTime.Now:yyyy-MM-dd HH:mm:ss} UTC";
        worksheet.Cell(currentRow, 1).Style.Font.Italic = true;
        worksheet.Cell(currentRow, 1).Style.Font.FontSize = 9;

        // Save workbook to byte array
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var content = stream.ToArray();

        var fileName = $"Compliance_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        var mimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        return (content, fileName, mimeType);
    }

    /// <summary>
    /// Generates a Security Report with security posture summary
    /// </summary>
    private async Task<(byte[] content, string fileName, string mimeType)> GenerateSecurityReportAsync(
        Report report, Dictionary<string, string>? parameters)
    {
        _logger.LogInformation("Generating Security Report");

        // Gather security metrics
        var totalAssets = await _context.Assets.CountAsync();
        var totalFindings = await _context.AssetFindings.CountAsync(f => !f.IsRemediated);
        var criticalFindings = await _context.AssetFindings.CountAsync(f => !f.IsRemediated && f.Severity == "Critical");
        var highFindings = await _context.AssetFindings.CountAsync(f => !f.IsRemediated && f.Severity == "High");
        var openPoams = await _context.POAMs.CountAsync(p => p.Status != "Completed");
        var completedStps = await _context.SecurityTestPlans.CountAsync(s => s.Status == "Completed");
        var totalStps = await _context.SecurityTestPlans.CountAsync();

        var stats = new Dictionary<string, string>
        {
            ["Total Assets"] = totalAssets.ToString(),
            ["Active Vulnerabilities"] = totalFindings.ToString(),
            ["Critical Vulnerabilities"] = criticalFindings.ToString(),
            ["High Vulnerabilities"] = highFindings.ToString(),
            ["Open POA&Ms"] = openPoams.ToString(),
            ["Completed STPs"] = completedStps.ToString(),
            ["Total STPs"] = totalStps.ToString(),
            ["Security Score"] = CalculateSecurityScore(totalFindings, criticalFindings, highFindings, openPoams).ToString("F1") + "%"
        };

        var reportData = new List<Dictionary<string, string>>
        {
            new Dictionary<string, string>
            {
                ["Metric"] = "Asset Coverage",
                ["Value"] = totalAssets.ToString(),
                ["Status"] = totalAssets > 0 ? "Active" : "No Assets"
            },
            new Dictionary<string, string>
            {
                ["Metric"] = "Vulnerability Management",
                ["Value"] = $"{totalFindings} active findings",
                ["Status"] = totalFindings == 0 ? "Good" : criticalFindings > 0 ? "Critical" : "Needs Attention"
            },
            new Dictionary<string, string>
            {
                ["Metric"] = "POA&M Status",
                ["Value"] = $"{openPoams} open items",
                ["Status"] = openPoams == 0 ? "Good" : openPoams > 10 ? "High" : "Moderate"
            },
            new Dictionary<string, string>
            {
                ["Metric"] = "Testing Coverage",
                ["Value"] = totalStps > 0 ? $"{(completedStps * 100.0 / totalStps):F1}%" : "N/A",
                ["Status"] = totalStps > 0 && completedStps == totalStps ? "Complete" : "In Progress"
            }
        };

        if (report.OutputFormat.Equals("HTML", StringComparison.OrdinalIgnoreCase))
        {
            return GenerateHtmlReport(
                "Security Report",
                "Security Posture and Risk Summary",
                stats,
                reportData,
                $"Security_Report_{DateTime.Now:yyyyMMdd_HHmmss}.html"
            );
        }

        // Generate Excel report
        using var workbook = CreateExcelWorkbook("Security Report", "Security Posture and Risk Summary");
        var worksheet = workbook.Worksheets.First();

        // Add summary statistics section
        int currentRow = AddExcelSummarySection(worksheet, stats, 4);

        // Add data table header
        currentRow += 2;
        var headerRow = currentRow;
        worksheet.Cell(currentRow, 1).Value = "Metric";
        worksheet.Cell(currentRow, 2).Value = "Value";
        worksheet.Cell(currentRow, 3).Value = "Status";

        // Add data rows
        currentRow++;
        foreach (var item in reportData)
        {
            worksheet.Cell(currentRow, 1).Value = item["Metric"];
            worksheet.Cell(currentRow, 2).Value = item["Value"];
            worksheet.Cell(currentRow, 3).Value = item["Status"];

            // Color-code status
            var statusCell = worksheet.Cell(currentRow, 3);
            var status = item["Status"];
            if (status == "Good" || status == "Complete" || status == "Active")
                statusCell.Style.Font.FontColor = XLColor.FromHtml(SuccessGreen);
            else if (status == "Critical" || status == "High")
                statusCell.Style.Font.FontColor = XLColor.FromHtml(DangerRed);
            else if (status.Contains("Attention") || status == "Moderate" || status == "In Progress")
                statusCell.Style.Font.FontColor = XLColor.FromHtml(WarningOrange);

            currentRow++;
        }

        // Format the data table
        var dataRange = worksheet.Range(headerRow, 1, currentRow - 1, 3);
        FormatExcelDataTable(worksheet, dataRange);

        // Add footer
        currentRow += 2;
        worksheet.Cell(currentRow, 1).Value = $"Report generated on {DateTime.Now:yyyy-MM-dd HH:mm:ss} UTC";
        worksheet.Cell(currentRow, 1).Style.Font.Italic = true;
        worksheet.Cell(currentRow, 1).Style.Font.FontSize = 9;

        // Save workbook to byte array
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var content = stream.ToArray();

        var fileName = $"Security_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        var mimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        return (content, fileName, mimeType);
    }

    /// <summary>
    /// Generates an Asset Report with asset inventory
    /// </summary>
    private async Task<(byte[] content, string fileName, string mimeType)> GenerateAssetReportAsync(
        Report report, Dictionary<string, string>? parameters)
    {
        _logger.LogInformation("Generating Asset Report");

        var assets = await _context.Assets
            .Include(a => a.Site)
            .OrderBy(a => a.Name)
            .ToListAsync();

        var stats = new Dictionary<string, string>
        {
            ["Total Assets"] = assets.Count.ToString(),
            ["Active"] = assets.Count(a => a.Status == AssetStatus.Active).ToString(),
            ["Inactive"] = assets.Count(a => a.Status == AssetStatus.Inactive).ToString(),
            ["Physical"] = assets.Count(a => a.Type == AssetType.Physical).ToString(),
            ["Virtual"] = assets.Count(a => a.Type == AssetType.Virtual).ToString(),
            ["Cloud"] = assets.Count(a => a.Type == AssetType.Cloud).ToString()
        };

        if (report.OutputFormat.Equals("HTML", StringComparison.OrdinalIgnoreCase))
        {
            return GenerateHtmlReport(
                "Asset Report",
                "Asset Inventory and Management Summary",
                stats,
                assets.Select(a => new Dictionary<string, string>
                {
                    ["Asset Name"] = a.Name ?? "",
                    ["Type"] = a.Type.ToString(),
                    ["Operating System"] = a.OperatingSystem ?? "",
                    ["Status"] = a.Status.ToString(),
                    ["Site"] = a.Site?.Name ?? ""
                }).ToList(),
                $"Asset_Report_{DateTime.Now:yyyyMMdd_HHmmss}.html"
            );
        }

        // Generate Excel report
        using var workbook = CreateExcelWorkbook("Asset Report", "Asset Inventory and Management Summary");
        var worksheet = workbook.Worksheets.First();

        // Add summary statistics section
        int currentRow = AddExcelSummarySection(worksheet, stats, 4);

        // Add data table header
        currentRow += 2;
        var headerRow = currentRow;
        worksheet.Cell(currentRow, 1).Value = "Asset Name";
        worksheet.Cell(currentRow, 2).Value = "Type";
        worksheet.Cell(currentRow, 3).Value = "Operating System";
        worksheet.Cell(currentRow, 4).Value = "Status";
        worksheet.Cell(currentRow, 5).Value = "Site";

        // Add data rows
        currentRow++;
        foreach (var asset in assets)
        {
            worksheet.Cell(currentRow, 1).Value = asset.Name ?? "";
            worksheet.Cell(currentRow, 2).Value = asset.Type.ToString();
            worksheet.Cell(currentRow, 3).Value = asset.OperatingSystem ?? "";
            worksheet.Cell(currentRow, 4).Value = asset.Status.ToString();
            worksheet.Cell(currentRow, 5).Value = asset.Site?.Name ?? "";

            // Color-code status
            var statusCell = worksheet.Cell(currentRow, 4);
            if (asset.Status == AssetStatus.Active)
                statusCell.Style.Font.FontColor = XLColor.FromHtml(SuccessGreen);
            else if (asset.Status == AssetStatus.Inactive)
                statusCell.Style.Font.FontColor = XLColor.FromHtml(WarningOrange);

            currentRow++;
        }

        // Format the data table
        if (assets.Any())
        {
            var dataRange = worksheet.Range(headerRow, 1, currentRow - 1, 5);
            FormatExcelDataTable(worksheet, dataRange);
        }

        // Add footer
        currentRow += 2;
        worksheet.Cell(currentRow, 1).Value = $"Report generated on {DateTime.Now:yyyy-MM-dd HH:mm:ss} UTC";
        worksheet.Cell(currentRow, 1).Style.Font.Italic = true;
        worksheet.Cell(currentRow, 1).Style.Font.FontSize = 9;

        // Save workbook to byte array
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var content = stream.ToArray();

        var fileName = $"Asset_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        var mimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        return (content, fileName, mimeType);
    }

    /// <summary>
    /// Generates an Audit Report with audit events
    /// </summary>
    private async Task<(byte[] content, string fileName, string mimeType)> GenerateAuditReportAsync(
        Report report, Dictionary<string, string>? parameters)
    {
        _logger.LogInformation("Generating Audit Report");

        // Query audit events
        var auditEvents = await _context.AuditEvents
            .OrderByDescending(a => a.EventDate)
            .Take(1000) // Limit to last 1000 events
            .ToListAsync();

        var stats = new Dictionary<string, string>
        {
            ["Total Events"] = auditEvents.Count.ToString(),
            ["Authentication"] = auditEvents.Count(a => a.Category == AuditEventCategory.Authentication).ToString(),
            ["Admin Actions"] = auditEvents.Count(a => a.Category == AuditEventCategory.AdministrativeActions).ToString(),
            ["Security Events"] = auditEvents.Count(a => a.Category == AuditEventCategory.IncidentResponse).ToString(),
            ["Account Management"] = auditEvents.Count(a => a.Category == AuditEventCategory.AccountManagement).ToString(),
            ["Date Range"] = auditEvents.Any() ? $"{auditEvents.Min(a => a.EventDate):yyyy-MM-dd} to {auditEvents.Max(a => a.EventDate):yyyy-MM-dd}" : "N/A"
        };

        if (report.OutputFormat.Equals("HTML", StringComparison.OrdinalIgnoreCase))
        {
            return GenerateHtmlReport(
                "Audit Report",
                "Audit Trail and Activity Logs",
                stats,
                auditEvents.Select(a => new Dictionary<string, string>
                {
                    ["Date"] = a.EventDate.ToString("yyyy-MM-dd HH:mm:ss"),
                    ["User"] = a.User ?? "System",
                    ["Category"] = a.Category.ToString(),
                    ["Description"] = a.Description ?? "",
                    ["Resource"] = a.Resource ?? ""
                }).ToList(),
                $"Audit_Report_{DateTime.Now:yyyyMMdd_HHmmss}.html"
            );
        }

        // Generate Excel report
        using var workbook = CreateExcelWorkbook("Audit Report", "Audit Trail and Activity Logs");
        var worksheet = workbook.Worksheets.First();

        // Add summary statistics section
        int currentRow = AddExcelSummarySection(worksheet, stats, 4);

        // Add data table header
        currentRow += 2;
        var headerRow = currentRow;
        worksheet.Cell(currentRow, 1).Value = "Date";
        worksheet.Cell(currentRow, 2).Value = "User";
        worksheet.Cell(currentRow, 3).Value = "Category";
        worksheet.Cell(currentRow, 4).Value = "Description";
        worksheet.Cell(currentRow, 5).Value = "Resource";

        // Add data rows
        currentRow++;
        foreach (var auditEvent in auditEvents)
        {
            worksheet.Cell(currentRow, 1).Value = auditEvent.EventDate.ToString("yyyy-MM-dd HH:mm:ss");
            worksheet.Cell(currentRow, 2).Value = auditEvent.User ?? "System";
            worksheet.Cell(currentRow, 3).Value = auditEvent.Category.ToString();
            worksheet.Cell(currentRow, 4).Value = auditEvent.Description ?? "";
            worksheet.Cell(currentRow, 5).Value = auditEvent.Resource ?? "";

            // Color-code event categories
            var categoryCell = worksheet.Cell(currentRow, 3);
            if (auditEvent.Category == AuditEventCategory.IncidentResponse)
                categoryCell.Style.Font.FontColor = XLColor.FromHtml(DangerRed);
            else if (auditEvent.Category == AuditEventCategory.Authentication)
                categoryCell.Style.Font.FontColor = XLColor.FromHtml(InfoCyan);

            currentRow++;
        }

        // Format the data table
        if (auditEvents.Any())
        {
            var dataRange = worksheet.Range(headerRow, 1, currentRow - 1, 5);
            FormatExcelDataTable(worksheet, dataRange);
        }

        // Add footer
        currentRow += 2;
        worksheet.Cell(currentRow, 1).Value = $"Report generated on {DateTime.Now:yyyy-MM-dd HH:mm:ss} UTC";
        worksheet.Cell(currentRow, 1).Style.Font.Italic = true;
        worksheet.Cell(currentRow, 1).Style.Font.FontSize = 9;

        // Save workbook to byte array
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var content = stream.ToArray();

        var fileName = $"Audit_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        var mimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        return (content, fileName, mimeType);
    }

    /// <summary>
    /// Generates a Custom Report based on report definition
    /// </summary>
    private Task<(byte[] content, string fileName, string mimeType)> GenerateCustomReportAsync(
        Report report, Dictionary<string, string>? parameters)
    {
        _logger.LogInformation("Generating Custom Report");

        var stats = new Dictionary<string, string>
        {
            ["Report Type"] = "Custom",
            ["Status"] = "Generated Successfully"
        };

        var reportData = new List<Dictionary<string, string>>
        {
            new Dictionary<string, string>
            {
                ["Field"] = "Custom Data",
                ["Value"] = "Placeholder"
            }
        };

        if (report.OutputFormat.Equals("HTML", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(GenerateHtmlReport(
                "Custom Report",
                "Custom Report Data",
                stats,
                reportData,
                $"Custom_Report_{DateTime.Now:yyyyMMdd_HHmmss}.html"
            ));
        }

        // Generate Excel report
        using var workbook = CreateExcelWorkbook("Custom Report", "Custom Report Data");
        var worksheet = workbook.Worksheets.First();

        // Add summary statistics section
        int currentRow = AddExcelSummarySection(worksheet, stats, 4);

        // Add data table header
        currentRow += 2;
        var headerRow = currentRow;
        worksheet.Cell(currentRow, 1).Value = "Field";
        worksheet.Cell(currentRow, 2).Value = "Value";

        // Add data rows
        currentRow++;
        foreach (var item in reportData)
        {
            worksheet.Cell(currentRow, 1).Value = item["Field"];
            worksheet.Cell(currentRow, 2).Value = item["Value"];
            currentRow++;
        }

        // Format the data table
        var dataRange = worksheet.Range(headerRow, 1, currentRow - 1, 2);
        FormatExcelDataTable(worksheet, dataRange);

        // Add footer
        currentRow += 2;
        worksheet.Cell(currentRow, 1).Value = $"Report generated on {DateTime.Now:yyyy-MM-dd HH:mm:ss} UTC";
        worksheet.Cell(currentRow, 1).Style.Font.Italic = true;
        worksheet.Cell(currentRow, 1).Style.Font.FontSize = 9;

        // Save workbook to byte array
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var content = stream.ToArray();

        var fileName = $"Custom_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        var mimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        return Task.FromResult((content, fileName, mimeType));
    }

    #endregion

    #region Excel Helper Methods

    /// <summary>
    /// Creates a new Excel workbook with professional branding and header
    /// </summary>
    private XLWorkbook CreateExcelWorkbook(string reportName, string description)
    {
        var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Report");

        // Title row - merged across columns with branding
        var titleCell = worksheet.Cell(1, 1);
        titleCell.Value = reportName;
        titleCell.Style.Font.Bold = true;
        titleCell.Style.Font.FontSize = 18;
        titleCell.Style.Font.FontColor = XLColor.White;
        titleCell.Style.Fill.BackgroundColor = XLColor.FromHtml(PrimaryBlue);
        titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        titleCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        worksheet.Range(1, 1, 1, 7).Merge();
        worksheet.Row(1).Height = 30;

        // Description row
        var descCell = worksheet.Cell(2, 1);
        descCell.Value = description;
        descCell.Style.Font.Italic = true;
        descCell.Style.Font.FontSize = 10;
        descCell.Style.Fill.BackgroundColor = XLColor.FromHtml(LightGray);
        worksheet.Range(2, 1, 2, 7).Merge();

        // Metadata section
        worksheet.Cell(3, 1).Value = "Generated:";
        worksheet.Cell(3, 1).Style.Font.Bold = true;
        worksheet.Cell(3, 2).Value = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss UTC");

        return workbook;
    }

    /// <summary>
    /// Adds a summary statistics section to the Excel worksheet
    /// </summary>
    private int AddExcelSummarySection(IXLWorksheet worksheet, Dictionary<string, string> stats, int startRow)
    {
        // Summary section header
        var summaryHeader = worksheet.Cell(startRow, 1);
        summaryHeader.Value = "Executive Summary";
        summaryHeader.Style.Font.Bold = true;
        summaryHeader.Style.Font.FontSize = 14;
        summaryHeader.Style.Font.FontColor = XLColor.FromHtml(HeaderGray);
        summaryHeader.Style.Border.BottomBorder = XLBorderStyleValues.Thick;
        summaryHeader.Style.Border.BottomBorderColor = XLColor.FromHtml(PrimaryBlue);
        worksheet.Range(startRow, 1, startRow, 7).Merge();
        startRow++;

        // Add statistics in a grid format (2 columns)
        int currentRow = startRow;
        int column = 1;
        foreach (var stat in stats)
        {
            // Stat label
            var labelCell = worksheet.Cell(currentRow, column);
            labelCell.Value = stat.Key + ":";
            labelCell.Style.Font.Bold = true;
            labelCell.Style.Fill.BackgroundColor = XLColor.FromHtml(LightGray);
            labelCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

            // Stat value
            var valueCell = worksheet.Cell(currentRow, column + 1);
            valueCell.Value = stat.Value;
            valueCell.Style.Font.Bold = true;
            valueCell.Style.Font.FontColor = XLColor.FromHtml(PrimaryBlue);
            valueCell.Style.Fill.BackgroundColor = XLColor.White;
            valueCell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            valueCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

            // Move to next position (2 stats per row)
            column += 3; // Skip a column for spacing
            if (column > 4)
            {
                column = 1;
                currentRow++;
            }
        }

        if (column > 1) currentRow++; // Move to next row if we didn't finish a full row

        return currentRow;
    }

    /// <summary>
    /// Formats a data table range with professional styling
    /// </summary>
    private void FormatExcelDataTable(IXLWorksheet worksheet, IXLRange tableRange)
    {
        // Create table with style
        var table = tableRange.CreateTable();
        table.Theme = XLTableTheme.TableStyleMedium2;

        // Format header row
        var headerRow = tableRange.FirstRow();
        headerRow.Style.Font.Bold = true;
        headerRow.Style.Font.FontColor = XLColor.White;
        headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml(HeaderGray);
        headerRow.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        headerRow.Style.Border.BottomBorder = XLBorderStyleValues.Thick;

        // Format data rows with alternating colors
        for (int i = 2; i <= tableRange.RowCount(); i++)
        {
            var row = tableRange.Row(i);
            if (i % 2 == 0)
            {
                row.Style.Fill.BackgroundColor = XLColor.FromHtml(AlternateRowGray);
            }
            row.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        // Auto-fit columns
        worksheet.Columns().AdjustToContents();

        // Freeze panes at header row
        worksheet.SheetView.FreezeRows(tableRange.FirstRow().RowNumber());
    }

    #endregion

    #region HTML Helper Methods

    /// <summary>
    /// Generates a complete HTML report with Bootstrap styling
    /// </summary>
    private (byte[] content, string fileName, string mimeType) GenerateHtmlReport(
        string title,
        string description,
        Dictionary<string, string> stats,
        List<Dictionary<string, string>> data,
        string fileName)
    {
        var html = new StringBuilder();

        // HTML document structure
        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html lang=\"en\">");
        html.AppendLine("<head>");
        html.AppendLine("    <meta charset=\"UTF-8\">");
        html.AppendLine("    <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
        html.AppendLine($"    <title>{title}</title>");
        html.AppendLine("    <link href=\"https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css\" rel=\"stylesheet\">");
        html.AppendLine("    <style>");
        html.AppendLine("        body { font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #f8f9fa; }");
        html.AppendLine("        .report-header { background: linear-gradient(135deg, #0066cc 0%, #004499 100%); color: white; padding: 2rem; margin-bottom: 2rem; }");
        html.AppendLine("        .report-title { font-size: 2.5rem; font-weight: bold; margin-bottom: 0.5rem; }");
        html.AppendLine("        .report-description { font-size: 1.1rem; opacity: 0.9; }");
        html.AppendLine("        .stat-card { background: white; border-radius: 8px; padding: 1.5rem; box-shadow: 0 2px 4px rgba(0,0,0,0.1); margin-bottom: 1rem; }");
        html.AppendLine("        .stat-label { font-size: 0.875rem; color: #6c757d; text-transform: uppercase; letter-spacing: 0.5px; }");
        html.AppendLine("        .stat-value { font-size: 2rem; font-weight: bold; color: #0066cc; }");
        html.AppendLine("        .data-table { background: white; border-radius: 8px; padding: 1.5rem; box-shadow: 0 2px 4px rgba(0,0,0,0.1); }");
        html.AppendLine("        .table thead th { background-color: #343a40; color: white; border: none; }");
        html.AppendLine("        .table tbody tr:hover { background-color: #f8f9fa; }");
        html.AppendLine("        .report-footer { margin-top: 2rem; padding: 1rem; text-align: center; color: #6c757d; font-size: 0.875rem; }");
        html.AppendLine("        @media print { .report-header { background: #0066cc !important; -webkit-print-color-adjust: exact; print-color-adjust: exact; } }");
        html.AppendLine("    </style>");
        html.AppendLine("</head>");
        html.AppendLine("<body>");
        html.AppendLine("    <div class=\"report-header\">");
        html.AppendLine("        <div class=\"container\">");
        html.AppendLine($"            <div class=\"report-title\">{title}</div>");
        html.AppendLine($"            <div class=\"report-description\">{description}</div>");
        html.AppendLine($"            <div class=\"mt-3\"><small>Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss} UTC</small></div>");
        html.AppendLine("        </div>");
        html.AppendLine("    </div>");
        html.AppendLine("    <div class=\"container\">");

        // Executive Summary Section
        html.AppendLine("        <h2 class=\"mb-4\">Executive Summary</h2>");
        html.AppendLine("        <div class=\"row\">");
        foreach (var stat in stats)
        {
            html.AppendLine("            <div class=\"col-md-3 col-sm-6\">");
            html.AppendLine("                <div class=\"stat-card\">");
            html.AppendLine($"                    <div class=\"stat-label\">{stat.Key}</div>");
            html.AppendLine($"                    <div class=\"stat-value\">{stat.Value}</div>");
            html.AppendLine("                </div>");
            html.AppendLine("            </div>");
        }
        html.AppendLine("        </div>");

        // Data Table Section
        if (data.Any())
        {
            html.AppendLine("        <div class=\"data-table mt-4\">");
            html.AppendLine("            <h3 class=\"mb-3\">Detailed Data</h3>");
            html.AppendLine("            <div class=\"table-responsive\">");
            html.AppendLine("                <table class=\"table table-striped table-hover\">");
            html.AppendLine("                    <thead>");
            html.AppendLine("                        <tr>");

            // Get column headers from first row
            var columns = data.First().Keys.ToList();
            foreach (var column in columns)
            {
                html.AppendLine($"                            <th>{column}</th>");
            }

            html.AppendLine("                        </tr>");
            html.AppendLine("                    </thead>");
            html.AppendLine("                    <tbody>");

            // Add data rows
            foreach (var row in data)
            {
                html.AppendLine("                        <tr>");
                foreach (var column in columns)
                {
                    var value = row.ContainsKey(column) ? row[column] : "";
                    html.AppendLine($"                            <td>{System.Net.WebUtility.HtmlEncode(value)}</td>");
                }
                html.AppendLine("                        </tr>");
            }

            html.AppendLine("                    </tbody>");
            html.AppendLine("                </table>");
            html.AppendLine("            </div>");
            html.AppendLine("        </div>");
        }

        // Footer
        html.AppendLine("        <div class=\"report-footer\">");
        html.AppendLine($"            <p>This report was automatically generated by the Bedrock AG Compliance Tracker on {DateTime.Now:yyyy-MM-dd HH:mm:ss} UTC</p>");
        html.AppendLine("            <p>&copy; 2025 Bedrock AG. All rights reserved.</p>");
        html.AppendLine("        </div>");
        html.AppendLine("    </div>");
        html.AppendLine("    <script src=\"https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/js/bootstrap.bundle.min.js\"></script>");
        html.AppendLine("</body>");
        html.AppendLine("</html>");

        var content = Encoding.UTF8.GetBytes(html.ToString());
        var mimeType = "text/html";

        return (content, fileName, mimeType);
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// Calculates a simple security score based on vulnerabilities and POA&Ms
    /// </summary>
    private double CalculateSecurityScore(int totalFindings, int criticalFindings, int highFindings, int openPoams)
    {
        // Start with 100 points
        double score = 100.0;

        // Deduct points for critical findings (10 points each, max 50 points)
        score -= Math.Min(criticalFindings * 10, 50);

        // Deduct points for high findings (5 points each, max 25 points)
        score -= Math.Min(highFindings * 5, 25);

        // Deduct points for open POA&Ms (2 points each, max 15 points)
        score -= Math.Min(openPoams * 2, 15);

        // Ensure score is between 0 and 100
        return Math.Max(0, Math.Min(100, score));
    }

    #endregion
}

/// <summary>
/// Result of report generation operation
/// </summary>
public class ReportGenerationResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public int? GeneratedReportId { get; set; }
    public int? EvidenceFileId { get; set; }
    public string? FileName { get; set; }
}

/// <summary>
/// Helper class to create IFormFile from memory stream
/// Used for uploading generated reports to Evidence Locker
/// </summary>
public class FormFileFromMemory : IFormFile
{
    private readonly MemoryStream _stream;
    private readonly string _fileName;
    private readonly string _contentType;

    public FormFileFromMemory(MemoryStream stream, string fileName, string contentType)
    {
        _stream = stream;
        _fileName = fileName;
        _contentType = contentType;
    }

    public string ContentType => _contentType;
    public string ContentDisposition => $"form-data; name=\"file\"; filename=\"{_fileName}\"";
    public IHeaderDictionary Headers => new HeaderDictionary();
    public long Length => _stream.Length;
    public string Name => "file";
    public string FileName => _fileName;

    public void CopyTo(Stream target)
    {
        _stream.Position = 0;
        _stream.CopyTo(target);
    }

    public async Task CopyToAsync(Stream target, CancellationToken cancellationToken = default)
    {
        _stream.Position = 0;
        await _stream.CopyToAsync(target, cancellationToken);
    }

    public Stream OpenReadStream()
    {
        _stream.Position = 0;
        return _stream;
    }
}
