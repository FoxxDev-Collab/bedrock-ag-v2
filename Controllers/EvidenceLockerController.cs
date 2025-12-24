using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using Compliance_Tracker.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class EvidenceLockerController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly FileStorageService _storageService;
    private readonly FileValidationService _validationService;
    private readonly ILogger<EvidenceLockerController> _logger;

    public EvidenceLockerController(
        ApplicationDbContext context,
        FileStorageService storageService,
        FileValidationService validationService,
        ILogger<EvidenceLockerController> logger)
    {
        _context = context;
        _storageService = storageService;
        _validationService = validationService;
        _logger = logger;
    }

    // GET: EvidenceLocker - Artifact Explorer
    public async Task<IActionResult> Index(string? searchTerm, string? category, int page = 1, int pageSize = 20)
    {
        var query = _context.EvidenceFiles
            .Where(e => !e.IsDeleted)
            .AsQueryable();

        // Apply filters
        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(e =>
                e.OriginalFileName.Contains(searchTerm) ||
                e.Description.Contains(searchTerm) ||
                (e.Tags != null && e.Tags.Contains(searchTerm)));
        }

        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(e => e.Category == category);
        }

        // Get total count for pagination
        var totalCount = await query.CountAsync();

        // Get files for current page
        var files = await query
            .OrderByDescending(e => e.UploadedDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Get categories for filter
        var categories = await _context.EvidenceFiles
            .Where(e => !e.IsDeleted && e.Category != null)
            .Select(e => e.Category)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();

        // Calculate statistics
        var totalFiles = await _context.EvidenceFiles.Where(e => !e.IsDeleted).CountAsync();
        var totalSize = await _context.EvidenceFiles.Where(e => !e.IsDeleted).SumAsync(e => e.FileSize);

        ViewData["SearchTerm"] = searchTerm;
        ViewData["SelectedCategory"] = category;
        ViewData["Categories"] = categories;
        ViewData["TotalFiles"] = totalFiles;
        ViewData["TotalSize"] = FormatFileSize(totalSize);
        ViewData["CurrentPage"] = page;
        ViewData["TotalPages"] = (int)Math.Ceiling((double)totalCount / pageSize);
        ViewData["TotalCount"] = totalCount;

        return View(files);
    }

    // GET: EvidenceLocker/Documents - Document Center (Phase 4)
    public IActionResult Documents()
    {
        return RedirectToAction("Index", "DocumentCenter");
    }

    // POST: EvidenceLocker/Upload
    // Only Admin, ISSM, ISSO can upload evidence (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.EvidenceManagementRoles)]
    public async Task<IActionResult> Upload(IFormFile file, string description, string? category, string? tags)
    {
        if (file == null || file.Length == 0)
        {
            return Json(new { success = false, message = "No file was uploaded." });
        }

        try
        {
            var username = User.Identity?.Name ?? "Unknown";

            // Upload file using storage service
            var uploadResult = await _storageService.UploadFileAsync(file, description, category, username);

            if (!uploadResult.Success)
            {
                return Json(new { success = false, message = uploadResult.ErrorMessage });
            }

            // Create database record
            var evidenceFile = new EvidenceFile
            {
                OriginalFileName = uploadResult.OriginalFileName,
                StoredFileName = uploadResult.StoredFileName,
                FilePath = uploadResult.RelativePath,
                Description = description,
                FileSize = uploadResult.FileSize,
                MimeType = uploadResult.MimeType,
                FileExtension = uploadResult.FileExtension,
                FileHash = uploadResult.FileHash,
                Category = category,
                Tags = tags,
                UploadedBy = username,
                UploadedDate = DateTime.UtcNow,
                ModifiedBy = username,
                ModifiedDate = DateTime.UtcNow
            };

            _context.EvidenceFiles.Add(evidenceFile);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Evidence file uploaded: {FileName} (ID: {FileId}) by {User}",
                evidenceFile.OriginalFileName, evidenceFile.Id, username);

            return Json(new
            {
                success = true,
                message = "File uploaded successfully",
                fileId = evidenceFile.Id,
                fileName = evidenceFile.OriginalFileName
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading file: {FileName}", file.FileName);
            return Json(new { success = false, message = "An error occurred while uploading the file." });
        }
    }

    // GET: EvidenceLocker/Download/{id}
    public async Task<IActionResult> Download(int id)
    {
        var evidenceFile = await _context.EvidenceFiles.FindAsync(id);

        if (evidenceFile == null || evidenceFile.IsDeleted)
        {
            return NotFound();
        }

        // Check if file exists on disk
        if (!_storageService.FileExists(evidenceFile.FilePath))
        {
            _logger.LogWarning("File not found on disk: {FilePath} (ID: {FileId})", evidenceFile.FilePath, id);
            TempData["ErrorMessage"] = "File not found on disk. It may have been deleted.";
            return RedirectToAction(nameof(Index));
        }

        // Get file stream
        var fileStream = await _storageService.GetFileStreamAsync(evidenceFile.FilePath);

        if (fileStream == null)
        {
            return NotFound();
        }

        // Update download tracking
        evidenceFile.DownloadCount++;
        evidenceFile.LastDownloadDate = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Evidence file downloaded: {FileName} (ID: {FileId}) by {User}",
            evidenceFile.OriginalFileName, evidenceFile.Id, User.Identity?.Name);

        return File(fileStream, evidenceFile.MimeType, evidenceFile.OriginalFileName);
    }

    // GET: EvidenceLocker/Preview - Preview file inline (for PDFs and images)
    public async Task<IActionResult> Preview(int id)
    {
        var evidenceFile = await _context.EvidenceFiles.FindAsync(id);

        if (evidenceFile == null || evidenceFile.IsDeleted)
        {
            return NotFound();
        }

        // Check if file exists on disk
        if (!_storageService.FileExists(evidenceFile.FilePath))
        {
            _logger.LogWarning("File not found on disk for preview: {FilePath} (ID: {FileId})", evidenceFile.FilePath, id);
            return NotFound();
        }

        // Get file stream
        var fileStream = await _storageService.GetFileStreamAsync(evidenceFile.FilePath);

        if (fileStream == null)
        {
            return NotFound();
        }

        _logger.LogInformation("Evidence file previewed: {FileName} (ID: {FileId}) by {User}",
            evidenceFile.OriginalFileName, evidenceFile.Id, User.Identity?.Name);

        // Return file inline (not as attachment) so it can be previewed in browser
        return File(fileStream, evidenceFile.MimeType);
    }

    // POST: EvidenceLocker/Delete/{id}
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? reason)
    {
        var evidenceFile = await _context.EvidenceFiles.FindAsync(id);

        if (evidenceFile == null)
        {
            return Json(new { success = false, message = "File not found." });
        }

        try
        {
            var username = User.Identity?.Name ?? "Unknown";

            // Hard delete from disk
            var deleteSuccess = await _storageService.DeleteFileAsync(evidenceFile.FilePath, username);

            // Soft delete in database (keep record)
            evidenceFile.IsDeleted = true;
            evidenceFile.DeletedDate = DateTime.UtcNow;
            evidenceFile.DeletedBy = username;
            evidenceFile.DeletedReason = reason ?? "Deleted by administrator";

            await _context.SaveChangesAsync();

            _logger.LogInformation("Evidence file deleted: {FileName} (ID: {FileId}) by {User}. Disk deletion: {DiskDeleted}",
                evidenceFile.OriginalFileName, evidenceFile.Id, username, deleteSuccess);

            return Json(new { success = true, message = "File deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file: {FileName} (ID: {FileId})", evidenceFile.OriginalFileName, id);
            return Json(new { success = false, message = "An error occurred while deleting the file." });
        }
    }

    // GET: EvidenceLocker/Details/{id}
    public async Task<IActionResult> Details(int id)
    {
        var evidenceFile = await _context.EvidenceFiles
            .FirstOrDefaultAsync(e => e.Id == id);

        if (evidenceFile == null)
        {
            return NotFound();
        }

        return PartialView("_DetailsModal", evidenceFile);
    }

    // GET: EvidenceLocker/GetFileList - API endpoint for linking evidence
    [HttpGet]
    public async Task<IActionResult> GetFileList(string? searchTerm)
    {
        var query = _context.EvidenceFiles
            .Where(e => !e.IsDeleted)
            .AsQueryable();

        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(e =>
                e.OriginalFileName.Contains(searchTerm) ||
                e.Description.Contains(searchTerm));
        }

        var files = await query
            .OrderByDescending(e => e.UploadedDate)
            .Take(50)
            .Select(e => new
            {
                e.Id,
                e.OriginalFileName,
                e.Description,
                e.FileExtension,
                e.FileSizeFormatted,
                UploadedDate = e.UploadedDate.ToString("yyyy-MM-dd"),
                e.Category
            })
            .ToListAsync();

        return Json(files);
    }

    // POST: EvidenceLocker/UploadNewVersion - Upload a new version of an existing file
    // Only Admin, ISSM, ISSO can upload new versions (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.EvidenceManagementRoles)]
    public async Task<IActionResult> UploadNewVersion(int fileId, IFormFile file, string? versionNotes)
    {
        if (file == null || file.Length == 0)
        {
            return Json(new { success = false, message = "No file was uploaded." });
        }

        try
        {
            // Get the current version
            var currentVersion = await _context.EvidenceFiles
                .FirstOrDefaultAsync(e => e.Id == fileId && !e.IsDeleted);

            if (currentVersion == null)
            {
                return Json(new { success = false, message = "Original file not found." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            // Upload new file using storage service
            var uploadResult = await _storageService.UploadFileAsync(
                file,
                versionNotes ?? $"Version {currentVersion.VersionNumber + 1} of {currentVersion.OriginalFileName}",
                currentVersion.Category,
                username);

            if (!uploadResult.Success)
            {
                return Json(new { success = false, message = uploadResult.ErrorMessage });
            }

            // Create new version record
            var newVersion = new EvidenceFile
            {
                OriginalFileName = currentVersion.OriginalFileName, // Keep same name
                StoredFileName = uploadResult.StoredFileName,
                FilePath = uploadResult.RelativePath,
                Description = versionNotes ?? $"Version {currentVersion.VersionNumber + 1}",
                FileSize = uploadResult.FileSize,
                MimeType = uploadResult.MimeType,
                FileExtension = uploadResult.FileExtension,
                FileHash = uploadResult.FileHash,
                Category = currentVersion.Category, // Inherit category
                Tags = currentVersion.Tags, // Inherit tags
                VersionNumber = currentVersion.VersionNumber + 1,
                PreviousVersionId = currentVersion.Id,
                UploadedBy = username,
                UploadedDate = DateTime.UtcNow,
                ModifiedBy = username,
                ModifiedDate = DateTime.UtcNow
            };

            _context.EvidenceFiles.Add(newVersion);
            await _context.SaveChangesAsync();

            _logger.LogInformation("New version uploaded: {FileName} v{Version} (ID: {FileId}) by {User}",
                newVersion.OriginalFileName, newVersion.VersionNumber, newVersion.Id, username);

            return Json(new
            {
                success = true,
                message = $"Version {newVersion.VersionNumber} uploaded successfully",
                fileId = newVersion.Id,
                versionNumber = newVersion.VersionNumber
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading new version for file ID: {FileId}", fileId);
            return Json(new { success = false, message = "An error occurred while uploading the new version." });
        }
    }

    // GET: EvidenceLocker/GetVersionHistory/{id} - Get all versions of a file
    [HttpGet]
    public async Task<IActionResult> GetVersionHistory(int id)
    {
        try
        {
            // Start with the given file
            var currentFile = await _context.EvidenceFiles
                .FirstOrDefaultAsync(e => e.Id == id);

            if (currentFile == null)
            {
                return Json(new { success = false, message = "File not found." });
            }

            var versions = new List<object>();

            // Walk backwards through version history
            int? currentVersionId = id;
            while (currentVersionId.HasValue && currentVersionId.Value > 0)
            {
                var version = await _context.EvidenceFiles
                    .FirstOrDefaultAsync(e => e.Id == currentVersionId.Value);

                if (version == null) break;

                versions.Add(new
                {
                    version.Id,
                    version.VersionNumber,
                    version.Description,
                    version.FileSizeFormatted,
                    version.FileHash,
                    UploadedDate = version.UploadedDate.ToString("yyyy-MM-dd HH:mm"),
                    version.UploadedBy,
                    version.DownloadCount,
                    IsCurrent = version.Id == id,
                    version.IsDeleted
                });

                currentVersionId = version.PreviousVersionId;
            }

            // Also check if this file has newer versions (walk forward)
            var newerVersions = await _context.EvidenceFiles
                .Where(e => e.PreviousVersionId == id)
                .ToListAsync();

            foreach (var newer in newerVersions)
            {
                // Recursively get all newer versions
                var newerChain = await GetNewerVersionsRecursive(newer.Id);
                foreach (var v in newerChain)
                {
                    versions.Add(new
                    {
                        v.Id,
                        v.VersionNumber,
                        v.Description,
                        v.FileSizeFormatted,
                        v.FileHash,
                        UploadedDate = v.UploadedDate.ToString("yyyy-MM-dd HH:mm"),
                        v.UploadedBy,
                        v.DownloadCount,
                        IsCurrent = false,
                        v.IsDeleted
                    });
                }
            }

            // Sort by version number descending
            versions = versions.OrderByDescending(v => ((dynamic)v).VersionNumber).ToList();

            return Json(new { success = true, versions });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting version history for file ID: {FileId}", id);
            return Json(new { success = false, message = "An error occurred while retrieving version history." });
        }
    }

    // Helper method to recursively get newer versions
    private async Task<List<EvidenceFile>> GetNewerVersionsRecursive(int fileId)
    {
        var result = new List<EvidenceFile>();
        var file = await _context.EvidenceFiles.FindAsync(fileId);

        if (file != null)
        {
            result.Add(file);

            var newerVersions = await _context.EvidenceFiles
                .Where(e => e.PreviousVersionId == fileId)
                .ToListAsync();

            foreach (var newer in newerVersions)
            {
                result.AddRange(await GetNewerVersionsRecursive(newer.Id));
            }
        }

        return result;
    }

    // GET: EvidenceLocker/GetLatestVersion/{id} - Get the latest version of a file
    [HttpGet]
    public async Task<IActionResult> GetLatestVersion(int id)
    {
        try
        {
            var latestVersion = await FindLatestVersionAsync(id);

            if (latestVersion == null)
            {
                return Json(new { success = false, message = "File not found." });
            }

            return Json(new
            {
                success = true,
                fileId = latestVersion.Id,
                versionNumber = latestVersion.VersionNumber,
                fileName = latestVersion.OriginalFileName
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting latest version for file ID: {FileId}", id);
            return Json(new { success = false, message = "An error occurred." });
        }
    }

    // Helper method to find the latest version in a version chain
    private async Task<EvidenceFile?> FindLatestVersionAsync(int fileId)
    {
        var file = await _context.EvidenceFiles.FindAsync(fileId);
        if (file == null) return null;

        // Check if there are newer versions
        var newerVersion = await _context.EvidenceFiles
            .FirstOrDefaultAsync(e => e.PreviousVersionId == fileId && !e.IsDeleted);

        if (newerVersion != null)
        {
            // Recursively find the latest
            return await FindLatestVersionAsync(newerVersion.Id);
        }

        return file; // This is the latest version
    }

    private string FormatFileSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }
}
