namespace Compliance_Tracker.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Represents a configurable warning banner displayed to users
/// </summary>
public class WarningBanner
{
    public int Id { get; set; }

    /// <summary>
    /// Banner title/header text
    /// </summary>
    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Main banner message content (supports HTML)
    /// </summary>
    [Required]
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Banner type determines color scheme: Info, Warning, Critical, Maintenance
    /// </summary>
    [Required]
    [StringLength(50)]
    public string BannerType { get; set; } = "Info";

    /// <summary>
    /// Display order for multiple banners (lower numbers appear first)
    /// </summary>
    public int DisplayOrder { get; set; } = 0;

    /// <summary>
    /// Whether the banner is currently active
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Optional expiration date after which banner auto-deactivates
    /// </summary>
    public DateTime? ExpirationDate { get; set; }

    /// <summary>
    /// Show on all authenticated pages
    /// </summary>
    public bool ShowOnAllPages { get; set; } = true;

    /// <summary>
    /// Show only on splash/login page
    /// </summary>
    public bool ShowOnSplashOnly { get; set; } = false;

    /// <summary>
    /// Whether users can dismiss this banner
    /// </summary>
    public bool IsDismissible { get; set; } = false;

    // Audit fields
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? ModifiedDate { get; set; }
    public string? ModifiedBy { get; set; }

    /// <summary>
    /// Valid banner types
    /// </summary>
    public static readonly string[] ValidBannerTypes = { "Info", "Warning", "Critical", "Maintenance" };

    /// <summary>
    /// Validates the banner configuration
    /// </summary>
    public bool IsValid()
    {
        return !string.IsNullOrWhiteSpace(Title)
            && !string.IsNullOrWhiteSpace(Message)
            && ValidBannerTypes.Contains(BannerType);
    }

    /// <summary>
    /// Checks if banner should be displayed based on expiration
    /// </summary>
    public bool IsExpired => ExpirationDate.HasValue && ExpirationDate.Value < DateTime.UtcNow;

    /// <summary>
    /// Determines if banner should be shown based on active status and expiration
    /// </summary>
    public bool ShouldDisplay => IsActive && !IsExpired;
}
