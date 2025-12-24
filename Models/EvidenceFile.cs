namespace Compliance_Tracker.Models;

/// <summary>
/// Evidence File - Secure file storage for POA&Ms, STPs, and Documents
/// Supports versioning, soft delete, and comprehensive audit trail
/// </summary>
public class EvidenceFile
{
    public int Id { get; set; }

    // File Identification
    public string OriginalFileName { get; set; } = string.Empty; // User's original filename
    public string StoredFileName { get; set; } = string.Empty; // GUID-based secure filename on disk
    public string FilePath { get; set; } = string.Empty; // Relative path from base directory
    public string Description { get; set; } = string.Empty; // User-provided description

    // File Metadata
    public long FileSize { get; set; } // Bytes
    public string MimeType { get; set; } = string.Empty; // e.g., "application/pdf"
    public string FileExtension { get; set; } = string.Empty; // e.g., ".pdf"
    public string FileHash { get; set; } = string.Empty; // SHA256 hash for integrity verification

    // Categorization
    public string? Category { get; set; } // Optional: Policy, Procedure, Screenshot, Report, etc.
    public string? Tags { get; set; } // Comma-separated tags for search

    // File Status
    public bool IsDeleted { get; set; } = false; // Soft delete flag
    public DateTime? DeletedDate { get; set; }
    public string? DeletedBy { get; set; }
    public string? DeletedReason { get; set; }

    // Audit Trail
    public DateTime UploadedDate { get; set; } = DateTime.UtcNow;
    public string UploadedBy { get; set; } = string.Empty;
    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    public string ModifiedBy { get; set; } = string.Empty;

    // Versioning Support (for Phase 3)
    public int VersionNumber { get; set; } = 1; // Current version of this file
    public int? PreviousVersionId { get; set; } // Link to previous version (if any)
    public virtual EvidenceFile? PreviousVersion { get; set; }
    public string? VersionNotes { get; set; } // Notes about what changed in this version

    // Download Tracking
    public int DownloadCount { get; set; } = 0;
    public DateTime? LastDownloadDate { get; set; }

    // Helper Properties
    public string FileSizeFormatted
    {
        get
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = FileSize;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }

    public string FileIconClass
    {
        get
        {
            return FileExtension.ToLower() switch
            {
                ".pdf" => "file-text",
                ".doc" or ".docx" => "file-text",
                ".xls" or ".xlsx" => "file",
                ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" => "image",
                ".zip" or ".7z" or ".rar" => "archive",
                ".txt" or ".log" => "file-text",
                _ => "file"
            };
        }
    }
}
