using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IO.Compression;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class CCIMappingController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly CCIXmlParserService _parserService;

    public CCIMappingController(ApplicationDbContext context, CCIXmlParserService parserService)
    {
        _context = context;
        _parserService = parserService;
    }

    // GET: CCIMapping
    public async Task<IActionResult> Index(string? searchTerm, string? controlFamily, string? status)
    {
        // Get CCI controls from database
        var cciQuery = _context.CCIControls
            .Include(c => c.References)
            .AsQueryable();

        if (!string.IsNullOrEmpty(searchTerm))
        {
            cciQuery = cciQuery.Where(c =>
                c.CCINumber.Contains(searchTerm) ||
                c.Definition.Contains(searchTerm) ||
                c.SearchableText!.Contains(searchTerm));
        }

        if (!string.IsNullOrEmpty(controlFamily))
        {
            cciQuery = cciQuery.Where(c => c.References.Any(r => r.ControlFamily == controlFamily));
        }

        if (!string.IsNullOrEmpty(status))
        {
            cciQuery = cciQuery.Where(c => c.Status == status);
        }

        var cciControls = await cciQuery
            .OrderBy(c => c.CCINumber)
            .ToListAsync();

        // Get statistics
        ViewData["TotalCCIs"] = await _context.CCIControls.CountAsync();
        ViewData["TotalReferences"] = await _context.CCIReferences.CountAsync();
        ViewData["CCIListVersion"] = await _context.CCIControls
            .Where(c => !string.IsNullOrEmpty(c.CCIListVersion))
            .Select(c => c.CCIListVersion)
            .FirstOrDefaultAsync();
        ViewData["CCIListPublishDate"] = await _context.CCIControls
            .Where(c => c.CCIListPublishDate.HasValue)
            .Select(c => c.CCIListPublishDate)
            .FirstOrDefaultAsync();

        // Get unique control families
        ViewData["ControlFamilies"] = await _context.CCIReferences
            .Where(r => !string.IsNullOrEmpty(r.ControlFamily))
            .Select(r => r.ControlFamily)
            .Distinct()
            .OrderBy(f => f)
            .ToListAsync();

        // Get unique statuses
        ViewData["Statuses"] = await _context.CCIControls
            .Where(c => !string.IsNullOrEmpty(c.Status))
            .Select(c => c.Status)
            .Distinct()
            .OrderBy(s => s)
            .ToListAsync();

        return View(cciControls);
    }

    // GET: CCIMapping/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var cciControl = await _context.CCIControls
            .Include(c => c.References)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cciControl == null)
        {
            return NotFound();
        }

        // Get all STIGs that reference this CCI
        var stigsWithCCI = await _context.STIGLibrary
            .Where(s => !string.IsNullOrEmpty(s.CCIReferences) && s.CCIReferences.Contains(cciControl.CCINumber))
            .OrderBy(s => s.BenchmarkId)
            .ThenBy(s => s.VulnId)
            .ToListAsync();

        ViewData["STIGCount"] = stigsWithCCI.Count;
        ViewData["STIGs"] = stigsWithCCI;

        return View(cciControl);
    }

    // GET: CCIMapping/Upload
    public IActionResult Upload()
    {
        // Get current CCI List info if exists
        var currentVersion = _context.CCIControls
            .Where(c => !string.IsNullOrEmpty(c.CCIListVersion))
            .Select(c => c.CCIListVersion)
            .FirstOrDefault();

        var currentPublishDate = _context.CCIControls
            .Where(c => c.CCIListPublishDate.HasValue)
            .Select(c => c.CCIListPublishDate)
            .FirstOrDefault();

        var totalCCIs = _context.CCIControls.Count();

        ViewData["CurrentVersion"] = currentVersion;
        ViewData["CurrentPublishDate"] = currentPublishDate;
        ViewData["TotalCCIs"] = totalCCIs;

        return View();
    }

    // POST: CCIMapping/Upload
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(IFormFile? cciFile, bool overwriteExisting = false)
    {
        if (cciFile == null || cciFile.Length == 0)
        {
            ModelState.AddModelError("", "Please select a CCI List XML file to upload.");
            return View();
        }

        try
        {
            var username = User.Identity?.Name ?? "Unknown";
            var fileName = Path.GetFileName(cciFile.FileName);
            List<CCIControl> controls;
            string version;
            DateTime? publishDate;

            // Handle ZIP files
            if (Path.GetExtension(fileName).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                using var zipArchive = new ZipArchive(cciFile.OpenReadStream(), ZipArchiveMode.Read);
                var xmlEntry = zipArchive.Entries.FirstOrDefault(e =>
                    Path.GetExtension(e.Name).Equals(".xml", StringComparison.OrdinalIgnoreCase));

                if (xmlEntry == null)
                {
                    ModelState.AddModelError("", "No XML file found in the ZIP archive.");
                    return View();
                }

                using var xmlStream = xmlEntry.Open();
                (controls, version, publishDate) = await _parserService.ParseCCIListXmlAsync(xmlStream, fileName, username);
            }
            else if (Path.GetExtension(fileName).Equals(".xml", StringComparison.OrdinalIgnoreCase))
            {
                using var xmlStream = cciFile.OpenReadStream();
                (controls, version, publishDate) = await _parserService.ParseCCIListXmlAsync(xmlStream, fileName, username);
            }
            else
            {
                ModelState.AddModelError("", "Invalid file format. Please upload an XML or ZIP file.");
                return View();
            }

            if (!controls.Any())
            {
                ModelState.AddModelError("", "No CCI controls were found in the file.");
                return View();
            }

            // Process controls
            int newCount = 0;
            int updatedCount = 0;
            int skippedCount = 0;

            foreach (var control in controls)
            {
                var existing = await _context.CCIControls
                    .Include(c => c.References)
                    .FirstOrDefaultAsync(c => c.CCINumber == control.CCINumber);

                if (existing != null)
                {
                    if (overwriteExisting)
                    {
                        // Update existing control
                        existing.Status = control.Status;
                        existing.PublishDate = control.PublishDate;
                        existing.Contributor = control.Contributor;
                        existing.Definition = control.Definition;
                        existing.Type = control.Type;
                        existing.CCIListVersion = control.CCIListVersion;
                        existing.CCIListPublishDate = control.CCIListPublishDate;
                        existing.SourceFileName = control.SourceFileName;
                        existing.ImportDate = DateTime.UtcNow;
                        existing.ImportedBy = username;
                        existing.LastModifiedDate = DateTime.UtcNow;
                        existing.ModifiedBy = username;
                        existing.SearchableText = control.SearchableText;

                        // Remove old references and add new ones
                        _context.CCIReferences.RemoveRange(existing.References);
                        existing.References = control.References;

                        updatedCount++;
                    }
                    else
                    {
                        skippedCount++;
                    }
                }
                else
                {
                    _context.CCIControls.Add(control);
                    newCount++;
                }
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"CCI List imported successfully! Version: {version}, New: {newCount}, Updated: {updatedCount}, Skipped: {skippedCount}";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"Error importing CCI List: {ex.Message}");
            return View();
        }
    }
}
