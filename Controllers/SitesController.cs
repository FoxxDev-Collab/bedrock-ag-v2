using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class SitesController : Controller
{
    private readonly ApplicationDbContext _context;

    public SitesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Sites
    public async Task<IActionResult> Index()
    {
        var sites = await _context.Sites
            .OrderBy(s => s.Name)
            .ToListAsync();
        return View(sites);
    }

    // GET: Sites/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var site = await _context.Sites
            .Include(s => s.Assets)
                .ThenInclude(a => a.PPSMEntries)
            .Include(s => s.Assets)
                .ThenInclude(a => a.SoftwareInstallations)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (site == null)
        {
            return NotFound();
        }

        return View(site);
    }

    // GET: Sites/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Sites/Create
    // Only Admin, ISSM, ISSO can create sites (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AssetManagementRoles)]
    public async Task<IActionResult> Create([Bind("Name,Location,Description")] Site site)
    {
        if (ModelState.IsValid)
        {
            site.CreatedDate = DateTime.UtcNow;
            site.CreatedBy = User.Identity?.Name;

            _context.Add(site);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Site '{site.Name}' has been created successfully.";
            return RedirectToAction(nameof(Index));
        }
        return View(site);
    }

    // GET: Sites/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var site = await _context.Sites.FindAsync(id);
        if (site == null)
        {
            return NotFound();
        }
        return View(site);
    }

    // POST: Sites/Edit/5
    // Only Admin, ISSM, ISSO can edit sites (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AssetManagementRoles)]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Location,Description")] Site site)
    {
        if (id != site.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                site.LastModifiedDate = DateTime.UtcNow;
                site.ModifiedBy = User.Identity?.Name;

                _context.Update(site);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Site '{site.Name}' has been updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!SiteExists(site.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        return View(site);
    }

    // GET: Sites/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var site = await _context.Sites
            .FirstOrDefaultAsync(m => m.Id == id);

        if (site == null)
        {
            return NotFound();
        }

        return View(site);
    }

    // POST: Sites/Delete/5
    // Only Admin, ISSM, ISSO can delete sites (Auditor and Engineer are read-only)
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AssetManagementRoles)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var site = await _context.Sites.FindAsync(id);
        if (site != null)
        {
            _context.Sites.Remove(site);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Site '{site.Name}' has been deleted successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    private bool SiteExists(int id)
    {
        return _context.Sites.Any(e => e.Id == id);
    }
}
