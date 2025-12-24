using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class AssetsController : Controller
{
    private readonly ApplicationDbContext _context;

    public AssetsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Assets/AllAssets (All Assets with Dashboard)
    public async Task<IActionResult> AllAssets()
    {
        // Dashboard stats
        var totalAssets = await _context.Assets.CountAsync();
        var activeAssets = await _context.Assets.CountAsync(a => a.Status == AssetStatus.Active);
        var physicalAssets = await _context.Assets.CountAsync(a => a.Type == AssetType.Physical);
        var virtualAssets = await _context.Assets.CountAsync(a => a.Type == AssetType.Virtual);

        ViewBag.TotalAssets = totalAssets;
        ViewBag.ActiveAssets = activeAssets;
        ViewBag.PhysicalAssets = physicalAssets;
        ViewBag.VirtualAssets = virtualAssets;

        // All assets with site information
        var assets = await _context.Assets
            .Include(a => a.Site)
            .OrderBy(a => a.Site!.Name)
            .ThenBy(a => a.Name)
            .ToListAsync();

        return View(assets);
    }

    // GET: Assets/BySite/5
    public async Task<IActionResult> BySite(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var site = await _context.Sites
            .Include(s => s.Assets)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (site == null)
        {
            return NotFound();
        }

        ViewBag.SiteName = site.Name;
        ViewBag.SiteId = site.Id;

        var assets = await _context.Assets
            .Where(a => a.SiteId == id)
            .OrderBy(a => a.Name)
            .ToListAsync();

        return View(assets);
    }

    // GET: Assets/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var asset = await _context.Assets
            .Include(a => a.Site)
            .Include(a => a.PPSMEntries)
            .Include(a => a.SoftwareInstallations)
            .Include(a => a.BaselineLinks)
                .ThenInclude(bl => bl.SoftwareBaseline)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (asset == null)
        {
            return NotFound();
        }

        // Get available baselines not already linked to this asset
        var linkedBaselineIds = asset.BaselineLinks.Select(bl => bl.SoftwareBaselineId).ToList();
        ViewBag.AvailableBaselines = await _context.SoftwareBaselines
            .Where(sb => sb.IsActive && !linkedBaselineIds.Contains(sb.Id))
            .OrderBy(sb => sb.Name)
            .ThenBy(sb => sb.Version)
            .ToListAsync();

        return View(asset);
    }

    // GET: Assets/Create?siteId=5
    public async Task<IActionResult> Create(int? siteId)
    {
        await PopulateSitesDropDownList(siteId);
        return View();
    }

    // POST: Assets/Create
    // Only Admin, ISSM, ISSO can create assets (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AssetManagementRoles)]
    public async Task<IActionResult> Create([Bind("Name,Type,DeviceCategory,OperatingSystem,Description,Status,IPAddresses,MACAddress,Hostname,SerialNumber,AssetTag,Manufacturer,Model,PurchaseDate,WarrantyExpiration,SiteId")] Asset asset)
    {
        if (ModelState.IsValid)
        {
            asset.CreatedDate = DateTime.UtcNow;
            asset.CreatedBy = User.Identity?.Name;

            _context.Add(asset);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Asset '{asset.Name}' has been created successfully.";
            return RedirectToAction(nameof(BySite), new { id = asset.SiteId });
        }

        await PopulateSitesDropDownList(asset.SiteId);
        return View(asset);
    }

    // GET: Assets/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var asset = await _context.Assets.FindAsync(id);
        if (asset == null)
        {
            return NotFound();
        }

        await PopulateSitesDropDownList(asset.SiteId);
        return View(asset);
    }

    // POST: Assets/Edit/5
    // Only Admin, ISSM, ISSO can edit assets (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AssetManagementRoles)]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Type,DeviceCategory,OperatingSystem,Description,Status,IPAddresses,MACAddress,Hostname,SerialNumber,AssetTag,Manufacturer,Model,PurchaseDate,WarrantyExpiration,SiteId")] Asset asset)
    {
        if (id != asset.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                asset.LastModifiedDate = DateTime.UtcNow;
                asset.ModifiedBy = User.Identity?.Name;

                _context.Update(asset);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Asset '{asset.Name}' has been updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!AssetExists(asset.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Details), new { id = asset.Id });
        }

        await PopulateSitesDropDownList(asset.SiteId);
        return View(asset);
    }

    // GET: Assets/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var asset = await _context.Assets
            .Include(a => a.Site)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (asset == null)
        {
            return NotFound();
        }

        return View(asset);
    }

    // POST: Assets/Delete/5
    // Only Admin, ISSM, ISSO can delete assets (Auditor and Engineer are read-only)
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AssetManagementRoles)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var asset = await _context.Assets.FindAsync(id);
        if (asset != null)
        {
            var siteId = asset.SiteId;
            _context.Assets.Remove(asset);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Asset '{asset.Name}' has been deleted successfully.";
            return RedirectToAction(nameof(BySite), new { id = siteId });
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: Assets/LinkBaseline
    // Only Admin, ISSM, ISSO can link baselines (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AssetManagementRoles)]
    public async Task<IActionResult> LinkBaseline(int assetId, int baselineId)
    {
        var asset = await _context.Assets.FindAsync(assetId);
        if (asset == null)
        {
            return NotFound();
        }

        var baseline = await _context.SoftwareBaselines.FindAsync(baselineId);
        if (baseline == null)
        {
            TempData["ToastMessage"] = "Software baseline not found.";
            TempData["ToastVariant"] = "error";
            return RedirectToAction(nameof(Details), new { id = assetId });
        }

        // Check if already linked
        var existingLink = await _context.AssetSoftwareBaselines
            .FirstOrDefaultAsync(abl => abl.AssetId == assetId && abl.SoftwareBaselineId == baselineId);

        if (existingLink != null)
        {
            TempData["ToastMessage"] = "This baseline is already linked to this asset.";
            TempData["ToastVariant"] = "warning";
            return RedirectToAction(nameof(Details), new { id = assetId });
        }

        var link = new AssetSoftwareBaseline
        {
            AssetId = assetId,
            SoftwareBaselineId = baselineId,
            LinkedDate = DateTime.UtcNow,
            LinkedBy = User.Identity?.Name
        };

        _context.AssetSoftwareBaselines.Add(link);
        await _context.SaveChangesAsync();

        TempData["ToastMessage"] = $"'{baseline.Name} {baseline.Version}' has been linked to this asset.";
        TempData["ToastVariant"] = "success";

        return RedirectToAction(nameof(Details), new { id = assetId });
    }

    // POST: Assets/UnlinkBaseline
    // Only Admin, ISSM, ISSO can unlink baselines (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AssetManagementRoles)]
    public async Task<IActionResult> UnlinkBaseline(int assetId, int linkId)
    {
        var link = await _context.AssetSoftwareBaselines
            .Include(l => l.SoftwareBaseline)
            .FirstOrDefaultAsync(l => l.Id == linkId && l.AssetId == assetId);

        if (link == null)
        {
            TempData["ToastMessage"] = "Baseline link not found.";
            TempData["ToastVariant"] = "error";
            return RedirectToAction(nameof(Details), new { id = assetId });
        }

        var baselineName = $"{link.SoftwareBaseline?.Name} {link.SoftwareBaseline?.Version}";
        _context.AssetSoftwareBaselines.Remove(link);
        await _context.SaveChangesAsync();

        TempData["ToastMessage"] = $"'{baselineName}' has been unlinked from this asset.";
        TempData["ToastVariant"] = "success";

        return RedirectToAction(nameof(Details), new { id = assetId });
    }

    private bool AssetExists(int id)
    {
        return _context.Assets.Any(e => e.Id == id);
    }

    private async Task PopulateSitesDropDownList(object? selectedSite = null)
    {
        var sitesQuery = from s in _context.Sites
                         orderby s.Name
                         select s;

        ViewBag.Sites = new SelectList(await sitesQuery.ToListAsync(), "Id", "Name", selectedSite);
    }
}
