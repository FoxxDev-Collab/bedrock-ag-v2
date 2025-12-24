using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class SoftwareBaselineController : Controller
{
    private readonly ApplicationDbContext _context;

    public SoftwareBaselineController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: SoftwareBaseline
    public async Task<IActionResult> Index()
    {
        var baselines = await _context.SoftwareBaselines
            .Include(sb => sb.AssetLinks)
            .Where(sb => sb.IsActive)
            .OrderBy(sb => sb.Name)
            .ThenBy(sb => sb.Version)
            .ToListAsync();

        // Calculate stats
        ViewBag.TotalBaselines = baselines.Count;
        ViewBag.ApprovedBaselines = baselines.Count(b => b.IsApproved);
        ViewBag.VulnerableBaselines = baselines.Count(b => b.HasKnownVulnerabilities);
        ViewBag.TotalInstallations = baselines.Sum(b => b.AssetLinks.Count);

        return View(baselines);
    }

    // GET: SoftwareBaseline/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var baseline = await _context.SoftwareBaselines
            .Include(sb => sb.AssetLinks)
                .ThenInclude(asl => asl.Asset)
                    .ThenInclude(a => a!.Site)
            .FirstOrDefaultAsync(sb => sb.Id == id);

        if (baseline == null) return NotFound();

        return View(baseline);
    }

    // GET: SoftwareBaseline/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: SoftwareBaseline/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SoftwareBaseline baseline)
    {
        ModelState.Remove(nameof(baseline.CreatedBy));
        ModelState.Remove(nameof(baseline.CreatedDate));

        if (ModelState.IsValid)
        {
            baseline.CreatedDate = DateTime.UtcNow;
            baseline.CreatedBy = User.Identity?.Name;

            _context.SoftwareBaselines.Add(baseline);
            await _context.SaveChangesAsync();

            TempData["ToastMessage"] = $"Software baseline '{baseline.Name} {baseline.Version}' created successfully!";
            TempData["ToastVariant"] = "success";

            return RedirectToAction(nameof(Details), new { id = baseline.Id });
        }

        return View(baseline);
    }

    // GET: SoftwareBaseline/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var baseline = await _context.SoftwareBaselines.FindAsync(id);
        if (baseline == null) return NotFound();

        return View(baseline);
    }

    // POST: SoftwareBaseline/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SoftwareBaseline baseline)
    {
        if (id != baseline.Id) return NotFound();

        ModelState.Remove(nameof(baseline.CreatedBy));
        ModelState.Remove(nameof(baseline.CreatedDate));

        if (ModelState.IsValid)
        {
            try
            {
                var existing = await _context.SoftwareBaselines.FindAsync(id);
                if (existing == null) return NotFound();

                // Update properties
                existing.Name = baseline.Name;
                existing.Vendor = baseline.Vendor;
                existing.Version = baseline.Version;
                existing.BuildNumber = baseline.BuildNumber;
                existing.Category = baseline.Category;
                existing.Type = baseline.Type;
                existing.Description = baseline.Description;
                existing.LicenseType = baseline.LicenseType;
                existing.LicenseKey = baseline.LicenseKey;
                existing.LicenseExpiration = baseline.LicenseExpiration;
                existing.LicenseCount = baseline.LicenseCount;
                existing.LicenseCostPerInstall = baseline.LicenseCostPerInstall;
                existing.IsLicensed = baseline.IsLicensed;
                existing.SecurityStatus = baseline.SecurityStatus;
                existing.ComplianceStatus = baseline.ComplianceStatus;
                existing.HasKnownVulnerabilities = baseline.HasKnownVulnerabilities;
                existing.VulnerabilityDetails = baseline.VulnerabilityDetails;
                existing.CVEReferences = baseline.CVEReferences;
                existing.IsSTIGCompliant = baseline.IsSTIGCompliant;
                existing.IsFISMAApproved = baseline.IsFISMAApproved;
                existing.ATOStatus = baseline.ATOStatus;
                existing.SupportEndDate = baseline.SupportEndDate;
                existing.ExtendedSupportEndDate = baseline.ExtendedSupportEndDate;
                existing.SupportContact = baseline.SupportContact;
                existing.SupportWebsite = baseline.SupportWebsite;
                existing.IsApproved = baseline.IsApproved;
                existing.ApprovalDate = baseline.ApprovalDate;
                existing.ApprovedBy = baseline.ApprovedBy;
                existing.ApprovalJustification = baseline.ApprovalJustification;
                existing.Notes = baseline.Notes;
                existing.DocumentationURL = baseline.DocumentationURL;
                existing.IsActive = baseline.IsActive;
                existing.LastModifiedDate = DateTime.UtcNow;
                existing.ModifiedBy = User.Identity?.Name;

                await _context.SaveChangesAsync();

                TempData["ToastMessage"] = $"Software baseline '{existing.Name} {existing.Version}' updated successfully!";
                TempData["ToastVariant"] = "success";

                return RedirectToAction(nameof(Details), new { id = existing.Id });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await SoftwareBaselineExists(baseline.Id))
                    return NotFound();
                throw;
            }
        }

        return View(baseline);
    }

    // GET: SoftwareBaseline/LinkAssets/5
    public async Task<IActionResult> LinkAssets(int? id)
    {
        if (id == null) return NotFound();

        var baseline = await _context.SoftwareBaselines
            .Include(sb => sb.AssetLinks)
            .FirstOrDefaultAsync(sb => sb.Id == id);

        if (baseline == null) return NotFound();

        // Get all assets
        var allAssets = await _context.Assets
            .Include(a => a.Site)
            .OrderBy(a => a.Site!.Name)
            .ThenBy(a => a.Name)
            .ToListAsync();

        // Get already linked asset IDs
        var linkedAssetIds = baseline.AssetLinks.Select(al => al.AssetId).ToHashSet();

        ViewBag.Baseline = baseline;
        ViewBag.LinkedAssetIds = linkedAssetIds;
        ViewBag.AllAssets = allAssets;

        return View();
    }

    // POST: SoftwareBaseline/LinkAssets/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LinkAssets(int id, List<int> selectedAssetIds)
    {
        var baseline = await _context.SoftwareBaselines
            .Include(sb => sb.AssetLinks)
            .FirstOrDefaultAsync(sb => sb.Id == id);

        if (baseline == null) return NotFound();

        var currentLinkedIds = baseline.AssetLinks.Select(al => al.AssetId).ToHashSet();

        // Add new links
        var newLinks = selectedAssetIds.Except(currentLinkedIds).ToList();
        foreach (var assetId in newLinks)
        {
            var link = new AssetSoftwareBaseline
            {
                AssetId = assetId,
                SoftwareBaselineId = id,
                LinkedDate = DateTime.UtcNow,
                LinkedBy = User.Identity?.Name
            };
            _context.AssetSoftwareBaselines.Add(link);
        }

        // Remove unselected links
        var removedLinks = currentLinkedIds.Except(selectedAssetIds).ToList();
        var linksToRemove = baseline.AssetLinks.Where(al => removedLinks.Contains(al.AssetId)).ToList();
        _context.AssetSoftwareBaselines.RemoveRange(linksToRemove);

        await _context.SaveChangesAsync();

        TempData["ToastMessage"] = $"Asset links updated! Added: {newLinks.Count}, Removed: {removedLinks.Count}";
        TempData["ToastVariant"] = "success";

        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: SoftwareBaseline/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var baseline = await _context.SoftwareBaselines
            .Include(sb => sb.AssetLinks)
            .FirstOrDefaultAsync(sb => sb.Id == id);

        if (baseline == null) return NotFound();

        // Check if any assets are linked
        if (baseline.AssetLinks.Any())
        {
            TempData["ToastMessage"] = $"Cannot delete '{baseline.Name}' - it is linked to {baseline.AssetLinks.Count} asset(s). Remove all links first.";
            TempData["ToastVariant"] = "error";
            return RedirectToAction(nameof(Details), new { id });
        }

        _context.SoftwareBaselines.Remove(baseline);
        await _context.SaveChangesAsync();

        TempData["ToastMessage"] = $"Software baseline '{baseline.Name} {baseline.Version}' deleted successfully.";
        TempData["ToastVariant"] = "success";

        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> SoftwareBaselineExists(int id)
    {
        return await _context.SoftwareBaselines.AnyAsync(e => e.Id == id);
    }
}
