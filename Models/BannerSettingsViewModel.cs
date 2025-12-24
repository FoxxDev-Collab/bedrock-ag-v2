namespace Compliance_Tracker.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// View model for banner administration page
/// </summary>
public class BannerSettingsViewModel
{
    /// <summary>
    /// Current system classification level
    /// </summary>
    public DataClassificationLevel ClassificationLevel { get; set; } = DataClassificationLevel.CUI;

    /// <summary>
    /// Where classification banners are displayed
    /// </summary>
    public ClassificationBannerDisplayMode DisplayMode { get; set; } = ClassificationBannerDisplayMode.Both;

    /// <summary>
    /// Whether classification banner is enabled
    /// </summary>
    public bool ShowClassificationBanner { get; set; } = true;

    /// <summary>
    /// List of all warning banners
    /// </summary>
    public List<WarningBanner> WarningBanners { get; set; } = new();
}

/// <summary>
/// View model for creating/editing a warning banner
/// </summary>
public class WarningBannerViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Title is required")]
    [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
    [Display(Name = "Banner Title")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Message is required")]
    [Display(Name = "Banner Message")]
    public string Message { get; set; } = string.Empty;

    [Required(ErrorMessage = "Banner type is required")]
    [Display(Name = "Banner Type")]
    public string BannerType { get; set; } = "Info";

    [Display(Name = "Display Order")]
    [Range(0, 1000, ErrorMessage = "Display order must be between 0 and 1000")]
    public int DisplayOrder { get; set; } = 0;

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Expiration Date")]
    [DataType(DataType.DateTime)]
    public DateTime? ExpirationDate { get; set; }

    [Display(Name = "Show on All Pages")]
    public bool ShowOnAllPages { get; set; } = true;

    [Display(Name = "Show on Splash Page Only")]
    public bool ShowOnSplashOnly { get; set; } = false;

    [Display(Name = "Allow Users to Dismiss")]
    public bool IsDismissible { get; set; } = false;

    /// <summary>
    /// Convert view model to entity
    /// </summary>
    public WarningBanner ToEntity()
    {
        return new WarningBanner
        {
            Id = Id,
            Title = Title,
            Message = Message,
            BannerType = BannerType,
            DisplayOrder = DisplayOrder,
            IsActive = IsActive,
            ExpirationDate = ExpirationDate,
            ShowOnAllPages = ShowOnAllPages,
            ShowOnSplashOnly = ShowOnSplashOnly,
            IsDismissible = IsDismissible
        };
    }

    /// <summary>
    /// Create view model from entity
    /// </summary>
    public static WarningBannerViewModel FromEntity(WarningBanner entity)
    {
        return new WarningBannerViewModel
        {
            Id = entity.Id,
            Title = entity.Title,
            Message = entity.Message,
            BannerType = entity.BannerType,
            DisplayOrder = entity.DisplayOrder,
            IsActive = entity.IsActive,
            ExpirationDate = entity.ExpirationDate,
            ShowOnAllPages = entity.ShowOnAllPages,
            ShowOnSplashOnly = entity.ShowOnSplashOnly,
            IsDismissible = entity.IsDismissible
        };
    }
}

/// <summary>
/// View model for classification settings form
/// </summary>
public class ClassificationSettingsViewModel
{
    [Display(Name = "Classification Level")]
    public DataClassificationLevel ClassificationLevel { get; set; } = DataClassificationLevel.CUI;

    [Display(Name = "Display Mode")]
    public ClassificationBannerDisplayMode DisplayMode { get; set; } = ClassificationBannerDisplayMode.Both;

    [Display(Name = "Show Classification Banner")]
    public bool ShowClassificationBanner { get; set; } = true;
}
