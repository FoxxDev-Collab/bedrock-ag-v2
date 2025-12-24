using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

/// <summary>
/// Report Center Controller - Manages report definitions and generation
/// NIST 800-53 CA-7: Continuous Monitoring - Automated reporting
/// </summary>
[Authorize]
public class ReportCenterController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ReportCenterController> _logger;
    private readonly ReportGenerationService _reportGenerationService;

    public ReportCenterController(
        ApplicationDbContext context,
        ILogger<ReportCenterController> logger,
        ReportGenerationService reportGenerationService)
    {
        _context = context;
        _logger = logger;
        _reportGenerationService = reportGenerationService;
    }

    /// <summary>
    /// GET: ReportCenter/Index - Display all report definitions with filtering
    /// </summary>
    public async Task<IActionResult> Index(string? search, string? reportType, string? category)
    {
        try
        {
            var query = _context.Reports
                .Where(r => !r.IsDeleted)
                .AsQueryable();

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(r =>
                    r.ReportName.Contains(search) ||
                    (r.Description != null && r.Description.Contains(search)));
            }

            // Apply report type filter
            if (!string.IsNullOrWhiteSpace(reportType) && Enum.TryParse<ReportType>(reportType, out var parsedType))
            {
                query = query.Where(r => r.ReportType == parsedType);
            }

            // Apply category filter
            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(r => r.ReportCategory == category);
            }

            var reports = await query
                .Include(r => r.GeneratedReports)
                .OrderByDescending(r => r.CreatedDate)
                .ToListAsync();

            // Calculate statistics
            var totalReports = reports.Count;
            var scheduledReports = reports.Count(r => r.IsScheduled);
            var totalGenerated = await _context.GeneratedReports.CountAsync();
            var generatedThisMonth = await _context.GeneratedReports
                .Where(g => g.GeneratedDate.Month == DateTime.Now.Month &&
                           g.GeneratedDate.Year == DateTime.Now.Year)
                .CountAsync();

            ViewData["TotalReports"] = totalReports;
            ViewData["ScheduledReports"] = scheduledReports;
            ViewData["TotalGenerated"] = totalGenerated;
            ViewData["GeneratedThisMonth"] = generatedThisMonth;
            ViewData["Search"] = search;
            ViewData["ReportType"] = reportType;
            ViewData["Category"] = category;

            _logger.LogInformation("Report Center Index accessed by {User}, found {Count} reports",
                User.Identity?.Name, totalReports);

            return View(reports);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading Report Center index");
            TempData["ErrorMessage"] = "An error occurred while loading reports.";
            return View(new List<Report>());
        }
    }

    /// <summary>
    /// GET: ReportCenter/Details/5 - View report details and generation history
    /// </summary>
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            TempData["ErrorMessage"] = "Report ID not provided.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var report = await _context.Reports
                .Include(r => r.GeneratedReports)
                    .ThenInclude(g => g.EvidenceFile)
                .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);

            if (report == null)
            {
                TempData["ErrorMessage"] = "Report not found.";
                return RedirectToAction(nameof(Index));
            }

            _logger.LogInformation("Report details viewed: {ReportName} (ID: {Id}) by {User}",
                report.ReportName, id, User.Identity?.Name);

            return View(report);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading report details for ID: {Id}", id);
            TempData["ErrorMessage"] = "An error occurred while loading report details.";
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// GET: ReportCenter/Create - Display create form
    /// </summary>
    public IActionResult Create()
    {
        var report = new Report
        {
            OutputFormat = "Excel",
            AccessLevel = "Internal",
            ReportCategory = "General"
        };

        return View(report);
    }

    /// <summary>
    /// POST: ReportCenter/Create - Create new report definition
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Report report)
    {
        try
        {
            var username = User.Identity?.Name ?? "Unknown";

            // Set audit fields
            report.CreatedBy = username;
            report.CreatedDate = DateTime.UtcNow;
            report.ModifiedBy = username;
            report.ModifiedDate = DateTime.UtcNow;

            // If scheduled, set next run date
            if (report.IsScheduled && report.ScheduleFrequency != null)
            {
                report.NextRunDate = CalculateNextRunDate(report.ScheduleFrequency);
            }

            _context.Reports.Add(report);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Report created: {ReportName} (ID: {Id}) by {User}",
                report.ReportName, report.Id, username);

            TempData["SuccessMessage"] = $"Report '{report.ReportName}' created successfully.";
            return RedirectToAction(nameof(Details), new { id = report.Id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating report: {ReportName}", report?.ReportName);
            TempData["ErrorMessage"] = "An error occurred while creating the report.";
            return View(report);
        }
    }

    /// <summary>
    /// GET: ReportCenter/Edit/5 - Display edit form
    /// </summary>
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            TempData["ErrorMessage"] = "Report ID not provided.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var report = await _context.Reports
                .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);

            if (report == null)
            {
                TempData["ErrorMessage"] = "Report not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(report);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading report for edit: {Id}", id);
            TempData["ErrorMessage"] = "An error occurred while loading the report.";
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// POST: ReportCenter/Edit/5 - Update report definition
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Report report)
    {
        if (id != report.Id)
        {
            TempData["ErrorMessage"] = "Report ID mismatch.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var existingReport = await _context.Reports
                .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);

            if (existingReport == null)
            {
                TempData["ErrorMessage"] = "Report not found.";
                return RedirectToAction(nameof(Index));
            }

            var username = User.Identity?.Name ?? "Unknown";

            // Update fields
            existingReport.ReportName = report.ReportName;
            existingReport.Description = report.Description;
            existingReport.ReportType = report.ReportType;
            existingReport.ReportCategory = report.ReportCategory;
            existingReport.ReportDefinition = report.ReportDefinition;
            existingReport.IsScheduled = report.IsScheduled;
            existingReport.ScheduleFrequency = report.ScheduleFrequency;
            existingReport.OutputFormat = report.OutputFormat;
            existingReport.AutoSave = report.AutoSave;
            existingReport.AccessLevel = report.AccessLevel;
            existingReport.IsPublic = report.IsPublic;

            // Update scheduling
            if (existingReport.IsScheduled && existingReport.ScheduleFrequency != null)
            {
                existingReport.NextRunDate = CalculateNextRunDate(existingReport.ScheduleFrequency);
            }
            else
            {
                existingReport.NextRunDate = null;
            }

            // Update audit fields
            existingReport.ModifiedBy = username;
            existingReport.ModifiedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Report updated: {ReportName} (ID: {Id}) by {User}",
                existingReport.ReportName, id, username);

            TempData["SuccessMessage"] = $"Report '{existingReport.ReportName}' updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating report ID: {Id}", id);
            TempData["ErrorMessage"] = "An error occurred while updating the report.";
            return View(report);
        }
    }

    /// <summary>
    /// POST: ReportCenter/Delete/5 - Soft delete report
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var report = await _context.Reports
                .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);

            if (report == null)
            {
                TempData["ErrorMessage"] = "Report not found.";
                return RedirectToAction(nameof(Index));
            }

            var username = User.Identity?.Name ?? "Unknown";

            // Soft delete
            report.IsDeleted = true;
            report.DeletedDate = DateTime.UtcNow;
            report.DeletedBy = username;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Report deleted: {ReportName} (ID: {Id}) by {User}",
                report.ReportName, id, username);

            TempData["SuccessMessage"] = $"Report '{report.ReportName}' deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting report ID: {Id}", id);
            TempData["ErrorMessage"] = "An error occurred while deleting the report.";
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// POST: ReportCenter/Generate/5 - Generate report now
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(int id, Dictionary<string, string>? parameters = null)
    {
        try
        {
            var username = User.Identity?.Name ?? "Unknown";

            _logger.LogInformation("Report generation requested for ID: {Id} by {User}", id, username);

            var result = await _reportGenerationService.GenerateReportAsync(id, username, parameters);

            if (result.Success)
            {
                TempData["SuccessMessage"] = $"Report generated successfully. File: {result.FileName}";

                if (result.EvidenceFileId.HasValue)
                {
                    TempData["InfoMessage"] = "Report saved to Evidence Locker.";
                }
            }
            else
            {
                TempData["ErrorMessage"] = $"Report generation failed: {result.ErrorMessage}";
            }

            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating report ID: {Id}", id);
            TempData["ErrorMessage"] = "An error occurred while generating the report.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    /// <summary>
    /// GET: ReportCenter/GeneratedReports - View all generated reports
    /// </summary>
    public async Task<IActionResult> GeneratedReports(int? reportId, string? status, int page = 1, int pageSize = 50)
    {
        try
        {
            var query = _context.GeneratedReports
                .Include(g => g.Report)
                .Include(g => g.EvidenceFile)
                .AsQueryable();

            // Filter by report
            if (reportId.HasValue)
            {
                query = query.Where(g => g.ReportId == reportId.Value);
                var report = await _context.Reports.FindAsync(reportId.Value);
                ViewData["ReportName"] = report?.ReportName;
            }

            // Filter by status
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(g => g.Status == status);
            }

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var generatedReports = await query
                .OrderByDescending(g => g.GeneratedDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewData["CurrentPage"] = page;
            ViewData["TotalPages"] = totalPages;
            ViewData["TotalCount"] = totalCount;
            ViewData["ReportId"] = reportId;
            ViewData["Status"] = status;
            ViewData["PageSize"] = pageSize;

            _logger.LogInformation("Generated reports viewed by {User}, found {Count} reports",
                User.Identity?.Name, totalCount);

            return View(generatedReports);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading generated reports");
            TempData["ErrorMessage"] = "An error occurred while loading generated reports.";
            return View(new List<GeneratedReport>());
        }
    }

    /// <summary>
    /// POST: ReportCenter/DeleteGeneratedReport/5 - Delete a generated report instance
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteGeneratedReport(int id)
    {
        try
        {
            var generatedReport = await _context.GeneratedReports
                .Include(g => g.Report)
                .FirstOrDefaultAsync(g => g.Id == id);

            if (generatedReport == null)
            {
                TempData["ErrorMessage"] = "Generated report not found.";
                return RedirectToAction(nameof(GeneratedReports));
            }

            var reportId = generatedReport.ReportId;

            // Remove the generated report record
            _context.GeneratedReports.Remove(generatedReport);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Generated report deleted: {Id} for report {ReportId} by {User}",
                id, reportId, User.Identity?.Name);

            TempData["SuccessMessage"] = "Generated report deleted successfully.";
            return RedirectToAction(nameof(Details), new { id = reportId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting generated report ID: {Id}", id);
            TempData["ErrorMessage"] = "An error occurred while deleting the generated report.";
            return RedirectToAction(nameof(GeneratedReports));
        }
    }

    #region Helper Methods

    /// <summary>
    /// Calculates the next run date based on schedule frequency
    /// </summary>
    private DateTime CalculateNextRunDate(string frequency)
    {
        var now = DateTime.UtcNow;

        return frequency.ToLowerInvariant() switch
        {
            "daily" => now.AddDays(1),
            "weekly" => now.AddDays(7),
            "biweekly" => now.AddDays(14),
            "monthly" => now.AddMonths(1),
            "quarterly" => now.AddMonths(3),
            "semiannual" => now.AddMonths(6),
            "annual" => now.AddYears(1),
            _ => now.AddDays(1) // Default to daily if unknown
        };
    }

    #endregion
}
