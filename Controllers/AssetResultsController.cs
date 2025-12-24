using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IO.Compression;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class AssetResultsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly XCCDFParserService _parserService;
    private readonly ChecklistParserService _checklistParserService;
    private readonly ImportProgressService _progressService;
    private readonly ImportAnalysisService _importAnalysisService;
    private readonly ILogger<AssetResultsController> _logger;

    public AssetResultsController(
        ApplicationDbContext context,
        XCCDFParserService parserService,
        ChecklistParserService checklistParserService,
        ImportProgressService progressService,
        ImportAnalysisService importAnalysisService,
        ILogger<AssetResultsController> logger)
    {
        _context = context;
        _parserService = parserService;
        _checklistParserService = checklistParserService;
        _progressService = progressService;
        _importAnalysisService = importAnalysisService;
        _logger = logger;
    }

    // GET: AssetResults
    public async Task<IActionResult> Index(int? assetId, string? searchTerm, string? site)
    {
        // Build query for assets that have findings
        var query = _context.Assets
            .Include(a => a.Site)
            .Where(a => _context.AssetFindings.Any(f => f.AssetId == a.Id));

        // Apply filters
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(a => a.Name.Contains(searchTerm) ||
                                    (a.Hostname != null && a.Hostname.Contains(searchTerm)));
        }

        if (!string.IsNullOrWhiteSpace(site))
        {
            query = query.Where(a => a.Site != null && a.Site.Name == site);
        }

        if (assetId.HasValue)
        {
            query = query.Where(a => a.Id == assetId.Value);
        }

        var assets = await query.OrderBy(a => a.Name).ToListAsync();

        // Build summary data for each asset
        var assetSummaries = new List<AssetFindingsSummary>();

        foreach (var asset in assets)
        {
            var findings = await _context.AssetFindings
                .Where(f => f.AssetId == asset.Id)
                .ToListAsync();

            var uniqueStigs = findings
                .Where(f => !string.IsNullOrEmpty(f.BenchmarkId))
                .Select(f => f.BenchmarkId)
                .Distinct()
                .Count();

            var summary = new AssetFindingsSummary
            {
                Asset = asset,
                TotalFindings = findings.Count,
                UniqueStigs = uniqueStigs,
                OpenFindings = findings.Count(f => f.Result == "fail"),
                PassedFindings = findings.Count(f => f.Result == "pass"),
                NotApplicable = findings.Count(f => f.Result == "notapplicable"),
                NotChecked = findings.Count(f => f.Result == "notchecked"),
                CatIFindings = findings.Count(f => f.CAT == "CAT I"),
                CatIIFindings = findings.Count(f => f.CAT == "CAT II"),
                CatIIIFindings = findings.Count(f => f.CAT == "CAT III"),
                LastScanDate = findings.Max(f => (DateTime?)f.LastScanDate)
            };

            assetSummaries.Add(summary);
        }

        // Get distinct sites for filter dropdown
        var sites = await _context.Sites.OrderBy(s => s.Name).ToListAsync();
        ViewData["Sites"] = sites;
        ViewData["CurrentSite"] = site;
        ViewData["SearchTerm"] = searchTerm;

        return View(assetSummaries);
    }

    // GET: AssetResults/Details/5 (Asset ID, not scan ID)
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        // Get asset with all findings
        var asset = await _context.Assets
            .Include(a => a.Site)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asset == null)
        {
            return NotFound();
        }

        // Get all findings for this asset
        var findings = await _context.AssetFindings
            .Where(f => f.AssetId == id.Value)
            .OrderBy(f => f.BenchmarkId)
            .ThenBy(f => f.VulnId)
            .ToListAsync();

        // Group findings by STIG (BenchmarkId)
        var stigGroups = findings
            .GroupBy(f => f.BenchmarkId ?? "Unknown")
            .Select(g => new StigFindingsGroup
            {
                BenchmarkId = g.Key,
                Findings = g.ToList(),
                TotalFindings = g.Count(),
                OpenFindings = g.Count(f => f.Result == "fail"),
                PassedFindings = g.Count(f => f.Result == "pass"),
                NotApplicable = g.Count(f => f.Result == "notapplicable"),
                NotChecked = g.Count(f => f.Result == "notchecked"),
                CatIFindings = g.Count(f => f.CAT == "CAT I" && f.Result == "fail"),
                CatIIFindings = g.Count(f => f.CAT == "CAT II" && f.Result == "fail"),
                CatIIIFindings = g.Count(f => f.CAT == "CAT III" && f.Result == "fail")
            })
            .OrderBy(g => g.BenchmarkId)
            .ToList();

        // Get import history for this asset
        var importHistory = await _context.ScanImportHistory
            .Where(h => h.AssetId == id.Value)
            .OrderByDescending(h => h.ImportDate)
            .Take(10)
            .ToListAsync();

        // Get saved checklists for this asset
        var checklists = await _context.Checklists
            .Where(c => c.AssetId == id.Value)
            .OrderByDescending(c => c.CreatedDate)
            .ToListAsync();

        ViewData["Asset"] = asset;
        ViewData["StigGroups"] = stigGroups;
        ViewData["ImportHistory"] = importHistory;
        ViewData["Checklists"] = checklists;
        ViewData["TotalFindings"] = findings.Count;
        ViewData["TotalStigs"] = stigGroups.Count;

        return View();
    }

    // GET: AssetResults/Upload
    public async Task<IActionResult> Upload()
    {
        var totalImports = await _context.ScanImportHistory.CountAsync();
        var totalAssets = await _context.AssetFindings.Select(f => f.AssetId).Distinct().CountAsync();

        ViewData["TotalImports"] = totalImports;
        ViewData["TotalAssets"] = totalAssets;

        // Get all sites for dropdown
        var sites = await _context.Sites
            .OrderBy(s => s.Name)
            .ToListAsync();

        // Get all assets for dropdown
        var assets = await _context.Assets
            .Include(a => a.Site)
            .OrderBy(a => a.Name)
            .ToListAsync();

        ViewData["Sites"] = sites;
        ViewData["Assets"] = assets;

        return View();
    }

    // POST: AssetResults/Upload
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(104857600)] // STIG SI-10: 100MB max request size
    [RequestFormLimits(MultipartBodyLengthLimit = 104857600)] // 100MB for form data
    public async Task<IActionResult> Upload(
        int? assetId,
        List<IFormFile>? xccdfFiles,
        string? progressId,
        bool forceOverride = false,
        string? overrideReason = null)
    {
        if (!assetId.HasValue)
        {
            ModelState.AddModelError("", "Please select an asset to associate with these scan results.");
            var assets = await _context.Assets.Include(a => a.Site).OrderBy(a => a.Name).ToListAsync();
            ViewData["Assets"] = assets;
            return View();
        }

        if (xccdfFiles == null || !xccdfFiles.Any())
        {
            ModelState.AddModelError("", "Please select at least one scan result file to upload.");
            var assets = await _context.Assets.Include(a => a.Site).OrderBy(a => a.Name).ToListAsync();
            ViewData["Assets"] = assets;
            return View();
        }

        // Admin-only override check
        if (forceOverride && !User.IsInRole("Admin"))
        {
            _logger.LogWarning(
                "SECURITY: Non-admin user {User} attempted to use forceOverride during import",
                User.Identity?.Name);
            forceOverride = false;
        }

        // STIG SI-10: Validate all files before processing
        const long maxFileSize = 52428800; // 50MB per file
        var allowedContentTypes = new[] { "text/xml", "application/xml", "application/zip", "application/x-zip-compressed", "application/octet-stream", "application/json", "text/plain" };

        foreach (var file in xccdfFiles)
        {
            if (file.Length > 0)
            {
                // File size validation
                if (file.Length > maxFileSize)
                {
                    ModelState.AddModelError("", $"File '{file.FileName}' exceeds maximum size of {maxFileSize / 1048576}MB");
                    var assets = await _context.Assets.Include(a => a.Site).OrderBy(a => a.Name).ToListAsync();
                    ViewData["Assets"] = assets;
                    return View();
                }

                // MIME type validation - allow various content types for different file formats
                var fileExtension = Path.GetExtension(file.FileName).ToLower();
                var validExtensions = new[] { ".xml", ".zip", ".ckl", ".cklb" };

                if (!validExtensions.Contains(fileExtension))
                {
                    _logger.LogWarning("SECURITY: Rejected upload with invalid file extension. " +
                        "Filename: {FileName}, ContentType: {ContentType}, User: {User}",
                        file.FileName, file.ContentType, User.Identity?.Name);

                    ModelState.AddModelError("", $"File '{file.FileName}' has invalid extension. Allowed: .xml, .zip, .ckl, .cklb");
                    var assets = await _context.Assets.Include(a => a.Site).OrderBy(a => a.Name).ToListAsync();
                    ViewData["Assets"] = assets;
                    return View();
                }
            }
        }

        try
        {
            var username = User.Identity?.Name ?? "Unknown";
            int successCount = 0;
            int errorCount = 0;
            int findingsAdded = 0;
            int findingsUpdated = 0;
            int rulesSkipped = 0; // Track protected rules that were skipped
            var errors = new List<string>();
            int currentFileIndex = 0;
            int processedFiles = 0;

            // Update initial progress
            if (!string.IsNullOrEmpty(progressId))
            {
                _progressService.UpdateProgress(progressId, 0, 0, 0, 0, "Starting import...");
            }

            foreach (var file in xccdfFiles)
            {
                if (file.Length == 0) continue;

                currentFileIndex++;

                try
                {
                    var fileName = Path.GetFileName(file.FileName);

                    // Update progress: starting file
                    if (!string.IsNullOrEmpty(progressId))
                    {
                        _progressService.UpdateProgress(
                            progressId,
                            currentFileIndex,
                            processedFiles,
                            successCount,
                            errorCount,
                            $"Processing: {fileName}");
                    }

                    // Handle ZIP files
                    if (Path.GetExtension(fileName).Equals(".zip", StringComparison.OrdinalIgnoreCase))
                    {
                        using var zipArchive = new ZipArchive(file.OpenReadStream(), ZipArchiveMode.Read);
                        var xmlEntries = zipArchive.Entries.Where(e =>
                            Path.GetExtension(e.Name).Equals(".xml", StringComparison.OrdinalIgnoreCase));

                        foreach (var xmlEntry in xmlEntries)
                        {
                            try
                            {
                                using var xmlStream = xmlEntry.Open();
                                var (importHistory, findings) = await _parserService.ParseXCCDFAsync(xmlStream, xmlEntry.Name, username, assetId.Value);
                                var (added, updated) = await UpsertFindings(importHistory, findings);
                                findingsAdded += added;
                                findingsUpdated += updated;
                                successCount++;
                            }
                            catch (Exception ex)
                            {
                                errorCount++;
                                errors.Add($"{xmlEntry.Name}: {ex.Message}");
                            }
                        }
                    }
                    else if (Path.GetExtension(fileName).Equals(".xml", StringComparison.OrdinalIgnoreCase))
                    {
                        using var xmlStream = file.OpenReadStream();
                        var (importHistory, findings) = await _parserService.ParseXCCDFAsync(xmlStream, fileName, username, assetId.Value);
                        var (added, updated) = await UpsertFindings(importHistory, findings);
                        findingsAdded += added;
                        findingsUpdated += updated;
                        successCount++;
                        processedFiles++;
                    }
                    else if (Path.GetExtension(fileName).Equals(".ckl", StringComparison.OrdinalIgnoreCase))
                    {
                        using var cklStream = file.OpenReadStream();
                        var (importHistory, findings, stigLibraryItems) = await _checklistParserService.ParseChecklistAsync(cklStream, fileName, username, assetId.Value, isJson: false);

                        // Upsert STIG Library data first (with protection check)
                        var (libAdded, libUpdated, libSkipped) = await UpsertSTIGLibraryItems(stigLibraryItems, forceOverride);
                        rulesSkipped += libSkipped;

                        // Then upsert findings
                        var (added, updated) = await UpsertFindings(importHistory, findings);
                        findingsAdded += added;
                        findingsUpdated += updated;

                        // Log protection info to import history
                        if (libSkipped > 0)
                        {
                            importHistory.ProtectedRulesSkipped = libSkipped;
                            importHistory.AdminOverrideUsed = forceOverride;
                            importHistory.AdminOverrideBy = forceOverride ? username : null;
                            importHistory.AdminOverrideReason = forceOverride ? overrideReason : null;
                            await _context.SaveChangesAsync();
                        }

                        successCount++;
                        processedFiles++;
                    }
                    else if (Path.GetExtension(fileName).Equals(".cklb", StringComparison.OrdinalIgnoreCase))
                    {
                        using var cklbStream = file.OpenReadStream();
                        var (importHistory, findings, stigLibraryItems) = await _checklistParserService.ParseChecklistAsync(cklbStream, fileName, username, assetId.Value, isJson: true);

                        // Upsert STIG Library data first (with protection check)
                        var (libAdded, libUpdated, libSkipped) = await UpsertSTIGLibraryItems(stigLibraryItems, forceOverride);
                        rulesSkipped += libSkipped;

                        // Then upsert findings
                        var (added, updated) = await UpsertFindings(importHistory, findings);
                        findingsAdded += added;
                        findingsUpdated += updated;

                        // Log protection info to import history
                        if (libSkipped > 0)
                        {
                            importHistory.ProtectedRulesSkipped = libSkipped;
                            importHistory.AdminOverrideUsed = forceOverride;
                            importHistory.AdminOverrideBy = forceOverride ? username : null;
                            importHistory.AdminOverrideReason = forceOverride ? overrideReason : null;
                            await _context.SaveChangesAsync();
                        }

                        successCount++;
                        processedFiles++;
                    }
                    else
                    {
                        errorCount++;
                        errors.Add($"{fileName}: Invalid file format (must be .xml, .ckl, .cklb, or .zip)");
                        processedFiles++;
                    }

                    // Update progress: file completed
                    if (!string.IsNullOrEmpty(progressId))
                    {
                        _progressService.UpdateProgress(
                            progressId,
                            currentFileIndex,
                            processedFiles,
                            successCount,
                            errorCount,
                            $"Completed: {fileName}");
                    }
                }
                catch (Exception ex)
                {
                    errorCount++;
                    errors.Add($"{file.FileName}: {ex.Message}");
                    processedFiles++;

                    // Update progress: file error
                    if (!string.IsNullOrEmpty(progressId))
                    {
                        _progressService.UpdateProgress(
                            progressId,
                            currentFileIndex,
                            processedFiles,
                            successCount,
                            errorCount,
                            $"Error processing: {file.FileName}");
                    }
                }
            }

            if (errorCount > 0)
            {
                var errorMessage = $"Import completed with errors. Files: {successCount}, Findings Added: {findingsAdded}, Updated: {findingsUpdated}, Errors: {errorCount}";
                if (rulesSkipped > 0)
                {
                    errorMessage += $", Rules Skipped (Protected): {rulesSkipped}";
                }
                if (errors.Any())
                {
                    errorMessage += "<br/><strong>Error details:</strong><ul>" +
                        string.Join("", errors.Take(10).Select(e => $"<li>{e}</li>")) +
                        (errors.Count > 10 ? $"<li>...and {errors.Count - 10} more errors</li>" : "") +
                        "</ul>";
                }

                TempData["WarningMessage"] = errorMessage;

                // Mark progress as complete
                if (!string.IsNullOrEmpty(progressId))
                {
                    _progressService.CompleteProgress(progressId, false, $"Import completed with {errorCount} error(s)");
                }
            }
            else
            {
                var successMessage = $"Successfully imported {successCount} file(s). Findings Added: {findingsAdded}, Updated: {findingsUpdated}";
                if (rulesSkipped > 0)
                {
                    successMessage += $", Rules Skipped (Protected): {rulesSkipped}";
                    TempData["InfoMessage"] = $"{rulesSkipped} STIG rules were skipped because they have active STPs or POAMs. Use admin override to force update these rules.";
                }
                TempData["SuccessMessage"] = successMessage;

                // Mark progress as complete
                if (!string.IsNullOrEmpty(progressId))
                {
                    _progressService.CompleteProgress(progressId, true, $"Successfully imported {successCount} file(s)");
                }
            }

            return RedirectToAction(nameof(Details), new { id = assetId.Value });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"Error processing scan files: {ex.Message}");
            var assets = await _context.Assets.Include(a => a.Site).OrderBy(a => a.Name).ToListAsync();
            ViewData["Assets"] = assets;
            return View();
        }
    }

    // GET: AssetResults/CreateProgress
    [HttpGet]
    public IActionResult CreateProgress(int fileCount)
    {
        var progressId = _progressService.CreateProgress(fileCount);
        return Json(new { progressId });
    }

    // GET: AssetResults/GetProgress
    [HttpGet]
    public IActionResult GetProgress(string progressId)
    {
        var progress = _progressService.GetProgress(progressId);
        if (progress == null)
        {
            return NotFound(new { error = "Progress not found" });
        }

        return Json(progress);
    }

    /// <summary>
    /// Preview scan import to detect conflicts with manually verified findings and STPs
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> PreviewImport(int assetId)
    {
        var asset = await _context.Assets
            .Include(a => a.Site)
            .FirstOrDefaultAsync(a => a.Id == assetId);

        if (asset == null)
        {
            return NotFound();
        }

        // Get all findings for this asset with manual overrides
        var protectedFindings = await _context.AssetFindings
            .Where(f => f.AssetId == assetId && f.ManualOverride)
            .Select(f => new
            {
                f.Id,
                f.VulnId,
                f.BenchmarkId,
                f.Result,
                f.ManualOverrideDate,
                f.ManualOverrideBy,
                f.ManualOverrideReason,
                f.STPTestCaseId
            })
            .ToListAsync();

        // Get findings linked to STP test cases
        var stpLinkedFindings = await _context.AssetFindings
            .Where(f => f.AssetId == assetId && f.STPTestCaseId != null)
            .Select(f => new
            {
                f.Id,
                f.VulnId,
                f.BenchmarkId,
                f.Result,
                f.STPTestCaseId
            })
            .ToListAsync();

        // Get STP test case details for linked findings
        var stpTestCaseIds = stpLinkedFindings
            .Where(f => f.STPTestCaseId.HasValue)
            .Select(f => f.STPTestCaseId!.Value)
            .Distinct()
            .ToList();

        var stpTestCases = await _context.STPTestCases
            .Where(tc => stpTestCaseIds.Contains(tc.Id))
            .Include(tc => tc.STP)
            .Select(tc => new
            {
                tc.Id,
                tc.TestStatus,
                tc.ActualResult,
                STPName = tc.STP != null ? tc.STP.Title : null,
                tc.TestedBy,
                tc.TestDate
            })
            .ToListAsync();

        // Count total findings for context
        var totalFindings = await _context.AssetFindings
            .CountAsync(f => f.AssetId == assetId);

        var previewData = new
        {
            Asset = new { asset.Id, asset.Name, SiteName = asset.Site?.Name },
            TotalFindings = totalFindings,
            ProtectedFindings = protectedFindings.Count,
            STPLinkedFindings = stpLinkedFindings.Count,
            ProtectedDetails = protectedFindings.Select(f => new
            {
                f.VulnId,
                f.BenchmarkId,
                f.Result,
                f.ManualOverrideDate,
                f.ManualOverrideBy,
                Reason = f.ManualOverrideReason ?? "No reason provided",
                HasSTP = f.STPTestCaseId.HasValue
            }),
            STPDetails = stpLinkedFindings.Select(f =>
            {
                var testCase = stpTestCases.FirstOrDefault(tc => tc.Id == f.STPTestCaseId);
                return new
                {
                    f.VulnId,
                    f.BenchmarkId,
                    f.Result,
                    STPName = testCase?.STPName,
                    TestStatus = testCase?.TestStatus,
                    TestResult = testCase?.ActualResult,
                    TestedBy = testCase?.TestedBy,
                    TestDate = testCase?.TestDate
                };
            }),
            Message = protectedFindings.Count > 0
                ? $"{protectedFindings.Count} finding(s) are protected by manual override and will NOT be changed by this import."
                : "No protected findings. All findings may be updated by this import."
        };

        return Json(previewData);
    }

    /// <summary>
    /// Analyze STIG Library rules for protection status before import.
    /// Returns information about which rules have active STPs or POAMs.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> AnalyzeRuleProtection([FromBody] List<string>? vulnIds)
    {
        try
        {
            if (vulnIds == null || !vulnIds.Any())
            {
                return Json(new
                {
                    success = true,
                    totalRules = 0,
                    protectedRules = 0,
                    protectedItems = new List<object>()
                });
            }

            var username = User.Identity?.Name ?? "Unknown";
            var protectedVulnIds = await _importAnalysisService.GetProtectedVulnIdsAsync(vulnIds);

            // Get detailed protection info for protected rules
            var protectedItems = new List<object>();
            foreach (var vulnId in protectedVulnIds)
            {
                var protection = await _importAnalysisService.GetProtectionStatusAsync(vulnId);
                protectedItems.Add(new
                {
                    vulnId = protection.VulnId,
                    hasActiveSTP = protection.HasActiveSTP,
                    hasActivePOAM = protection.HasActivePOAM,
                    stps = protection.STPs.Select(s => new
                    {
                        s.STPNumber,
                        s.STPTitle,
                        s.TestStatus,
                        s.LinkedPOAMNumber
                    }),
                    poamNumbers = protection.POAMNumbers,
                    protectionReason = protection.ProtectionReason
                });
            }

            return Json(new
            {
                success = true,
                totalRules = vulnIds.Count,
                protectedRules = protectedVulnIds.Count,
                safeToUpdate = vulnIds.Count - protectedVulnIds.Count,
                protectedItems,
                message = protectedVulnIds.Count > 0
                    ? $"{protectedVulnIds.Count} rule(s) are protected by active STPs or POAMs and will be skipped during import."
                    : "No protected rules. All rules may be updated by this import.",
                isAdmin = User.IsInRole("Admin")
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing rule protection");
            return Json(new { success = false, message = $"Error analyzing protection: {ex.Message}" });
        }
    }

    /// <summary>
    /// Get protection status for a single VulnId
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetRuleProtectionStatus(string vulnId)
    {
        try
        {
            if (string.IsNullOrEmpty(vulnId))
            {
                return Json(new { success = false, message = "VulnId is required" });
            }

            var protection = await _importAnalysisService.GetProtectionStatusAsync(vulnId);

            return Json(new
            {
                success = true,
                vulnId = protection.VulnId,
                isProtected = protection.IsProtected,
                hasActiveSTP = protection.HasActiveSTP,
                hasActivePOAM = protection.HasActivePOAM,
                stps = protection.STPs.Select(s => new
                {
                    s.STPNumber,
                    s.STPTitle,
                    s.TestStatus,
                    s.LinkedPOAMNumber,
                    s.AssignedTo
                }),
                poamNumbers = protection.POAMNumbers,
                protectionReason = protection.ProtectionReason
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting protection status for {VulnId}", vulnId);
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    /// <summary>
    /// Set or remove manual override protection for a finding
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetManualOverride(int findingId, bool enabled, string? reason)
    {
        var finding = await _context.AssetFindings.FindAsync(findingId);
        if (finding == null)
        {
            return NotFound(new { error = "Finding not found" });
        }

        var username = User.Identity?.Name ?? "Unknown";

        finding.ManualOverride = enabled;
        finding.ManualOverrideDate = enabled ? DateTime.UtcNow : null;
        finding.ManualOverrideBy = enabled ? username : null;
        finding.ManualOverrideReason = enabled ? reason : null;
        finding.LastModifiedDate = DateTime.UtcNow;
        finding.ModifiedBy = username;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Manual override {Action} for finding {FindingId} ({VulnId}) by {User}. Reason: {Reason}",
            enabled ? "enabled" : "disabled", findingId, finding.VulnId, username, reason ?? "N/A");

        return Json(new
        {
            success = true,
            message = enabled
                ? $"Manual override enabled for {finding.VulnId}. This finding will be protected from scan imports."
                : $"Manual override disabled for {finding.VulnId}. This finding will be updated by future scan imports."
        });
    }

    /// <summary>
    /// Bulk set manual override for multiple findings
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkSetManualOverride([FromBody] BulkManualOverrideRequest request)
    {
        if (request.FindingIds == null || !request.FindingIds.Any())
        {
            return BadRequest(new { error = "No findings specified" });
        }

        var username = User.Identity?.Name ?? "Unknown";
        var findings = await _context.AssetFindings
            .Where(f => request.FindingIds.Contains(f.Id))
            .ToListAsync();

        foreach (var finding in findings)
        {
            finding.ManualOverride = request.Enabled;
            finding.ManualOverrideDate = request.Enabled ? DateTime.UtcNow : null;
            finding.ManualOverrideBy = request.Enabled ? username : null;
            finding.ManualOverrideReason = request.Enabled ? request.Reason : null;
            finding.LastModifiedDate = DateTime.UtcNow;
            finding.ModifiedBy = username;
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Bulk manual override {Action} for {Count} findings by {User}",
            request.Enabled ? "enabled" : "disabled", findings.Count, username);

        return Json(new
        {
            success = true,
            count = findings.Count,
            message = request.Enabled
                ? $"Manual override enabled for {findings.Count} findings."
                : $"Manual override disabled for {findings.Count} findings."
        });
    }

    /// <summary>
    /// Upserts findings: updates existing or adds new ones
    /// Also enriches findings with STIG Library data automatically
    /// Returns (addedCount, updatedCount)
    /// </summary>
    private async Task<(int added, int updated)> UpsertFindings(ScanImportHistory importHistory, List<AssetFinding> findings)
    {
        int added = 0;
        int updated = 0;

        // Save import history first
        _context.ScanImportHistory.Add(importHistory);

        // Get unique VulnIds from findings to match with STIG Library
        var vulnIds = findings
            .Where(f => !string.IsNullOrEmpty(f.VulnId))
            .Select(f => f.VulnId!)
            .Distinct()
            .ToList();

        // Fetch matching STIG Library entries in bulk
        var stigLibraryEntries = await _context.STIGLibrary
            .Where(s => vulnIds.Contains(s.VulnId))
            .ToDictionaryAsync(s => s.VulnId, s => s);

        _logger.LogInformation("XCCDF Import: Found {MatchCount}/{TotalCount} VulnIds in STIGLibrary for enrichment",
            stigLibraryEntries.Count, vulnIds.Count);

        // Log sample of missing VulnIds for debugging
        var missingVulnIds = vulnIds.Where(v => !stigLibraryEntries.ContainsKey(v)).Take(5).ToList();
        if (missingVulnIds.Any())
        {
            _logger.LogWarning("XCCDF Import: Sample missing VulnIds (not in STIGLibrary): {Missing}",
                string.Join(", ", missingVulnIds));
        }

        // DEDUPLICATION: Some XCCDF files have multiple results for the same VulnId
        // (e.g., "V-250319 Part 1 of 2" and "V-250319 Part 2 of 2" both parse as "V-250319")
        // We need to deduplicate within the batch before upserting to avoid unique constraint violations
        var originalCount = findings.Count;

        // Separate findings with null VulnId (these don't conflict with the unique index)
        var nullVulnIdFindings = findings.Where(f => string.IsNullOrEmpty(f.VulnId)).ToList();
        var nonNullVulnIdFindings = findings.Where(f => !string.IsNullOrEmpty(f.VulnId)).ToList();

        // Group by unique key and keep the "worst" result (fail > other > pass)
        // This ensures we don't miss any failures when deduplicating
        var deduplicatedFindings = nonNullVulnIdFindings
            .GroupBy(f => new { f.AssetId, f.VulnId, f.BenchmarkId })
            .Select(g =>
            {
                if (g.Count() == 1)
                    return g.First();

                // Priority: fail/open > not_applicable/informational > pass/notafinding
                var prioritized = g.OrderByDescending(f =>
                {
                    var result = f.Result?.ToLowerInvariant() ?? "";
                    if (result.Contains("fail") || result.Contains("open"))
                        return 3;
                    if (result.Contains("error") || result.Contains("unknown"))
                        return 2;
                    if (result.Contains("not_applicable") || result.Contains("notapplicable") || result.Contains("informational"))
                        return 1;
                    return 0; // pass, notafinding, etc.
                })
                .ThenByDescending(f => f.LastScanDate) // Most recent scan if same priority
                .First();

                _logger.LogDebug("Deduplicated {Count} findings for VulnId={VulnId} - kept result '{Result}'",
                    g.Count(), g.Key.VulnId, prioritized.Result);

                return prioritized;
            })
            .ToList();

        // Combine deduplicated non-null findings with null VulnId findings
        findings = deduplicatedFindings.Concat(nullVulnIdFindings).ToList();

        if (originalCount != findings.Count)
        {
            _logger.LogInformation("XCCDF Import: Deduplicated {Original} findings to {Final} (removed {Removed} duplicates within batch)",
                originalCount, findings.Count, originalCount - findings.Count);
        }

        foreach (var newFinding in findings)
        {
            // Enrich finding with STIG Library data if available
            if (!string.IsNullOrEmpty(newFinding.VulnId) && stigLibraryEntries.TryGetValue(newFinding.VulnId, out var stigEntry))
            {
                // Enrich missing data from STIG Library
                if (string.IsNullOrEmpty(newFinding.GroupId))
                    newFinding.GroupId = stigEntry.GroupId;

                if (string.IsNullOrEmpty(newFinding.RuleVersion) && !string.IsNullOrEmpty(stigEntry.RuleVersion))
                    newFinding.RuleVersion = stigEntry.RuleVersion;

                if (string.IsNullOrEmpty(newFinding.StigId) && !string.IsNullOrEmpty(stigEntry.RuleId))
                    newFinding.StigId = stigEntry.RuleId;

                // Update severity/CAT from library if not set
                if (string.IsNullOrEmpty(newFinding.Severity) && !string.IsNullOrEmpty(stigEntry.Severity))
                    newFinding.Severity = stigEntry.Severity;

                if (string.IsNullOrEmpty(newFinding.CAT) && !string.IsNullOrEmpty(stigEntry.CAT))
                    newFinding.CAT = stigEntry.CAT;

                // Merge CCI references if additional ones exist in library
                if (string.IsNullOrEmpty(newFinding.CCIReferences) && !string.IsNullOrEmpty(stigEntry.CCIReferences))
                    newFinding.CCIReferences = stigEntry.CCIReferences;

                // Enrich legacy IDs from library
                if (string.IsNullOrEmpty(newFinding.LegacyIds) && !string.IsNullOrEmpty(stigEntry.LegacyIds))
                    newFinding.LegacyIds = stigEntry.LegacyIds;

                // Enrich Message with VulnDiscussion or RuleTitle from library
                if (string.IsNullOrEmpty(newFinding.Message))
                {
                    newFinding.Message = !string.IsNullOrEmpty(stigEntry.VulnDiscussion)
                        ? stigEntry.VulnDiscussion
                        : stigEntry.RuleTitle;
                }

                _logger.LogDebug("Enriched finding {VulnId} from STIGLibrary: CCIs={CCIs}, CAT={CAT}",
                    newFinding.VulnId, newFinding.CCIReferences ?? "(none)", newFinding.CAT ?? "(none)");
            }
            else if (!string.IsNullOrEmpty(newFinding.VulnId))
            {
                _logger.LogDebug("No STIGLibrary entry found for VulnId={VulnId}", newFinding.VulnId);
            }

            // Check if finding already exists for this Asset + VulnId + BenchmarkId
            // Must handle null VulnId case (SQL null != null, so use explicit null check)
            AssetFinding? existing = null;
            if (!string.IsNullOrEmpty(newFinding.VulnId))
            {
                existing = await _context.AssetFindings
                    .FirstOrDefaultAsync(f =>
                        f.AssetId == newFinding.AssetId &&
                        f.VulnId == newFinding.VulnId &&
                        f.BenchmarkId == newFinding.BenchmarkId);
            }
            else
            {
                // Fallback: match by RuleId if VulnId is null
                existing = await _context.AssetFindings
                    .FirstOrDefaultAsync(f =>
                        f.AssetId == newFinding.AssetId &&
                        f.RuleId == newFinding.RuleId &&
                        f.BenchmarkId == newFinding.BenchmarkId);
            }

            if (existing != null)
            {
                // Check if this finding has ManualOverride protection
                if (existing.ManualOverride)
                {
                    // Only update non-critical fields, preserve manual verification
                    existing.LastScanDate = newFinding.LastScanDate;
                    existing.LastScanFileName = newFinding.LastScanFileName;
                    // Preserve existing Result - don't overwrite manually verified status
                    // Append scan message to existing comments for audit trail
                    if (!string.IsNullOrEmpty(newFinding.Message))
                    {
                        var scanNote = $"[Scan {newFinding.LastScanDate:yyyy-MM-dd}] Automated scan reported: {newFinding.Result}";
                        existing.FindingDetails = string.IsNullOrEmpty(existing.FindingDetails)
                            ? scanNote
                            : $"{existing.FindingDetails}\n{scanNote}";
                    }
                    existing.LastModifiedDate = DateTime.UtcNow;
                    _logger.LogInformation("Finding {VulnId} has ManualOverride - preserving manual status '{ManualResult}', scan reported '{ScanResult}'",
                        existing.VulnId, existing.Result, newFinding.Result);
                }
                else
                {
                    // Normal update - no manual override protection
                    // Track status changes before updating
                    if (existing.Result != newFinding.Result)
                    {
                        existing.PreviousResult = existing.Result;
                        existing.LastStatusChangeDate = DateTime.UtcNow;
                    }

                    existing.Result = newFinding.Result;
                    existing.LastScanDate = newFinding.LastScanDate;
                    existing.LastScanFileName = newFinding.LastScanFileName;
                    existing.Message = newFinding.Message;
                    existing.Severity = newFinding.Severity;
                    existing.CAT = newFinding.CAT;
                    existing.Weight = newFinding.Weight;
                    existing.CheckTime = newFinding.CheckTime;
                    existing.CCIReferences = newFinding.CCIReferences;
                    existing.LegacyIds = newFinding.LegacyIds;
                    existing.GroupId = newFinding.GroupId;
                    existing.RuleVersion = newFinding.RuleVersion;
                    existing.StigId = newFinding.StigId;
                    existing.LastModifiedDate = DateTime.UtcNow;
                }

                updated++;
            }
            else
            {
                // Add new finding
                _context.AssetFindings.Add(newFinding);
                added++;
            }
        }

        // Update import history counts
        importHistory.FindingsAdded = added;
        importHistory.FindingsUpdated = updated;

        await _context.SaveChangesAsync();

        return (added, updated);
    }

    /// <summary>
    /// Upserts STIG Library items from checklist imports
    /// Automatically populates or updates the STIG Library with data from CKL/CKLB files
    /// </summary>
    /// <param name="stigLibraryItems">List of STIG library items to upsert</param>
    /// <param name="forceOverride">If true, updates protected rules (admin only)</param>
    /// <returns>Tuple of (added count, updated count, skipped count)</returns>
    private async Task<(int added, int updated, int skipped)> UpsertSTIGLibraryItems(
        List<STIGLibrary> stigLibraryItems,
        bool forceOverride = false)
    {
        if (stigLibraryItems == null || !stigLibraryItems.Any())
            return (0, 0, 0);

        int addedCount = 0;
        int updatedCount = 0;
        int skippedCount = 0;

        // Get unique VulnIds from incoming items
        var vulnIds = stigLibraryItems
            .Select(s => s.VulnId)
            .Distinct()
            .ToList();

        // Get protected VulnIds (those with active STPs or POAMs)
        var protectedVulnIds = forceOverride
            ? new HashSet<string>() // Skip protection check if override
            : await _importAnalysisService.GetProtectedVulnIdsAsync(vulnIds);

        // Fetch existing STIG Library entries
        var existingItems = await _context.STIGLibrary
            .Where(s => vulnIds.Contains(s.VulnId))
            .ToDictionaryAsync(s => s.VulnId, s => s);

        foreach (var newItem in stigLibraryItems)
        {
            // Check if this VulnId is protected
            if (protectedVulnIds.Contains(newItem.VulnId))
            {
                skippedCount++;
                _logger.LogInformation(
                    "Skipped protected STIG Library entry: {VulnId} (active STP/POAM)",
                    newItem.VulnId);
                continue;
            }

            if (existingItems.TryGetValue(newItem.VulnId, out var existing))
            {
                // Update existing entry if new data is more recent or has more detail
                // Only update if the new version is newer or if critical fields are empty
                bool shouldUpdate = false;

                if (!string.IsNullOrEmpty(newItem.Version) && newItem.Version != existing.Version)
                {
                    // New version - update everything
                    shouldUpdate = true;
                }
                else if (string.IsNullOrEmpty(existing.VulnDiscussion) && !string.IsNullOrEmpty(newItem.VulnDiscussion))
                {
                    // Missing critical data - update
                    shouldUpdate = true;
                }

                if (shouldUpdate)
                {
                    existing.BenchmarkId = newItem.BenchmarkId;
                    existing.Title = newItem.Title;
                    existing.Version = newItem.Version;
                    existing.Release = newItem.Release;
                    existing.RuleId = newItem.RuleId;
                    existing.GroupId = newItem.GroupId;
                    existing.RuleVersion = newItem.RuleVersion;
                    existing.RuleTitle = newItem.RuleTitle;
                    existing.Severity = newItem.Severity;
                    existing.Weight = newItem.Weight;
                    existing.CAT = newItem.CAT;
                    existing.VulnDiscussion = newItem.VulnDiscussion;
                    existing.IAControls = newItem.IAControls;
                    existing.CheckContent = newItem.CheckContent;
                    existing.FixText = newItem.FixText;
                    existing.FalsePositives = newItem.FalsePositives;
                    existing.FalseNegatives = newItem.FalseNegatives;
                    existing.Documentable = newItem.Documentable;
                    existing.Mitigations = newItem.Mitigations;
                    existing.SeverityOverrideGuidance = newItem.SeverityOverrideGuidance;
                    existing.PotentialImpacts = newItem.PotentialImpacts;
                    existing.ThirdPartyTools = newItem.ThirdPartyTools;
                    existing.MitigationControl = newItem.MitigationControl;
                    existing.Responsibility = newItem.Responsibility;
                    existing.CheckContentRef = newItem.CheckContentRef;
                    existing.CCIReferences = newItem.CCIReferences;
                    existing.SourceFileName = newItem.SourceFileName;
                    existing.ImportDate = DateTime.UtcNow;
                    existing.ImportedBy = newItem.ImportedBy;
                    existing.LastModifiedDate = DateTime.UtcNow;
                    existing.ModifiedBy = newItem.ImportedBy;
                    existing.SearchableText = newItem.SearchableText;

                    updatedCount++;
                    _logger.LogInformation("Updated STIG Library entry: {VulnId} from {SourceFile}",
                        existing.VulnId, newItem.SourceFileName);
                }
            }
            else
            {
                // Add new STIG Library entry
                _context.STIGLibrary.Add(newItem);
                addedCount++;
                _logger.LogInformation("Added new STIG Library entry: {VulnId} from {SourceFile}",
                    newItem.VulnId, newItem.SourceFileName);
            }
        }

        await _context.SaveChangesAsync();

        if (skippedCount > 0)
        {
            _logger.LogInformation(
                "STIG Library import complete: {Added} added, {Updated} updated, {Skipped} skipped (protected)",
                addedCount, updatedCount, skippedCount);
        }

        return (addedCount, updatedCount, skippedCount);
    }

    /// <summary>
    /// Creates a checklist by matching findings to STIG Library
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> CreateChecklist(int assetId, string? benchmarkId = null)
    {
        var asset = await _context.Assets
            .Include(a => a.Site)
            .FirstOrDefaultAsync(a => a.Id == assetId);

        if (asset == null)
        {
            return NotFound();
        }

        // Get findings for this asset, optionally filtered by benchmark
        var findingsQuery = _context.AssetFindings
            .Where(f => f.AssetId == assetId);

        if (!string.IsNullOrEmpty(benchmarkId))
        {
            findingsQuery = findingsQuery.Where(f => f.BenchmarkId == benchmarkId);
        }

        var findings = await findingsQuery.ToListAsync();

        // Get unique VulnIds from findings
        var vulnIds = findings
            .Where(f => !string.IsNullOrEmpty(f.VulnId))
            .Select(f => f.VulnId!)
            .Distinct()
            .ToList();

        // Match findings to STIG Library
        var stigItems = await _context.STIGLibrary
            .Where(s => vulnIds.Contains(s.VulnId))
            .ToListAsync();

        // Create checklist data structure
        var checklistItems = findings
            .Select(finding =>
            {
                var stigItem = stigItems.FirstOrDefault(s => s.VulnId == finding.VulnId);
                return new ChecklistItem
                {
                    Finding = finding,
                    STIGLibraryItem = stigItem,
                    HasSTIGData = stigItem != null
                };
            })
            .OrderBy(c => c.Finding.BenchmarkId)
            .ThenBy(c => c.Finding.CAT)
            .ThenBy(c => c.Finding.VulnId)
            .ToList();

        ViewData["Asset"] = asset;
        ViewData["BenchmarkId"] = benchmarkId;
        ViewData["MatchedCount"] = checklistItems.Count(c => c.HasSTIGData);
        ViewData["TotalCount"] = checklistItems.Count;

        return View(checklistItems);
    }

    /// <summary>
    /// Saves a checklist to the database
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveChecklist(int assetId, string? benchmarkId, string checklistName, string? description)
    {
        var asset = await _context.Assets.FindAsync(assetId);
        if (asset == null)
        {
            return NotFound();
        }

        var username = User.Identity?.Name ?? "Unknown";

        // Get findings for this asset
        var findingsQuery = _context.AssetFindings
            .Where(f => f.AssetId == assetId);

        if (!string.IsNullOrEmpty(benchmarkId))
        {
            findingsQuery = findingsQuery.Where(f => f.BenchmarkId == benchmarkId);
        }

        var findings = await findingsQuery.ToListAsync();

        // Create the checklist
        var checklist = new Checklist
        {
            Name = checklistName,
            Description = description,
            AssetId = assetId,
            BenchmarkId = benchmarkId,
            CreatedDate = DateTime.UtcNow,
            CreatedBy = username,
            Status = "Draft",
            TotalItems = findings.Count,
            FailedItems = findings.Count(f => f.Result == "fail"),
            PassedItems = findings.Count(f => f.Result == "pass"),
            CompletedItems = findings.Count(f => f.Result == "pass" || f.Result == "fail")
        };

        _context.Checklists.Add(checklist);
        await _context.SaveChangesAsync();

        // Add checklist items
        foreach (var finding in findings)
        {
            var item = new ChecklistItemEntity
            {
                ChecklistId = checklist.Id,
                FindingId = finding.Id,
                CreatedDate = DateTime.UtcNow
            };
            _context.ChecklistItems.Add(item);
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Checklist '{checklistName}' created successfully with {findings.Count} items.";
        return RedirectToAction("ViewChecklist", new { id = checklist.Id });
    }

    /// <summary>
    /// View a saved checklist
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ViewChecklist(int id)
    {
        var checklist = await _context.Checklists
            .Include(c => c.Asset)
            .ThenInclude(a => a!.Site)
            .Include(c => c.Items)
            .ThenInclude(i => i.Finding)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (checklist == null)
        {
            return NotFound();
        }

        // Get STIG Library data for matching
        var findingIds = checklist.Items.Select(i => i.FindingId).ToList();
        var findings = await _context.AssetFindings
            .Where(f => findingIds.Contains(f.Id))
            .ToListAsync();

        var vulnIds = findings
            .Where(f => !string.IsNullOrEmpty(f.VulnId))
            .Select(f => f.VulnId!)
            .Distinct()
            .ToList();

        var stigItems = await _context.STIGLibrary
            .Where(s => vulnIds.Contains(s.VulnId))
            .ToDictionaryAsync(s => s.VulnId, s => s);

        // Build checklist view model
        var checklistItems = checklist.Items
            .Select(item =>
            {
                var finding = item.Finding!;
                STIGLibrary? stigItem = null;
                if (!string.IsNullOrEmpty(finding.VulnId) && stigItems.ContainsKey(finding.VulnId))
                {
                    stigItem = stigItems[finding.VulnId];
                }

                return new ChecklistItem
                {
                    Finding = finding,
                    STIGLibraryItem = stigItem,
                    HasSTIGData = stigItem != null
                };
            })
            .ToList();

        ViewData["Checklist"] = checklist;
        ViewData["MatchedCount"] = checklistItems.Count(c => c.HasSTIGData);
        ViewData["TotalCount"] = checklistItems.Count;

        return View("ViewChecklist", checklistItems);
    }

    /// <summary>
    /// Delete a checklist
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteChecklist(int id, int assetId)
    {
        var checklist = await _context.Checklists.FindAsync(id);
        if (checklist == null)
        {
            return NotFound();
        }

        _context.Checklists.Remove(checklist);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Checklist '{checklist.Name}' has been deleted.";
        return RedirectToAction("Details", new { id = assetId });
    }

    /// <summary>
    /// Update checklist status
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateChecklistStatus(int id, string status)
    {
        var checklist = await _context.Checklists.FindAsync(id);
        if (checklist == null)
        {
            return NotFound();
        }

        var username = User.Identity?.Name ?? "Unknown";
        checklist.Status = status;
        checklist.LastModifiedDate = DateTime.UtcNow;
        checklist.ModifiedBy = username;

        // Set specific fields based on status
        switch (status)
        {
            case "Submitted":
                checklist.SubmittedDate = DateTime.UtcNow;
                checklist.SubmittedBy = username;
                break;
            case "Approved":
                checklist.ApprovedDate = DateTime.UtcNow;
                checklist.ApprovedBy = username;
                break;
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Checklist status updated to '{status}'.";
        return RedirectToAction("ViewChecklist", new { id = id });
    }

    /// <summary>
    /// View detailed information for a specific checklist item
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ChecklistItemDetails(int checklistId, int findingId)
    {
        // Get the checklist
        var checklist = await _context.Checklists
            .Include(c => c.Asset)
            .ThenInclude(a => a!.Site)
            .FirstOrDefaultAsync(c => c.Id == checklistId);

        if (checklist == null)
        {
            return NotFound();
        }

        // Get the finding
        var finding = await _context.AssetFindings
            .FirstOrDefaultAsync(f => f.Id == findingId);

        if (finding == null)
        {
            return NotFound();
        }

        // Get matching STIG Library entry
        STIGLibrary? stigItem = null;
        if (!string.IsNullOrEmpty(finding.VulnId))
        {
            stigItem = await _context.STIGLibrary
                .FirstOrDefaultAsync(s => s.VulnId == finding.VulnId);
        }

        var checklistItem = new ChecklistItem
        {
            Finding = finding,
            STIGLibraryItem = stigItem,
            HasSTIGData = stigItem != null
        };

        ViewData["Checklist"] = checklist;
        return View(checklistItem);
    }

}
