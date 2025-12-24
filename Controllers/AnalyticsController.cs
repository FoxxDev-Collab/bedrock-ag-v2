using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Compliance_Tracker.Controllers;

/// <summary>
/// Analytics Controller - RMF/Compliance Analytics Dashboard
/// Provides comprehensive metrics and Excel export capabilities
/// </summary>
[Authorize]
public class AnalyticsController : Controller
{
    private readonly IAnalyticsService _analyticsService;
    private readonly ILogger<AnalyticsController> _logger;

    public AnalyticsController(IAnalyticsService analyticsService, ILogger<AnalyticsController> logger)
    {
        _analyticsService = analyticsService;
        _logger = logger;
    }

    /// <summary>
    /// Main Analytics Dashboard
    /// </summary>
    public async Task<IActionResult> Index()
    {
        try
        {
            var dashboard = await _analyticsService.GetDashboardDataAsync();
            return View(dashboard);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading analytics dashboard");
            TempData["Error"] = "An error occurred while loading the analytics dashboard.";
            return RedirectToAction("Index", "Home");
        }
    }

    #region Partial View Endpoints (for AJAX refresh)

    /// <summary>
    /// Get Executive Summary partial
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetExecutiveSummary()
    {
        try
        {
            var data = await _analyticsService.GetExecutiveSummaryAsync();
            return PartialView("_ExecutiveSummary", data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading executive summary");
            return PartialView("_Error", "Failed to load executive summary");
        }
    }

    /// <summary>
    /// Get POA&M Analytics partial
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetPOAMAnalytics()
    {
        try
        {
            var data = await _analyticsService.GetPOAMAnalyticsAsync();
            return PartialView("_POAMAnalytics", data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading POA&M analytics");
            return PartialView("_Error", "Failed to load POA&M analytics");
        }
    }

    /// <summary>
    /// Get Vulnerability Analytics partial
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetVulnerabilityAnalytics()
    {
        try
        {
            var data = await _analyticsService.GetVulnerabilityAnalyticsAsync();
            return PartialView("_VulnerabilityAnalytics", data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading vulnerability analytics");
            return PartialView("_Error", "Failed to load vulnerability analytics");
        }
    }

    /// <summary>
    /// Get Control Compliance partial
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetControlCompliance()
    {
        try
        {
            var data = await _analyticsService.GetControlComplianceAsync();
            return PartialView("_ControlCompliance", data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading control compliance");
            return PartialView("_Error", "Failed to load control compliance");
        }
    }

    /// <summary>
    /// Get ConMon Execution partial
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetConMonExecution()
    {
        try
        {
            var data = await _analyticsService.GetConMonExecutionAsync();
            return PartialView("_ConMonExecution", data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading ConMon execution");
            return PartialView("_Error", "Failed to load ConMon execution");
        }
    }

    #endregion

    #region Excel Export Endpoints

    /// <summary>
    /// Export POA&M Analytics to Excel
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportPOAMAnalytics()
    {
        try
        {
            _logger.LogInformation("Exporting POA&M Analytics to Excel");
            var bytes = await _analyticsService.ExportPOAMAnalyticsAsync();
            return File(bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"POAM_Analytics_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting POA&M analytics");
            TempData["Error"] = "An error occurred while exporting POA&M analytics.";
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Export Vulnerability Analytics to Excel
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportVulnerabilityAnalytics()
    {
        try
        {
            _logger.LogInformation("Exporting Vulnerability Analytics to Excel");
            var bytes = await _analyticsService.ExportVulnerabilityAnalyticsAsync();
            return File(bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Vulnerability_Analytics_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting vulnerability analytics");
            TempData["Error"] = "An error occurred while exporting vulnerability analytics.";
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Export Control Compliance to Excel
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportControlCompliance()
    {
        try
        {
            _logger.LogInformation("Exporting Control Compliance to Excel");
            var bytes = await _analyticsService.ExportControlComplianceAsync();
            return File(bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Control_Compliance_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting control compliance");
            TempData["Error"] = "An error occurred while exporting control compliance.";
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Export ConMon Execution to Excel
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportConMonExecution()
    {
        try
        {
            _logger.LogInformation("Exporting ConMon Execution to Excel");
            var bytes = await _analyticsService.ExportConMonExecutionAsync();
            return File(bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"ConMon_Execution_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting ConMon execution");
            TempData["Error"] = "An error occurred while exporting ConMon execution.";
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Export All Analytics to multi-sheet Excel workbook
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportAll()
    {
        try
        {
            _logger.LogInformation("Exporting all analytics to Excel");
            var bytes = await _analyticsService.ExportAllAnalyticsAsync();
            return File(bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"RMF_Compliance_Analytics_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting all analytics");
            TempData["Error"] = "An error occurred while exporting analytics.";
            return RedirectToAction(nameof(Index));
        }
    }

    #endregion
}
