using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class PPSMController : Controller
{
    private readonly ApplicationDbContext _context;

    public PPSMController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: PPSM (All PPSM entries across all assets)
    public async Task<IActionResult> Index()
    {
        // Dashboard stats
        var totalEntries = await _context.PPSMEntries.CountAsync();
        var approvedEntries = await _context.PPSMEntries.CountAsync(p => p.IsApproved);
        var openPorts = await _context.PPSMEntries.CountAsync(p => p.Status == PortStatus.Open);
        var highRiskEntries = await _context.PPSMEntries.CountAsync(p => p.RiskLevel == RiskLevel.High || p.RiskLevel == RiskLevel.Critical);

        ViewBag.TotalEntries = totalEntries;
        ViewBag.ApprovedEntries = approvedEntries;
        ViewBag.OpenPorts = openPorts;
        ViewBag.HighRiskEntries = highRiskEntries;

        var ppsmEntries = await _context.PPSMEntries
            .Include(p => p.Asset)
                .ThenInclude(a => a!.Site)
            .OrderBy(p => p.Asset!.Site!.Name)
            .ThenBy(p => p.Asset!.Name)
            .ThenBy(p => p.PortNumber)
            .ToListAsync();

        return View(ppsmEntries);
    }

    // GET: PPSM/ByAsset/5
    public async Task<IActionResult> ByAsset(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var asset = await _context.Assets
            .Include(a => a.Site)
            .Include(a => a.PPSMEntries)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asset == null)
        {
            return NotFound();
        }

        ViewBag.AssetName = asset.Name;
        ViewBag.AssetId = asset.Id;
        ViewBag.SiteName = asset.Site?.Name;

        var ppsmEntries = await _context.PPSMEntries
            .Where(p => p.AssetId == id)
            .OrderBy(p => p.PortNumber)
            .ThenBy(p => p.Protocol)
            .ToListAsync();

        return View(ppsmEntries);
    }

    // GET: PPSM/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var ppsm = await _context.PPSMEntries
            .Include(p => p.Asset)
                .ThenInclude(a => a!.Site)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (ppsm == null)
        {
            return NotFound();
        }

        return View(ppsm);
    }

    // GET: PPSM/Create?assetId=5
    public async Task<IActionResult> Create(int? assetId)
    {
        await PopulateAssetsDropDownList(assetId);

        var model = new PPSM();
        if (assetId.HasValue)
        {
            model.AssetId = assetId.Value;
        }

        return View(model);
    }

    // POST: PPSM/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("PortNumber,Protocol,ServiceName,ServiceDescription,Status,Direction,IsApproved,ApprovalDate,ApprovedBy,Justification,RiskLevel,Source,Destination,Notes,AssetId")] PPSM ppsm)
    {
        if (ModelState.IsValid)
        {
            ppsm.CreatedDate = DateTime.UtcNow;
            ppsm.CreatedBy = User.Identity?.Name;

            _context.Add(ppsm);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"PPSM entry for port {ppsm.PortNumber}/{ppsm.Protocol} has been created successfully.";
            return RedirectToAction(nameof(ByAsset), new { id = ppsm.AssetId });
        }

        await PopulateAssetsDropDownList(ppsm.AssetId);
        return View(ppsm);
    }

    // GET: PPSM/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var ppsm = await _context.PPSMEntries.FindAsync(id);
        if (ppsm == null)
        {
            return NotFound();
        }

        await PopulateAssetsDropDownList(ppsm.AssetId);
        return View(ppsm);
    }

    // POST: PPSM/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,PortNumber,Protocol,ServiceName,ServiceDescription,Status,Direction,IsApproved,ApprovalDate,ApprovedBy,Justification,RiskLevel,Source,Destination,Notes,AssetId")] PPSM ppsm)
    {
        if (id != ppsm.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                ppsm.LastModifiedDate = DateTime.UtcNow;
                ppsm.ModifiedBy = User.Identity?.Name;

                _context.Update(ppsm);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"PPSM entry for port {ppsm.PortNumber}/{ppsm.Protocol} has been updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!PPSMExists(ppsm.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Details), new { id = ppsm.Id });
        }

        await PopulateAssetsDropDownList(ppsm.AssetId);
        return View(ppsm);
    }

    // GET: PPSM/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var ppsm = await _context.PPSMEntries
            .Include(p => p.Asset)
                .ThenInclude(a => a!.Site)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (ppsm == null)
        {
            return NotFound();
        }

        return View(ppsm);
    }

    // POST: PPSM/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var ppsm = await _context.PPSMEntries.FindAsync(id);
        if (ppsm != null)
        {
            var assetId = ppsm.AssetId;
            _context.PPSMEntries.Remove(ppsm);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"PPSM entry for port {ppsm.PortNumber}/{ppsm.Protocol} has been deleted successfully.";
            return RedirectToAction(nameof(ByAsset), new { id = assetId });
        }

        return RedirectToAction(nameof(Index));
    }

    private bool PPSMExists(int id)
    {
        return _context.PPSMEntries.Any(e => e.Id == id);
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
