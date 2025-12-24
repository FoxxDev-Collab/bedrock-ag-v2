using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class SoftwareController : Controller
{
    private readonly ApplicationDbContext _context;

    public SoftwareController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Software (All Software across all assets)
    public async Task<IActionResult> Index()
    {
        // Dashboard stats
        var totalSoftware = await _context.SoftwareInstallations.CountAsync();
        var approvedSoftware = await _context.SoftwareInstallations.CountAsync(s => s.IsApproved);
        var vulnerableSoftware = await _context.SoftwareInstallations.CountAsync(s => s.HasKnownVulnerabilities);
        var expiringSoon = await _context.SoftwareInstallations.CountAsync(s => s.LicenseExpiration.HasValue && s.LicenseExpiration.Value <= DateTime.UtcNow.AddDays(90));

        ViewBag.TotalSoftware = totalSoftware;
        ViewBag.ApprovedSoftware = approvedSoftware;
        ViewBag.VulnerableSoftware = vulnerableSoftware;
        ViewBag.ExpiringSoon = expiringSoon;

        var software = await _context.SoftwareInstallations
            .Include(s => s.Asset)
                .ThenInclude(a => a!.Site)
            .OrderBy(s => s.Asset!.Site!.Name)
            .ThenBy(s => s.Asset!.Name)
            .ThenBy(s => s.Name)
            .ToListAsync();

        return View(software);
    }

    // GET: Software/ByAsset/5
    public async Task<IActionResult> ByAsset(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var asset = await _context.Assets
            .Include(a => a.Site)
            .Include(a => a.SoftwareInstallations)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asset == null)
        {
            return NotFound();
        }

        ViewBag.AssetName = asset.Name;
        ViewBag.AssetId = asset.Id;
        ViewBag.SiteName = asset.Site?.Name;

        var software = await _context.SoftwareInstallations
            .Where(s => s.AssetId == id)
            .OrderBy(s => s.Category)
            .ThenBy(s => s.Name)
            .ToListAsync();

        return View(software);
    }

    // GET: Software/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var software = await _context.SoftwareInstallations
            .Include(s => s.Asset)
                .ThenInclude(a => a!.Site)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (software == null)
        {
            return NotFound();
        }

        return View(software);
    }

    // GET: Software/Create?assetId=5
    public async Task<IActionResult> Create(int? assetId)
    {
        await PopulateAssetsDropDownList(assetId);

        var model = new Software();
        if (assetId.HasValue)
        {
            model.AssetId = assetId.Value;
        }

        return View(model);
    }

    // POST: Software/Create
    // Only Admin, ISSM, ISSO can create software (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AssetManagementRoles)]
    public async Task<IActionResult> Create([Bind("Name,Vendor,Version,BuildNumber,Category,Type,Description,InstallationDate,InstallationPath,InstallSizeMB,LicenseType,LicenseKey,LicenseExpiration,LicenseCount,LicenseCost,PurchaseOrderNumber,IsLicensed,LatestVersion,LastUpdateCheck,AutoUpdateEnabled,LastPatchedDate,SecurityStatus,ComplianceStatus,HasKnownVulnerabilities,VulnerabilityDetails,CVEReferences,IsSTIGCompliant,IsFISMAApproved,ATOStatus,ATOExpirationDate,SupportEndDate,ExtendedSupportEndDate,SupportContact,SupportPhone,SupportEmail,SupportWebsite,SHA256Hash,MD5Hash,DigitalSignatureVerified,DigitalSignatureIssuer,ConfigurationManagementID,IsBaselineSoftware,IsApproved,ApprovalDate,ApprovedBy,ApprovalJustification,Notes,DocumentationURL,AssetId")] Software software)
    {
        if (ModelState.IsValid)
        {
            software.CreatedDate = DateTime.UtcNow;
            software.CreatedBy = User.Identity?.Name;

            _context.Add(software);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Software '{software.Name} {software.Version}' has been created successfully.";
            return RedirectToAction(nameof(ByAsset), new { id = software.AssetId });
        }

        await PopulateAssetsDropDownList(software.AssetId);
        return View(software);
    }

    // GET: Software/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var software = await _context.SoftwareInstallations.FindAsync(id);
        if (software == null)
        {
            return NotFound();
        }

        await PopulateAssetsDropDownList(software.AssetId);
        return View(software);
    }

    // POST: Software/Edit/5
    // NOTE: CreatedDate and CreatedBy removed from Bind to prevent mass assignment vulnerability
    // Only Admin, ISSM, ISSO can edit software (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AssetManagementRoles)]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Vendor,Version,BuildNumber,Category,Type,Description,InstallationDate,InstallationPath,InstallSizeMB,LicenseType,LicenseKey,LicenseExpiration,LicenseCount,LicenseCost,PurchaseOrderNumber,IsLicensed,LatestVersion,LastUpdateCheck,AutoUpdateEnabled,LastPatchedDate,SecurityStatus,ComplianceStatus,HasKnownVulnerabilities,VulnerabilityDetails,CVEReferences,IsSTIGCompliant,IsFISMAApproved,ATOStatus,ATOExpirationDate,SupportEndDate,ExtendedSupportEndDate,SupportContact,SupportPhone,SupportEmail,SupportWebsite,SHA256Hash,MD5Hash,DigitalSignatureVerified,DigitalSignatureIssuer,ConfigurationManagementID,IsBaselineSoftware,IsApproved,ApprovalDate,ApprovedBy,ApprovalJustification,Notes,DocumentationURL,AssetId")] Software software)
    {
        if (id != software.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                software.LastModifiedDate = DateTime.UtcNow;
                software.ModifiedBy = User.Identity?.Name;

                _context.Update(software);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Software '{software.Name} {software.Version}' has been updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!SoftwareExists(software.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Details), new { id = software.Id });
        }

        await PopulateAssetsDropDownList(software.AssetId);
        return View(software);
    }

    // GET: Software/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var software = await _context.SoftwareInstallations
            .Include(s => s.Asset)
                .ThenInclude(a => a!.Site)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (software == null)
        {
            return NotFound();
        }

        return View(software);
    }

    // POST: Software/Delete/5
    // Only Admin, ISSM, ISSO can delete software (Auditor and Engineer are read-only)
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AssetManagementRoles)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var software = await _context.SoftwareInstallations.FindAsync(id);
        if (software != null)
        {
            var assetId = software.AssetId;
            _context.SoftwareInstallations.Remove(software);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Software '{software.Name} {software.Version}' has been deleted successfully.";
            return RedirectToAction(nameof(ByAsset), new { id = assetId });
        }

        return RedirectToAction(nameof(Index));
    }

    private bool SoftwareExists(int id)
    {
        return _context.SoftwareInstallations.Any(e => e.Id == id);
    }

    private async Task PopulateAssetsDropDownList(object? selectedAsset = null)
    {
        var assetsQuery = from a in _context.Assets.Include(a => a.Site)
                         orderby a.Site!.Name, a.Name
                         select a;

        var assets = await assetsQuery.ToListAsync();

        ViewBag.Assets = new SelectList(
            assets.Select(a => new {
                Id = a.Id,
                DisplayName = $"{a.Site?.Name} - {a.Name}"
            }),
            "Id",
            "DisplayName",
            selectedAsset
        );
    }
}
