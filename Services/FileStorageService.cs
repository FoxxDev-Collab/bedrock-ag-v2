using System.Security.Cryptography;

namespace Compliance_Tracker.Services;

/// <summary>
/// File Storage Service - Manages physical file storage operations
/// Handles upload, download, delete with proper security and organization
/// </summary>
public class FileStorageService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<FileStorageService> _logger;
    private readonly FileValidationService _validationService;

    public FileStorageService(
        IConfiguration configuration,
        ILogger<FileStorageService> logger,
        FileValidationService validationService)
    {
        _configuration = configuration;
        _logger = logger;
        _validationService = validationService;
    }

    /// <summary>
    /// Gets the base storage path from configuration
    /// </summary>
    private string GetBasePath()
    {
        var basePath = _configuration["EvidenceLocker:BasePath"];

        if (string.IsNullOrWhiteSpace(basePath))
        {
            // Default to application directory + EvidenceLocker
            basePath = Path.Combine(Directory.GetCurrentDirectory(), "EvidenceLocker");
        }

        // Ensure directory exists
        if (!Directory.Exists(basePath))
        {
            try
            {
                Directory.CreateDirectory(basePath);
                _logger.LogInformation("Created Evidence Locker base directory: {BasePath}", basePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create Evidence Locker base directory: {BasePath}", basePath);
                throw new InvalidOperationException($"Unable to create Evidence Locker directory: {basePath}", ex);
            }
        }

        return basePath;
    }

    /// <summary>
    /// Validates that a path is within the base storage directory
    /// Prevents path traversal attacks
    /// </summary>
    private bool IsPathWithinBase(string fullPath, string basePath)
    {
        try
        {
            var fullPathResolved = Path.GetFullPath(fullPath);
            var basePathResolved = Path.GetFullPath(basePath);

            // Normalize paths for comparison (handle trailing slashes)
            if (!basePathResolved.EndsWith(Path.DirectorySeparatorChar.ToString()))
            {
                basePathResolved += Path.DirectorySeparatorChar;
            }

            return fullPathResolved.StartsWith(basePathResolved, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error validating path: {Path}", fullPath);
            return false;
        }
    }

    /// <summary>
    /// Generates organized file path based on current date
    /// Example: EvidenceLocker/2025/01/file.pdf
    /// </summary>
    private string GenerateRelativePath(string fileName)
    {
        var now = DateTime.Now;
        var year = now.Year.ToString();
        var month = now.Month.ToString("00");

        return Path.Combine(year, month, fileName);
    }

    /// <summary>
    /// Uploads file to storage and returns file metadata
    /// </summary>
    public async Task<FileUploadResult> UploadFileAsync(IFormFile file, string description, string? category, string uploadedBy)
    {
        var result = new FileUploadResult();

        try
        {
            // Validate file
            var validation = await _validationService.ValidateFileAsync(file);
            if (!validation.IsValid)
            {
                result.Success = false;
                result.ErrorMessage = validation.GetErrorMessage();
                return result;
            }

            // Generate secure filename
            var secureFileName = _validationService.GenerateSecureFileName(file.FileName);
            var relativePath = GenerateRelativePath(secureFileName);
            var basePath = GetBasePath();
            var fullPath = Path.Combine(basePath, relativePath);

            // Security check: Validate that the full path is within base path
            if (!IsPathWithinBase(fullPath, basePath))
            {
                _logger.LogWarning("Path traversal attempt detected during upload: {Path}", relativePath);
                result.Success = false;
                result.ErrorMessage = "Invalid file path detected.";
                return result;
            }

            // Ensure directory exists
            var directory = Path.GetDirectoryName(fullPath);
            if (!Directory.Exists(directory))
            {
                // Additional security check for directory path
                if (!IsPathWithinBase(directory!, basePath))
                {
                    _logger.LogWarning("Path traversal attempt detected in directory creation: {Directory}", directory);
                    result.Success = false;
                    result.ErrorMessage = "Invalid directory path detected.";
                    return result;
                }

                Directory.CreateDirectory(directory!);
            }

            // Calculate file hash before saving
            string fileHash;
            using (var stream = file.OpenReadStream())
            {
                fileHash = await CalculateFileHashAsync(stream);
                stream.Position = 0; // Reset stream for actual save
            }

            // Save file to disk
            using (var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await file.CopyToAsync(fileStream);
            }

            _logger.LogInformation("File uploaded successfully: {FileName} by {User}", secureFileName, uploadedBy);

            // Populate result
            result.Success = true;
            result.OriginalFileName = file.FileName;
            result.StoredFileName = secureFileName;
            result.RelativePath = relativePath;
            result.FileSize = file.Length;
            result.MimeType = file.ContentType;
            result.FileExtension = Path.GetExtension(file.FileName);
            result.FileHash = fileHash;
            result.Description = description;
            result.Category = category;

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading file: {FileName}", file?.FileName);
            result.Success = false;
            result.ErrorMessage = "An error occurred while uploading the file. Please try again.";
            return result;
        }
    }

    /// <summary>
    /// Gets file stream for download
    /// </summary>
    public Task<FileStream?> GetFileStreamAsync(string relativePath)
    {
        try
        {
            var basePath = GetBasePath();
            var fullPath = Path.Combine(basePath, relativePath);

            // Security check: ensure file is within base path
            if (!IsPathWithinBase(fullPath, basePath))
            {
                _logger.LogWarning("Path traversal attempt detected: {Path}", relativePath);
                return Task.FromResult<FileStream?>(null);
            }

            if (!File.Exists(fullPath))
            {
                _logger.LogWarning("File not found: {Path}", fullPath);
                return Task.FromResult<FileStream?>(null);
            }

            return Task.FromResult<FileStream?>(new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving file: {Path}", relativePath);
            return Task.FromResult<FileStream?>(null);
        }
    }

    /// <summary>
    /// Deletes file from storage (hard delete)
    /// </summary>
    public async Task<bool> DeleteFileAsync(string relativePath, string deletedBy)
    {
        try
        {
            var basePath = GetBasePath();
            var fullPath = Path.Combine(basePath, relativePath);

            // Security check: ensure file is within base path
            if (!IsPathWithinBase(fullPath, basePath))
            {
                _logger.LogWarning("Path traversal attempt detected during delete: {Path}", relativePath);
                return false;
            }

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                _logger.LogInformation("File deleted: {Path} by {User}", relativePath, deletedBy);

                // Clean up empty directories
                await CleanupEmptyDirectoriesAsync(Path.GetDirectoryName(fullPath)!);

                return true;
            }
            else
            {
                _logger.LogWarning("File not found for deletion: {Path}", fullPath);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file: {Path}", relativePath);
            return false;
        }
    }

    /// <summary>
    /// Checks if file exists on disk
    /// </summary>
    public bool FileExists(string relativePath)
    {
        try
        {
            var basePath = GetBasePath();
            var fullPath = Path.Combine(basePath, relativePath);

            // Security check
            if (!IsPathWithinBase(fullPath, basePath))
            {
                return false;
            }

            return File.Exists(fullPath);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Calculates SHA256 hash of file content
    /// </summary>
    private async Task<string> CalculateFileHashAsync(Stream stream)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = await sha256.ComputeHashAsync(stream);
        return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
    }

    /// <summary>
    /// Cleans up empty directories after file deletion
    /// </summary>
    private async Task CleanupEmptyDirectoriesAsync(string directory)
    {
        try
        {
            var basePath = GetBasePath();

            // Don't delete base path
            if (directory.Equals(basePath, StringComparison.OrdinalIgnoreCase))
                return;

            // Security check: Don't delete if not under base path
            if (!IsPathWithinBase(directory, basePath))
            {
                _logger.LogWarning("Attempted to cleanup directory outside base path: {Directory}", directory);
                return;
            }

            // Only delete if empty
            if (Directory.Exists(directory) && !Directory.EnumerateFileSystemEntries(directory).Any())
            {
                Directory.Delete(directory);
                _logger.LogInformation("Cleaned up empty directory: {Directory}", directory);

                // Recursively clean parent directory
                var parentDirectory = Path.GetDirectoryName(directory);
                if (!string.IsNullOrEmpty(parentDirectory))
                {
                    await CleanupEmptyDirectoriesAsync(parentDirectory);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error cleaning up directory: {Directory}", directory);
        }
    }

    /// <summary>
    /// Gets total storage usage in bytes
    /// </summary>
    public long GetTotalStorageUsage()
    {
        try
        {
            var basePath = GetBasePath();
            var directoryInfo = new DirectoryInfo(basePath);

            return directoryInfo.EnumerateFiles("*", SearchOption.AllDirectories)
                .Sum(file => file.Length);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating storage usage");
            return 0;
        }
    }
}

/// <summary>
/// Result of file upload operation
/// </summary>
public class FileUploadResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string RelativePath { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string MimeType { get; set; } = string.Empty;
    public string FileExtension { get; set; } = string.Empty;
    public string FileHash { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Category { get; set; }
}
