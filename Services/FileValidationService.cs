using Microsoft.AspNetCore.StaticFiles;

namespace Compliance_Tracker.Services;

/// <summary>
/// File Validation Service - Security validation for file uploads
/// Prevents malicious file uploads and ensures file integrity
/// </summary>
public class FileValidationService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<FileValidationService> _logger;

    // Allowed file extensions (configurable)
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        // Documents
        ".pdf", ".docx", ".doc", ".xlsx", ".xls", ".txt", ".rtf", ".odt", ".ods",
        // Images
        ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".tif", ".tiff", ".svg",
        // Archives
        ".zip", ".7z",
        // Data formats
        ".csv", ".json", ".xml",
        // Logs and configs
        ".log", ".conf", ".config", ".yaml", ".yml",
        // Diagrams
        ".vsdx", ".vsd", ".drawio",
        // Other
        ".msg", ".eml"
    };

    // Dangerous extensions to block
    private static readonly HashSet<string> BlockedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".dll", ".bat", ".cmd", ".sh", ".ps1", ".vbs", ".js", ".jar",
        ".msi", ".scr", ".com", ".pif", ".application", ".gadget", ".msp",
        ".cpl", ".hta", ".inf", ".ins", ".isp", ".jse", ".lib", ".lnk",
        ".mde", ".msc", ".mst", ".paf", ".reg", ".rgs", ".sct", ".shb",
        ".shs", ".url", ".vb", ".vbe", ".wsf", ".wsh", ".wsl"
    };

    public FileValidationService(IConfiguration configuration, ILogger<FileValidationService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Validates file for security concerns
    /// </summary>
    public async Task<ValidationResult> ValidateFileAsync(IFormFile file)
    {
        var result = new ValidationResult();

        // 1. Check if file exists
        if (file == null || file.Length == 0)
        {
            result.AddError("No file was uploaded or file is empty.");
            return result;
        }

        // 2. Validate file size
        var maxFileSizeMB = _configuration.GetValue<int>("EvidenceLocker:MaxFileSizeMB", 100);
        var maxFileSizeBytes = maxFileSizeMB * 1024 * 1024;

        if (file.Length > maxFileSizeBytes)
        {
            result.AddError($"File size exceeds maximum allowed size of {maxFileSizeMB}MB.");
            return result;
        }

        // 3. Validate filename
        var fileName = file.FileName;
        if (string.IsNullOrWhiteSpace(fileName))
        {
            result.AddError("Filename is invalid.");
            return result;
        }

        // 4. Check for path traversal attempts
        if (fileName.Contains("..") || fileName.Contains("/") || fileName.Contains("\\"))
        {
            result.AddError("Filename contains invalid characters.");
            _logger.LogWarning("Path traversal attempt detected: {FileName}", fileName);
            return result;
        }

        // 5. Validate file extension
        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(extension))
        {
            result.AddError("File must have a valid extension.");
            return result;
        }

        // 6. Check against blocked extensions
        if (BlockedExtensions.Contains(extension))
        {
            result.AddError($"File type '{extension}' is not allowed for security reasons.");
            _logger.LogWarning("Blocked file extension upload attempt: {Extension} - {FileName}", extension, fileName);
            return result;
        }

        // 7. Check against allowed extensions
        if (!AllowedExtensions.Contains(extension))
        {
            result.AddError($"File type '{extension}' is not in the allowed file types list.");
            return result;
        }

        // 8. Validate MIME type matches extension
        var mimeType = file.ContentType;
        var expectedMimeType = GetMimeTypeForExtension(extension);

        if (!string.IsNullOrEmpty(expectedMimeType) && !mimeType.Equals(expectedMimeType, StringComparison.OrdinalIgnoreCase))
        {
            // Some browsers may send different MIME types, so log warning but don't fail
            _logger.LogWarning("MIME type mismatch: File {FileName} has extension {Extension} but MIME type {MimeType}",
                fileName, extension, mimeType);
        }

        // 9. Scan file content for magic bytes (basic check)
        try
        {
            using var stream = file.OpenReadStream();
            var buffer = new byte[512];
            await stream.ReadAsync(buffer, 0, buffer.Length);

            // Check for executable signatures
            if (IsExecutable(buffer))
            {
                result.AddError("File appears to be an executable and is not allowed.");
                _logger.LogWarning("Executable file detected: {FileName}", fileName);
                return result;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading file during validation: {FileName}", fileName);
            result.AddError("Unable to validate file content.");
            return result;
        }

        result.IsValid = true;
        return result;
    }

    /// <summary>
    /// Sanitizes filename to prevent security issues
    /// </summary>
    public string SanitizeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return "file";

        // Remove path information
        fileName = Path.GetFileName(fileName);

        // Remove invalid filename characters
        var invalidChars = Path.GetInvalidFileNameChars();
        fileName = string.Join("_", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));

        // Remove any remaining dangerous characters
        fileName = fileName.Replace("..", "").Replace("~", "").Replace("$", "");

        // Limit filename length (keep extension)
        var extension = Path.GetExtension(fileName);
        var nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);

        if (nameWithoutExt.Length > 200)
        {
            nameWithoutExt = nameWithoutExt.Substring(0, 200);
        }

        return nameWithoutExt + extension;
    }

    /// <summary>
    /// Generates a secure unique filename
    /// </summary>
    public string GenerateSecureFileName(string originalFileName)
    {
        var extension = Path.GetExtension(originalFileName);
        var sanitizedName = SanitizeFileName(Path.GetFileNameWithoutExtension(originalFileName));
        var guid = Guid.NewGuid().ToString();

        // Format: {GUID}_{SanitizedOriginalName}{Extension}
        return $"{guid}_{sanitizedName}{extension}";
    }

    /// <summary>
    /// Gets expected MIME type for file extension
    /// </summary>
    private string? GetMimeTypeForExtension(string extension)
    {
        var provider = new FileExtensionContentTypeProvider();
        if (provider.TryGetContentType(extension, out var mimeType))
        {
            return mimeType;
        }
        return null;
    }

    /// <summary>
    /// Checks if file content appears to be executable
    /// </summary>
    private bool IsExecutable(byte[] buffer)
    {
        if (buffer.Length < 2) return false;

        // Check for MZ header (Windows executables)
        if (buffer[0] == 0x4D && buffer[1] == 0x5A) return true;

        // Check for ELF header (Linux executables)
        if (buffer.Length >= 4 && buffer[0] == 0x7F && buffer[1] == 0x45 && buffer[2] == 0x4C && buffer[3] == 0x46) return true;

        // Check for Mach-O header (macOS executables)
        if (buffer.Length >= 4)
        {
            uint magic = BitConverter.ToUInt32(buffer, 0);
            if (magic == 0xFEEDFACE || magic == 0xFEEDFACF || magic == 0xCEFAEDFE || magic == 0xCFFAEDFE)
                return true;
        }

        return false;
    }
}

/// <summary>
/// Validation result class
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; set; } = false;
    public List<string> Errors { get; private set; } = new();

    public void AddError(string error)
    {
        Errors.Add(error);
        IsValid = false;
    }

    public string GetErrorMessage()
    {
        return string.Join("; ", Errors);
    }
}
