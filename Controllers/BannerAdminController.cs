using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Compliance_Tracker.Controllers;

/// <summary>
/// Controller for managing data classification and warning banners (Admin only)
/// </summary>
[Authorize(Roles = "Admin")]
public class BannerAdminController : Controller
{
    private readonly IBannerService _bannerService;

    public BannerAdminController(IBannerService bannerService)
    {
        _bannerService = bannerService;
    }

    /// <summary>
    /// Main admin page for banner management
    /// </summary>
    public async Task<IActionResult> Index()
    {
        var model = await _bannerService.GetBannerSettingsViewModelAsync();
        return View(model);
    }

    /// <summary>
    /// Save classification settings
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveClassificationSettings(ClassificationSettingsViewModel model)
    {
        try
        {
            var userName = User.Identity?.Name ?? "System";
            await _bannerService.SaveClassificationSettingsAsync(model, userName);
            TempData["SuccessMessage"] = "Classification settings saved successfully.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error saving classification settings: {ex.Message}";
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Display form to create a new banner
    /// </summary>
    public IActionResult CreateBanner()
    {
        var model = new WarningBannerViewModel();
        return View(model);
    }

    /// <summary>
    /// Create a new warning banner
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBanner(WarningBannerViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var banner = model.ToEntity();
            var userName = User.Identity?.Name ?? "System";
            await _bannerService.CreateBannerAsync(banner, userName);
            TempData["SuccessMessage"] = "Warning banner created successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error creating banner: {ex.Message}";
            return View(model);
        }
    }

    /// <summary>
    /// Display form to edit an existing banner
    /// </summary>
    public async Task<IActionResult> EditBanner(int id)
    {
        var banner = await _bannerService.GetBannerByIdAsync(id);
        if (banner == null)
        {
            TempData["ErrorMessage"] = "Banner not found.";
            return RedirectToAction(nameof(Index));
        }

        var model = WarningBannerViewModel.FromEntity(banner);
        return View(model);
    }

    /// <summary>
    /// Update an existing warning banner
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditBanner(WarningBannerViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var banner = model.ToEntity();
            var userName = User.Identity?.Name ?? "System";
            await _bannerService.UpdateBannerAsync(banner, userName);
            TempData["SuccessMessage"] = "Warning banner updated successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error updating banner: {ex.Message}";
            return View(model);
        }
    }

    /// <summary>
    /// Delete a warning banner
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBanner(int id)
    {
        try
        {
            await _bannerService.DeleteBannerAsync(id);
            TempData["SuccessMessage"] = "Warning banner deleted successfully.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error deleting banner: {ex.Message}";
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Toggle the active status of a banner
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleBanner(int id)
    {
        try
        {
            var userName = User.Identity?.Name ?? "System";
            await _bannerService.ToggleBannerActiveAsync(id, userName);
            TempData["SuccessMessage"] = "Banner status toggled successfully.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error toggling banner: {ex.Message}";
        }

        return RedirectToAction(nameof(Index));
    }
}
