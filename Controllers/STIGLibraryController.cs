using BedrockAG.Models;
using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class STIGLibraryController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly STIGXmlParserService _stigParser;
    private readonly BenchmarkImportService _importService;
    private readonly ILogger<STIGLibraryController> _logger;

    public STIGLibraryController(
        ApplicationDbContext context,
        BenchmarkImportService importService,
        ILogger<STIGLibraryController> logger)
    {
        _context = context;
        _importService = importService;
        _stigParser = new STIGXmlParserService();
        _logger = logger;
    }

    // GET: STIGLibrary
    public async Task<IActionResult> Index(string? searchTerm, string? severity, string? cat, string? benchmark, string? complianceStatus, bool? isImplemented)
    {
        var query = _context.STIGLibrary.AsQueryable();

        // Apply filters
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(s =>
                s.SearchableText!.Contains(searchTerm) ||
                s.VulnId.Contains(searchTerm) ||
                s.RuleId.Contains(searchTerm) ||
                s.RuleVersion!.Contains(searchTerm) ||
                s.RuleTitle.Contains(searchTerm));
        }

        if (!string.IsNullOrWhiteSpace(severity))
        {
            query = query.Where(s => s.Severity == severity);
        }

        if (!string.IsNullOrWhiteSpace(cat))
        {
            query = query.Where(s => s.CAT == cat);
        }

        if (!string.IsNullOrWhiteSpace(benchmark))
        {
            query = query.Where(s => s.BenchmarkId == benchmark);
        }

        if (!string.IsNullOrWhiteSpace(complianceStatus))
        {
            query = query.Where(s => s.ComplianceStatus == complianceStatus);
        }

        if (isImplemented.HasValue)
        {
            query = query.Where(s => s.IsImplemented == isImplemented.Value);
        }

        var stigs = await query
            .OrderBy(s => s.BenchmarkId)
            .ThenBy(s => s.CAT)
            .ThenBy(s => s.VulnId)
            .ToListAsync();

        // Get unique benchmarks for filter dropdown
        ViewBag.Benchmarks = await _context.STIGLibrary
            .Select(s => s.BenchmarkId)
            .Distinct()
            .OrderBy(b => b)
            .ToListAsync();

        // Calculate dashboard stats
        ViewBag.TotalSTIGs = await _context.STIGLibrary.CountAsync();
        ViewBag.TotalBenchmarks = await _context.STIGLibrary.Select(s => s.BenchmarkId).Distinct().CountAsync();
        ViewBag.HighSeverity = await _context.STIGLibrary.CountAsync(s => s.Severity == "high");
        ViewBag.Implemented = await _context.STIGLibrary.CountAsync(s => s.IsImplemented);
        ViewBag.NotImplemented = await _context.STIGLibrary.CountAsync(s => !s.IsImplemented && s.IsApplicable);

        // Pass current filter values
        ViewBag.CurrentSearchTerm = searchTerm;
        ViewBag.CurrentSeverity = severity;
        ViewBag.CurrentCAT = cat;
        ViewBag.CurrentBenchmark = benchmark;
        ViewBag.CurrentComplianceStatus = complianceStatus;
        ViewBag.CurrentIsImplemented = isImplemented;

        return View(stigs);
    }

    /// <summary>
    /// API endpoint for fetching paginated STIG data via AJAX
    /// Returns JSON for client-side rendering with loading animation
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetSTIGData(
        string? searchTerm,
        string? severity,
        string? cat,
        string? benchmark,
        string? complianceStatus,
        bool? isImplemented,
        int page = 1,
        int pageSize = 50)
    {
        var query = _context.STIGLibrary.AsQueryable();

        // Apply filters
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(s =>
                s.SearchableText!.Contains(searchTerm) ||
                s.VulnId.Contains(searchTerm) ||
                s.RuleId.Contains(searchTerm) ||
                s.RuleVersion!.Contains(searchTerm) ||
                s.RuleTitle.Contains(searchTerm));
        }

        if (!string.IsNullOrWhiteSpace(severity))
        {
            query = query.Where(s => s.Severity == severity);
        }

        if (!string.IsNullOrWhiteSpace(cat))
        {
            query = query.Where(s => s.CAT == cat);
        }

        if (!string.IsNullOrWhiteSpace(benchmark))
        {
            query = query.Where(s => s.BenchmarkId == benchmark);
        }

        if (!string.IsNullOrWhiteSpace(complianceStatus))
        {
            query = query.Where(s => s.ComplianceStatus == complianceStatus);
        }

        if (isImplemented.HasValue)
        {
            query = query.Where(s => s.IsImplemented == isImplemented.Value);
        }

        // Get total count for pagination
        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        // Get paginated data
        var stigs = await query
            .OrderBy(s => s.BenchmarkId)
            .ThenBy(s => s.CAT)
            .ThenBy(s => s.VulnId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new
            {
                s.Id,
                s.VulnId,
                s.RuleVersion,
                s.RuleTitle,
                s.BenchmarkId,
                s.Severity,
                s.CAT,
                s.SRGTitle,
                s.CCIReferences,
                s.IsImplemented,
                s.ComplianceStatus
            })
            .ToListAsync();

        return Json(new
        {
            data = stigs,
            pagination = new
            {
                currentPage = page,
                pageSize = pageSize,
                totalCount = totalCount,
                totalPages = totalPages,
                hasNextPage = page < totalPages,
                hasPreviousPage = page > 1
            }
        });
    }

    /// <summary>
    /// API endpoint for dashboard stats (quick load)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetDashboardStats()
    {
        var stats = new
        {
            totalSTIGs = await _context.STIGLibrary.CountAsync(),
            totalBenchmarks = await _context.STIGLibrary.Select(s => s.BenchmarkId).Distinct().CountAsync(),
            highSeverity = await _context.STIGLibrary.CountAsync(s => s.Severity == "high"),
            implemented = await _context.STIGLibrary.CountAsync(s => s.IsImplemented),
            notImplemented = await _context.STIGLibrary.CountAsync(s => !s.IsImplemented && s.IsApplicable),
            benchmarks = await _context.STIGLibrary.Select(s => s.BenchmarkId).Distinct().OrderBy(b => b).ToListAsync()
        };

        return Json(stats);
    }

    // GET: STIGLibrary/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var stig = await _context.STIGLibrary
            .FirstOrDefaultAsync(m => m.Id == id);

        if (stig == null)
        {
            return NotFound();
        }

        return View(stig);
    }

    // GET: STIGLibrary/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var stig = await _context.STIGLibrary.FindAsync(id);
        if (stig == null)
        {
            return NotFound();
        }
        return View(stig);
    }

    // POST: STIGLibrary/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,BenchmarkId,Title,Description,Version,Release,BenchmarkDate,StatusDate,Status,VulnId,RuleId,GroupId,RuleVersion,SRGTitle,Severity,Weight,CAT,RuleTitle,VulnDiscussion,FalsePositives,FalseNegatives,Documentable,Mitigations,SeverityOverrideGuidance,PotentialImpacts,ThirdPartyTools,MitigationControl,Responsibility,IAControls,FixId,FixText,CheckId,CheckContent,CheckContentRef,CCIReferences,LegacyIds,DCPublisher,DCSource,DCType,DCSubject,DCIdentifier,IsApplicable,IsImplemented,ImplementationDate,ImplementationNotes,ComplianceStatus,SourceFileName,ImportDate,ImportedBy")] STIGLibrary stig)
    {
        if (id != stig.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                stig.LastModifiedDate = DateTime.UtcNow;
                stig.ModifiedBy = User.Identity?.Name;
                stig.SearchableText = BuildSearchableText(stig);

                _context.Update(stig);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "STIG rule updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!STIGLibraryExists(stig.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Details), new { id = stig.Id });
        }
        return View(stig);
    }

    // GET: STIGLibrary/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var stig = await _context.STIGLibrary
            .FirstOrDefaultAsync(m => m.Id == id);

        if (stig == null)
        {
            return NotFound();
        }

        return View(stig);
    }

    // POST: STIGLibrary/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var stig = await _context.STIGLibrary.FindAsync(id);
        if (stig != null)
        {
            _context.STIGLibrary.Remove(stig);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "STIG rule deleted successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    // GET: STIGLibrary/Upload
    public IActionResult Upload()
    {
        return View();
    }

    // POST: STIGLibrary/AnalyzeUpload
    // Analyzes uploaded files and returns preview information without importing
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(104857600)]
    [RequestFormLimits(MultipartBodyLengthLimit = 104857600)]
    public async Task<IActionResult> AnalyzeUpload(IFormFile? stigFile, List<IFormFile>? stigFiles)
    {
        var previews = new List<BenchmarkImportPreview>();
        var importedBy = User.Identity?.Name ?? "System";

        try
        {
            // Single file upload
            if (stigFile != null && stigFile.Length > 0)
            {
                // Validate file
                var validationError = ValidateUploadedFile(stigFile);
                if (validationError != null)
                {
                    return Json(new { success = false, error = validationError });
                }

                var preview = await _importService.AnalyzeFileAsync(stigFile, importedBy);
                previews.Add(preview);
            }
            // Bulk upload
            else if (stigFiles != null && stigFiles.Any())
            {
                foreach (var file in stigFiles)
                {
                    if (file.Length > 0)
                    {
                        var validationError = ValidateUploadedFile(file);
                        if (validationError != null)
                        {
                            previews.Add(new BenchmarkImportPreview
                            {
                                OriginalFileName = file.FileName,
                                ParseSuccess = false,
                                ErrorMessage = validationError
                            });
                            continue;
                        }

                        var preview = await _importService.AnalyzeFileAsync(file, importedBy);
                        previews.Add(preview);
                    }
                }
            }
            else
            {
                return Json(new { success = false, error = "No files selected." });
            }

            return Json(new { success = true, previews });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing uploaded files");
            return Json(new { success = false, error = $"Error analyzing files: {ex.Message}" });
        }
    }

    // POST: STIGLibrary/ExecuteImport
    // Executes import for a single benchmark based on user's choice
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExecuteImport([FromBody] BenchmarkImportRequest request)
    {
        var importedBy = User.Identity?.Name ?? "System";

        try
        {
            var result = await _importService.ImportBenchmarkAsync(request, importedBy);
            return Json(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing import for {TempFileId}", request.TempFileId);
            return Json(new BenchmarkImportResult
            {
                Success = false,
                ErrorMessage = $"Error executing import: {ex.Message}"
            });
        }
    }

    // POST: STIGLibrary/ExecuteBulkImport
    // Executes import for multiple benchmarks
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExecuteBulkImport([FromBody] BulkBenchmarkImportRequest request)
    {
        var importedBy = User.Identity?.Name ?? "System";

        try
        {
            var result = await _importService.ImportMultipleBenchmarksAsync(request, importedBy);
            return Json(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing bulk import");
            return Json(new BulkBenchmarkImportResult
            {
                OverallSuccess = false,
                Results = new List<BenchmarkImportResult>
                {
                    new BenchmarkImportResult { Success = false, ErrorMessage = ex.Message }
                }
            });
        }
    }

    // Helper method to validate uploaded file
    private string? ValidateUploadedFile(IFormFile file)
    {
        const long maxFileSize = 52428800; // 50MB
        var allowedContentTypes = new[] { "text/xml", "application/xml", "application/zip", "application/x-zip-compressed", "application/octet-stream" };

        if (file.Length > maxFileSize)
        {
            return $"File size exceeds maximum allowed size of {maxFileSize / 1048576}MB.";
        }

        if (!file.FileName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) &&
            !file.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            return "Only XML and ZIP files are supported.";
        }

        if (!allowedContentTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
        {
            _logger.LogWarning("SECURITY: Rejected file upload with invalid content type. " +
                "Filename: {FileName}, ContentType: {ContentType}, User: {User}",
                file.FileName, file.ContentType, User.Identity?.Name);
            return $"Invalid file type: {file.ContentType}";
        }

        return null;
    }

    // POST: STIGLibrary/Upload
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(104857600)] // STIG SI-10: 100MB max request size
    [RequestFormLimits(MultipartBodyLengthLimit = 104857600)] // 100MB for form data
    public async Task<IActionResult> Upload(IFormFile? stigFile, List<IFormFile>? stigFiles, bool overwriteExisting = false)
    {
        List<STIGLibrary> stigEntries;

        try
        {
            // Single file upload
            if (stigFile != null && stigFile.Length > 0)
            {
                // STIG SI-10: File size validation (max 50MB per file)
                const long maxFileSize = 52428800; // 50MB
                if (stigFile.Length > maxFileSize)
                {
                    ModelState.AddModelError("", $"File size exceeds maximum allowed size of {maxFileSize / 1048576}MB. File size: {stigFile.Length / 1048576}MB");
                    return View();
                }

                // STIG SI-10: File extension validation
                if (!stigFile.FileName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) &&
                    !stigFile.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError("", "Only XML and ZIP files are supported.");
                    return View();
                }

                // STIG SI-10: MIME type validation
                var allowedContentTypes = new[] { "text/xml", "application/xml", "application/zip", "application/x-zip-compressed", "application/octet-stream" };
                if (!allowedContentTypes.Contains(stigFile.ContentType, StringComparer.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("SECURITY: Rejected file upload with invalid content type. " +
                        "Filename: {FileName}, ContentType: {ContentType}, User: {User}",
                        stigFile.FileName, stigFile.ContentType, User.Identity?.Name);

                    ModelState.AddModelError("", $"Invalid file type. Expected XML or ZIP file, but received: {stigFile.ContentType}");
                    return View();
                }

                using var stream = stigFile.OpenReadStream();

                if (stigFile.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    stigEntries = await _stigParser.ParseSTIGZipAsync(stream, stigFile.FileName, User.Identity?.Name ?? "System");
                }
                else
                {
                    stigEntries = await _stigParser.ParseSTIGXmlAsync(stream, stigFile.FileName, User.Identity?.Name ?? "System");
                }
            }
            // Bulk upload
            else if (stigFiles != null && stigFiles.Any())
            {
                // STIG SI-10: Validate all files before processing
                const long maxFileSize = 52428800; // 50MB per file
                var allowedContentTypes = new[] { "text/xml", "application/xml", "application/zip", "application/x-zip-compressed", "application/octet-stream" };

                foreach (var file in stigFiles)
                {
                    if (file.Length > 0)
                    {
                        // File size validation
                        if (file.Length > maxFileSize)
                        {
                            ModelState.AddModelError("", $"File '{file.FileName}' exceeds maximum size of {maxFileSize / 1048576}MB");
                            return View();
                        }

                        // MIME type validation
                        if (!allowedContentTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
                        {
                            _logger.LogWarning("SECURITY: Rejected bulk upload file with invalid content type. " +
                                "Filename: {FileName}, ContentType: {ContentType}, User: {User}",
                                file.FileName, file.ContentType, User.Identity?.Name);

                            ModelState.AddModelError("", $"File '{file.FileName}' has invalid type: {file.ContentType}");
                            return View();
                        }
                    }
                }

                var streams = new List<Stream>();
                var fileNames = new List<string>();

                foreach (var file in stigFiles)
                {
                    if (file.Length > 0)
                    {
                        streams.Add(file.OpenReadStream());
                        fileNames.Add(file.FileName);
                    }
                }

                if (!streams.Any())
                {
                    ModelState.AddModelError("", "No valid files selected.");
                    return View();
                }

                try
                {
                    stigEntries = await _stigParser.ParseMultipleSTIGZipsAsync(streams, fileNames, User.Identity?.Name ?? "System");
                }
                finally
                {
                    // Clean up streams
                    foreach (var stream in streams)
                    {
                        await stream.DisposeAsync();
                    }
                }
            }
            else
            {
                ModelState.AddModelError("", "Please select at least one STIG file to upload.");
                return View();
            }

            if (!stigEntries.Any())
            {
                ModelState.AddModelError("", "No STIG rules found in the uploaded file(s).");
                return View();
            }

            int addedCount = 0;
            int updatedCount = 0;
            int skippedCount = 0;

            foreach (var entry in stigEntries)
            {
                // Check if rule already exists
                var existing = await _context.STIGLibrary
                    .FirstOrDefaultAsync(s => s.VulnId == entry.VulnId && s.BenchmarkId == entry.BenchmarkId);

                if (existing != null)
                {
                    if (overwriteExisting)
                    {
                        // Preserve implementation data
                        entry.Id = existing.Id;
                        entry.IsApplicable = existing.IsApplicable;
                        entry.IsImplemented = existing.IsImplemented;
                        entry.ImplementationDate = existing.ImplementationDate;
                        entry.ImplementationNotes = existing.ImplementationNotes;
                        entry.ComplianceStatus = existing.ComplianceStatus;
                        entry.CreatedDate = existing.CreatedDate;
                        entry.CreatedBy = existing.CreatedBy;
                        entry.LastModifiedDate = DateTime.UtcNow;
                        entry.ModifiedBy = User.Identity?.Name;

                        _context.Entry(existing).CurrentValues.SetValues(entry);
                        updatedCount++;
                    }
                    else
                    {
                        skippedCount++;
                    }
                }
                else
                {
                    _context.STIGLibrary.Add(entry);
                    addedCount++;
                }
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"STIG import completed: {addedCount} added, {updatedCount} updated, {skippedCount} skipped.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"Error importing STIG file(s): {ex.Message}");
            return View();
        }
    }

    // GET: STIGLibrary/DeleteBenchmark
    public async Task<IActionResult> DeleteBenchmark(string benchmarkId)
    {
        if (string.IsNullOrEmpty(benchmarkId))
        {
            return NotFound();
        }

        var count = await _context.STIGLibrary.CountAsync(s => s.BenchmarkId == benchmarkId);
        ViewBag.BenchmarkId = benchmarkId;
        ViewBag.Count = count;

        return View();
    }

    // POST: STIGLibrary/DeleteBenchmark
    [HttpPost, ActionName("DeleteBenchmark")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBenchmarkConfirmed(string benchmarkId)
    {
        var stigs = await _context.STIGLibrary
            .Where(s => s.BenchmarkId == benchmarkId)
            .ToListAsync();

        if (stigs.Any())
        {
            _context.STIGLibrary.RemoveRange(stigs);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Deleted {stigs.Count} STIG rules from benchmark '{benchmarkId}'.";
        }

        return RedirectToAction(nameof(Index));
    }

    // GET: STIGLibrary/Benchmarks
    public async Task<IActionResult> Benchmarks(string? searchTerm, bool showAllVersions = false)
    {
        // Get benchmarks from the Benchmarks table if they exist
        var benchmarksQuery = _context.Benchmarks.AsQueryable();

        if (!showAllVersions)
        {
            benchmarksQuery = benchmarksQuery.Where(b => b.IsCurrentVersion);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            benchmarksQuery = benchmarksQuery.Where(b =>
                b.BenchmarkId.Contains(searchTerm) ||
                b.Title.Contains(searchTerm) ||
                b.Description!.Contains(searchTerm));
        }

        var benchmarks = await benchmarksQuery
            .OrderBy(b => b.Title)
            .ThenByDescending(b => b.Version)
            .ToListAsync();

        // If no benchmarks in table, fall back to aggregating from STIGLibrary
        if (!benchmarks.Any())
        {
            var stigBenchmarks = await _context.STIGLibrary
                .GroupBy(s => new { s.BenchmarkId, s.Title, s.Version, s.Release, s.BenchmarkDate })
                .Select(g => new Benchmark
                {
                    BenchmarkId = g.Key.BenchmarkId,
                    Title = g.Key.Title,
                    Version = g.Key.Version,
                    Release = g.Key.Release,
                    BenchmarkDate = g.Key.BenchmarkDate,
                    TotalRules = g.Count(),
                    HighSeverityCount = g.Count(s => s.Severity == "high"),
                    MediumSeverityCount = g.Count(s => s.Severity == "medium"),
                    LowSeverityCount = g.Count(s => s.Severity == "low"),
                    ImplementedCount = g.Count(s => s.IsImplemented),
                    NotImplementedCount = g.Count(s => !s.IsImplemented && s.IsApplicable),
                    IsCurrentVersion = true
                })
                .OrderBy(b => b.Title)
                .ToListAsync();

            ViewBag.ShowAllVersions = showAllVersions;
            ViewBag.SearchTerm = searchTerm;
            return View(stigBenchmarks);
        }

        // Update statistics from STIGLibrary
        foreach (var benchmark in benchmarks)
        {
            var stats = await _context.STIGLibrary
                .Where(s => s.BenchmarkId == benchmark.BenchmarkId)
                .GroupBy(s => 1)
                .Select(g => new
                {
                    TotalRules = g.Count(),
                    HighSeverity = g.Count(s => s.Severity == "high"),
                    MediumSeverity = g.Count(s => s.Severity == "medium"),
                    LowSeverity = g.Count(s => s.Severity == "low"),
                    Implemented = g.Count(s => s.IsImplemented),
                    NotImplemented = g.Count(s => !s.IsImplemented && s.IsApplicable)
                })
                .FirstOrDefaultAsync();

            if (stats != null)
            {
                benchmark.TotalRules = stats.TotalRules;
                benchmark.HighSeverityCount = stats.HighSeverity;
                benchmark.MediumSeverityCount = stats.MediumSeverity;
                benchmark.LowSeverityCount = stats.LowSeverity;
                benchmark.ImplementedCount = stats.Implemented;
                benchmark.NotImplementedCount = stats.NotImplemented;
            }
        }

        ViewBag.ShowAllVersions = showAllVersions;
        ViewBag.SearchTerm = searchTerm;
        return View(benchmarks);
    }

    // GET: STIGLibrary/BenchmarkDetails/5
    public async Task<IActionResult> BenchmarkDetails(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var benchmark = await _context.Benchmarks
            .Include(b => b.PreviousVersion)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (benchmark == null)
        {
            return NotFound();
        }

        // Get version history
        var versionHistory = await _context.Benchmarks
            .Where(b => b.BenchmarkId == benchmark.BenchmarkId)
            .OrderByDescending(b => b.Version)
            .ToListAsync();

        ViewBag.VersionHistory = versionHistory;

        // Update statistics
        var stats = await _context.STIGLibrary
            .Where(s => s.BenchmarkId == benchmark.BenchmarkId)
            .GroupBy(s => 1)
            .Select(g => new
            {
                TotalRules = g.Count(),
                HighSeverity = g.Count(s => s.Severity == "high"),
                MediumSeverity = g.Count(s => s.Severity == "medium"),
                LowSeverity = g.Count(s => s.Severity == "low"),
                Implemented = g.Count(s => s.IsImplemented),
                NotImplemented = g.Count(s => !s.IsImplemented && s.IsApplicable)
            })
            .FirstOrDefaultAsync();

        if (stats != null)
        {
            benchmark.TotalRules = stats.TotalRules;
            benchmark.HighSeverityCount = stats.HighSeverity;
            benchmark.MediumSeverityCount = stats.MediumSeverity;
            benchmark.LowSeverityCount = stats.LowSeverity;
            benchmark.ImplementedCount = stats.Implemented;
            benchmark.NotImplementedCount = stats.NotImplemented;
        }

        return View(benchmark);
    }

    // GET: STIGLibrary/CreateBenchmark
    public IActionResult CreateBenchmark()
    {
        return View();
    }

    // POST: STIGLibrary/CreateBenchmark
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBenchmark([Bind("BenchmarkId,Title,Description,Version,Release,BenchmarkDate,StatusDate,Status,Publisher,Source,IsCurrentVersion,PreviousVersionId,VersionNotes")] Benchmark benchmark)
    {
        if (ModelState.IsValid)
        {
            benchmark.CreatedDate = DateTime.UtcNow;
            benchmark.CreatedBy = User.Identity?.Name;

            // If this is marked as current version, unmark others
            if (benchmark.IsCurrentVersion)
            {
                var existing = await _context.Benchmarks
                    .Where(b => b.BenchmarkId == benchmark.BenchmarkId && b.IsCurrentVersion)
                    .ToListAsync();

                foreach (var b in existing)
                {
                    b.IsCurrentVersion = false;
                }
            }

            _context.Add(benchmark);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Benchmark created successfully.";
            return RedirectToAction(nameof(Benchmarks));
        }
        return View(benchmark);
    }

    // GET: STIGLibrary/EditBenchmark/5
    public async Task<IActionResult> EditBenchmark(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var benchmark = await _context.Benchmarks.FindAsync(id);
        if (benchmark == null)
        {
            return NotFound();
        }

        // Get available previous versions for dropdown
        ViewBag.PreviousVersions = await _context.Benchmarks
            .Where(b => b.BenchmarkId == benchmark.BenchmarkId && b.Id != benchmark.Id)
            .OrderByDescending(b => b.Version)
            .ToListAsync();

        return View(benchmark);
    }

    // POST: STIGLibrary/EditBenchmark/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditBenchmark(int id, [Bind("Id,BenchmarkId,Title,Description,Version,Release,BenchmarkDate,StatusDate,Status,Publisher,Source,IsCurrentVersion,PreviousVersionId,VersionNotes")] Benchmark benchmark)
    {
        if (id != benchmark.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                benchmark.LastModifiedDate = DateTime.UtcNow;
                benchmark.ModifiedBy = User.Identity?.Name;

                // If this is marked as current version, unmark others
                if (benchmark.IsCurrentVersion)
                {
                    var existing = await _context.Benchmarks
                        .Where(b => b.BenchmarkId == benchmark.BenchmarkId && b.IsCurrentVersion && b.Id != benchmark.Id)
                        .ToListAsync();

                    foreach (var b in existing)
                    {
                        b.IsCurrentVersion = false;
                    }
                }

                _context.Update(benchmark);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Benchmark updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!BenchmarkExists(benchmark.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(BenchmarkDetails), new { id = benchmark.Id });
        }

        ViewBag.PreviousVersions = await _context.Benchmarks
            .Where(b => b.BenchmarkId == benchmark.BenchmarkId && b.Id != benchmark.Id)
            .OrderByDescending(b => b.Version)
            .ToListAsync();

        return View(benchmark);
    }

    // GET: STIGLibrary/DeleteBenchmarkEntry/5
    public async Task<IActionResult> DeleteBenchmarkEntry(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var benchmark = await _context.Benchmarks
            .FirstOrDefaultAsync(m => m.Id == id);

        if (benchmark == null)
        {
            return NotFound();
        }

        return View(benchmark);
    }

    // POST: STIGLibrary/DeleteBenchmarkEntry/5
    [HttpPost, ActionName("DeleteBenchmarkEntry")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBenchmarkEntryConfirmed(int id)
    {
        var benchmark = await _context.Benchmarks.FindAsync(id);
        if (benchmark != null)
        {
            // Clear any foreign key references to this benchmark before deleting
            var referencingBenchmarks = await _context.Benchmarks
                .Where(b => b.PreviousVersionId == id)
                .ToListAsync();

            foreach (var refBenchmark in referencingBenchmarks)
            {
                refBenchmark.PreviousVersionId = null;
            }

            // If this was the current version, promote the most recent other version
            if (benchmark.IsCurrentVersion)
            {
                var nextCurrent = await _context.Benchmarks
                    .Where(b => b.BenchmarkId == benchmark.BenchmarkId && b.Id != id)
                    .OrderByDescending(b => b.Version)
                    .FirstOrDefaultAsync();

                if (nextCurrent != null)
                {
                    nextCurrent.IsCurrentVersion = true;
                }
            }

            // Also delete corresponding STIGLibrary entries for this benchmark version
            // This prevents the benchmark from "reappearing" via the STIGLibrary fallback
            var stigLibraryEntries = await _context.STIGLibrary
                .Where(s => s.BenchmarkId == benchmark.BenchmarkId && s.Version == benchmark.Version)
                .ToListAsync();

            if (stigLibraryEntries.Any())
            {
                _context.STIGLibrary.RemoveRange(stigLibraryEntries);
                _logger.LogInformation("Deleted {Count} STIGLibrary entries for benchmark {BenchmarkId} v{Version}",
                    stigLibraryEntries.Count, benchmark.BenchmarkId, benchmark.Version);
            }

            _context.Benchmarks.Remove(benchmark);
            await _context.SaveChangesAsync();

            var message = stigLibraryEntries.Any()
                ? $"Benchmark entry and {stigLibraryEntries.Count} STIG rules deleted successfully."
                : "Benchmark entry deleted successfully.";
            TempData["SuccessMessage"] = message;
        }

        return RedirectToAction(nameof(Benchmarks));
    }

    private bool BenchmarkExists(int id)
    {
        return _context.Benchmarks.Any(e => e.Id == id);
    }

    private bool STIGLibraryExists(int id)
    {
        return _context.STIGLibrary.Any(e => e.Id == id);
    }

    private static string BuildSearchableText(STIGLibrary stig)
    {
        var parts = new List<string?>
        {
            stig.VulnId,
            stig.RuleId,
            stig.RuleVersion,
            stig.GroupId,
            stig.SRGTitle,
            stig.RuleTitle,
            stig.VulnDiscussion,
            stig.FixText,
            stig.CheckContent,
            stig.CCIReferences,
            stig.Severity,
            stig.CAT
        };

        return string.Join(" ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    }
}
