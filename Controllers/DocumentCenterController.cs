using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using Compliance_Tracker.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class DocumentCenterController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly FileStorageService _storageService;
    private readonly FileValidationService _validationService;
    private readonly ILogger<DocumentCenterController> _logger;

    public DocumentCenterController(
        ApplicationDbContext context,
        FileStorageService storageService,
        FileValidationService validationService,
        ILogger<DocumentCenterController> logger)
    {
        _context = context;
        _storageService = storageService;
        _validationService = validationService;
        _logger = logger;
    }

    // GET: DocumentCenter
    public async Task<IActionResult> Index(string? searchTerm, string? documentType, string? status, int? folderId)
    {
        var query = _context.Documents
            .Include(d => d.EvidenceFile)
            .Include(d => d.Folder)
            .Where(d => d.EvidenceFile != null && !d.EvidenceFile.IsDeleted)
            .AsQueryable();

        // Apply filters
        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(d =>
                d.DocumentTitle.Contains(searchTerm) ||
                (d.Summary != null && d.Summary.Contains(searchTerm)) ||
                (d.Keywords != null && d.Keywords.Contains(searchTerm)));
        }

        if (!string.IsNullOrEmpty(documentType))
        {
            query = query.Where(d => d.DocumentType == documentType);
        }

        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(d => d.Status == status);
        }

        if (folderId.HasValue)
        {
            query = query.Where(d => d.FolderId == folderId.Value);
        }

        var documents = await query
            .OrderByDescending(d => d.ModifiedDate)
            .ToListAsync();

        // Get folders for sidebar
        var folders = await _context.DocumentFolders
            .OrderBy(f => f.FolderPath)
            .ThenBy(f => f.SortOrder)
            .ToListAsync();

        // Get document types for filter
        var documentTypes = await _context.Documents
            .Where(d => d.EvidenceFile != null && !d.EvidenceFile.IsDeleted)
            .Select(d => d.DocumentType)
            .Distinct()
            .OrderBy(t => t)
            .ToListAsync();

        // Calculate statistics
        var stats = new
        {
            TotalDocuments = await _context.Documents.CountAsync(d => d.EvidenceFile != null && !d.EvidenceFile.IsDeleted),
            DraftCount = await _context.Documents.CountAsync(d => d.Status == "Draft"),
            PublishedCount = await _context.Documents.CountAsync(d => d.Status == "Published"),
            UnderReviewCount = await _context.Documents.CountAsync(d => d.Status == "Under Review")
        };

        ViewData["SearchTerm"] = searchTerm;
        ViewData["SelectedDocumentType"] = documentType;
        ViewData["SelectedStatus"] = status;
        ViewData["SelectedFolderId"] = folderId;
        ViewData["Folders"] = folders;
        ViewData["DocumentTypes"] = documentTypes;
        ViewData["Stats"] = stats;

        return View(documents);
    }

    // POST: DocumentCenter/CreateDocument - Upload a new document
    // Only Admin, ISSM, ISSO can create documents (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.EvidenceManagementRoles)]
    public async Task<IActionResult> CreateDocument(
        IFormFile file,
        string documentTitle,
        string documentType,
        string? summary,
        string? keywords,
        int? folderId,
        bool requiresApproval)
    {
        if (file == null || file.Length == 0)
        {
            return Json(new { success = false, message = "No file was uploaded." });
        }

        try
        {
            var username = User.Identity?.Name ?? "Unknown";

            // Upload file using storage service
            var uploadResult = await _storageService.UploadFileAsync(
                file,
                $"Document: {documentTitle}",
                documentType,
                username);

            if (!uploadResult.Success)
            {
                return Json(new { success = false, message = uploadResult.ErrorMessage });
            }

            // Create EvidenceFile record
            var evidenceFile = new EvidenceFile
            {
                OriginalFileName = uploadResult.OriginalFileName,
                StoredFileName = uploadResult.StoredFileName,
                FilePath = uploadResult.RelativePath,
                Description = $"Document: {documentTitle}",
                FileSize = uploadResult.FileSize,
                MimeType = uploadResult.MimeType,
                FileExtension = uploadResult.FileExtension,
                FileHash = uploadResult.FileHash,
                Category = documentType,
                Tags = keywords,
                UploadedBy = username,
                UploadedDate = DateTime.UtcNow,
                ModifiedBy = username,
                ModifiedDate = DateTime.UtcNow
            };

            _context.EvidenceFiles.Add(evidenceFile);
            await _context.SaveChangesAsync();

            // Create Document record
            var document = new Document
            {
                EvidenceFileId = evidenceFile.Id,
                FolderId = folderId,
                DocumentTitle = documentTitle,
                DocumentType = documentType,
                Summary = summary,
                Keywords = keywords,
                Status = requiresApproval ? "Draft" : "Published",
                RequiresApproval = requiresApproval,
                PublishDate = requiresApproval ? null : DateTime.UtcNow,
                CreatedBy = username,
                CreatedDate = DateTime.UtcNow,
                ModifiedBy = username,
                ModifiedDate = DateTime.UtcNow
            };

            _context.Documents.Add(document);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Document created: {Title} (ID: {Id}) by {User}",
                document.DocumentTitle, document.Id, username);

            return Json(new
            {
                success = true,
                message = "Document created successfully",
                documentId = document.Id
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating document: {Title}", documentTitle);
            return Json(new { success = false, message = "An error occurred while creating the document." });
        }
    }

    // GET: DocumentCenter/Details/{id}
    public async Task<IActionResult> Details(int id)
    {
        var document = await _context.Documents
            .Include(d => d.EvidenceFile)
            .Include(d => d.Folder)
            .Include(d => d.Reviews)
            .Include(d => d.Comments.Where(c => c.ParentCommentId == null))
                .ThenInclude(c => c.Replies)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (document == null || document.EvidenceFile == null || document.EvidenceFile.IsDeleted)
        {
            return NotFound();
        }

        return View(document);
    }

    // POST: DocumentCenter/CheckOut - Check out a document for editing
    // Only Admin, ISSM, ISSO can check out documents (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.EvidenceManagementRoles)]
    public async Task<IActionResult> CheckOut(int id, string? notes)
    {
        try
        {
            var document = await _context.Documents.FindAsync(id);

            if (document == null)
            {
                return Json(new { success = false, message = "Document not found." });
            }

            if (document.IsCheckedOut)
            {
                return Json(new
                {
                    success = false,
                    message = $"Document is already checked out by {document.CheckedOutBy}."
                });
            }

            var username = User.Identity?.Name ?? "Unknown";

            document.IsCheckedOut = true;
            document.CheckedOutBy = username;
            document.CheckedOutDate = DateTime.UtcNow;
            document.CheckOutNotes = notes;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Document checked out: {Title} (ID: {Id}) by {User}",
                document.DocumentTitle, document.Id, username);

            return Json(new { success = true, message = "Document checked out successfully." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking out document ID: {Id}", id);
            return Json(new { success = false, message = "An error occurred while checking out the document." });
        }
    }

    // POST: DocumentCenter/CheckIn - Check in a document after editing
    // Only Admin, ISSM, ISSO can check in documents (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.EvidenceManagementRoles)]
    public async Task<IActionResult> CheckIn(int id)
    {
        try
        {
            var document = await _context.Documents.FindAsync(id);

            if (document == null)
            {
                return Json(new { success = false, message = "Document not found." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            if (document.IsCheckedOut && document.CheckedOutBy != username)
            {
                return Json(new
                {
                    success = false,
                    message = "Only the user who checked out the document can check it back in."
                });
            }

            document.IsCheckedOut = false;
            document.CheckedOutBy = null;
            document.CheckedOutDate = null;
            document.CheckOutNotes = null;
            document.ModifiedBy = username;
            document.ModifiedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Document checked in: {Title} (ID: {Id}) by {User}",
                document.DocumentTitle, document.Id, username);

            return Json(new { success = true, message = "Document checked in successfully." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking in document ID: {Id}", id);
            return Json(new { success = false, message = "An error occurred while checking in the document." });
        }
    }

    // POST: DocumentCenter/AddComment - Add a comment to a document
    // Only Admin, ISSM, ISSO can add comments (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.EvidenceManagementRoles)]
    public async Task<IActionResult> AddComment(int documentId, string commentText, string commentType, int? parentCommentId)
    {
        try
        {
            var document = await _context.Documents.FindAsync(documentId);

            if (document == null)
            {
                return Json(new { success = false, message = "Document not found." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            var comment = new DocumentComment
            {
                DocumentId = documentId,
                CommentText = commentText,
                CommentType = commentType,
                ParentCommentId = parentCommentId,
                CreatedBy = username,
                CreatedDate = DateTime.UtcNow,
                ModifiedBy = username,
                ModifiedDate = DateTime.UtcNow
            };

            _context.DocumentComments.Add(comment);
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = "Comment added successfully.",
                commentId = comment.Id
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding comment to document ID: {DocumentId}", documentId);
            return Json(new { success = false, message = "An error occurred while adding the comment." });
        }
    }

    // POST: DocumentCenter/ConductReview - Conduct a review on a document
    // Only Admin, ISSM, ISSO can conduct reviews (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.EvidenceManagementRoles)]
    public async Task<IActionResult> ConductReview(
        int documentId,
        string reviewStatus,
        string outcome,
        string? reviewNotes,
        string? recommendedActions,
        DateTime? nextReviewDate)
    {
        try
        {
            var document = await _context.Documents.FindAsync(documentId);

            if (document == null)
            {
                return Json(new { success = false, message = "Document not found." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            // Create review record
            var review = new DocumentReview
            {
                DocumentId = documentId,
                ReviewDate = DateTime.UtcNow,
                ReviewedBy = username,
                ReviewStatus = reviewStatus,
                ReviewNotes = reviewNotes,
                Outcome = outcome,
                NextReviewDate = nextReviewDate,
                RecommendedActions = recommendedActions,
                CreatedDate = DateTime.UtcNow
            };

            _context.DocumentReviews.Add(review);

            // Update document review date if provided
            if (nextReviewDate.HasValue)
            {
                document.ReviewDate = nextReviewDate.Value;
            }

            // Update document status based on review outcome
            if (outcome?.Contains("Approved") == true)
            {
                document.Status = "Approved";
            }
            else if (outcome == "Needs Revision")
            {
                document.Status = "Under Review";
            }
            else if (outcome == "Obsolete")
            {
                document.Status = "Archived";
            }

            document.ModifiedBy = username;
            document.ModifiedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Review conducted for document: {Title} (ID: {Id}) by {User}",
                document.DocumentTitle, document.Id, username);

            return Json(new
            {
                success = true,
                message = "Review submitted successfully.",
                reviewId = review.Id
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error conducting review for document ID: {DocumentId}", documentId);
            return Json(new { success = false, message = "An error occurred while submitting the review." });
        }
    }

    // POST: DocumentCenter/UploadNewVersion - Upload a new version of a document
    // Only Admin, ISSM, ISSO can upload new versions (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.EvidenceManagementRoles)]
    public async Task<IActionResult> UploadNewVersion(
        int documentId,
        IFormFile file,
        string versionNotes)
    {
        if (file == null || file.Length == 0)
        {
            return Json(new { success = false, message = "No file was uploaded." });
        }

        try
        {
            var document = await _context.Documents
                .Include(d => d.EvidenceFile)
                .FirstOrDefaultAsync(d => d.Id == documentId);

            if (document == null)
            {
                return Json(new { success = false, message = "Document not found." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            // Verify document is checked out to current user
            if (!document.IsCheckedOut || document.CheckedOutBy != username)
            {
                return Json(new
                {
                    success = false,
                    message = "Document must be checked out to you to upload a new version."
                });
            }

            // Upload new version using storage service
            var uploadResult = await _storageService.UploadFileAsync(
                file,
                $"Document: {document.DocumentTitle}",
                document.DocumentType,
                username);

            if (!uploadResult.Success)
            {
                return Json(new { success = false, message = uploadResult.ErrorMessage });
            }

            // Get current version number
            var currentVersion = document.EvidenceFile?.VersionNumber ?? 1;
            var newVersion = currentVersion + 1;

            // Create new EvidenceFile record for the new version
            var evidenceFile = new EvidenceFile
            {
                OriginalFileName = uploadResult.OriginalFileName,
                StoredFileName = uploadResult.StoredFileName,
                FilePath = uploadResult.RelativePath,
                Description = $"Document: {document.DocumentTitle} - {versionNotes}",
                FileSize = uploadResult.FileSize,
                MimeType = uploadResult.MimeType,
                FileExtension = uploadResult.FileExtension,
                FileHash = uploadResult.FileHash,
                Category = document.DocumentType,
                Tags = document.Keywords,
                VersionNumber = newVersion,
                VersionNotes = versionNotes,
                PreviousVersionId = document.EvidenceFileId,
                UploadedBy = username,
                UploadedDate = DateTime.UtcNow,
                ModifiedBy = username,
                ModifiedDate = DateTime.UtcNow
            };

            _context.EvidenceFiles.Add(evidenceFile);
            await _context.SaveChangesAsync();

            // Update document to point to new version
            document.EvidenceFileId = evidenceFile.Id;
            document.ModifiedBy = username;
            document.ModifiedDate = DateTime.UtcNow;

            // Automatically check in the document after uploading new version
            document.IsCheckedOut = false;
            document.CheckedOutBy = null;
            document.CheckedOutDate = null;
            document.CheckOutNotes = null;

            await _context.SaveChangesAsync();

            _logger.LogInformation("New version uploaded for document: {Title} (ID: {Id}) - Version {Version} by {User}",
                document.DocumentTitle, document.Id, newVersion, username);

            return Json(new
            {
                success = true,
                message = $"Version {newVersion} uploaded successfully. Document has been checked in.",
                versionNumber = newVersion
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading new version for document ID: {DocumentId}", documentId);
            return Json(new { success = false, message = "An error occurred while uploading the new version." });
        }
    }

    // POST: DocumentCenter/CreateFolder - Create a new folder
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Constants.Roles.Admin)]
    public async Task<IActionResult> CreateFolder(string folderName, string? folderPath, string? description)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(folderName))
            {
                return Json(new { success = false, message = "Folder name is required." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            // Get the highest sort order for the folder path
            var maxSortOrder = await _context.DocumentFolders
                .Where(f => f.FolderPath == folderPath)
                .MaxAsync(f => (int?)f.SortOrder) ?? 0;

            var folder = new DocumentFolder
            {
                FolderName = folderName,
                FolderPath = folderPath ?? "/",
                Description = description,
                SortOrder = maxSortOrder + 1,
                CreatedBy = username,
                CreatedDate = DateTime.UtcNow
            };

            _context.DocumentFolders.Add(folder);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Folder created: {Name} (ID: {Id}) by {User}",
                folder.FolderName, folder.Id, username);

            return Json(new
            {
                success = true,
                message = "Folder created successfully.",
                folderId = folder.Id
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating folder: {Name}", folderName);
            return Json(new { success = false, message = "An error occurred while creating the folder." });
        }
    }
}
