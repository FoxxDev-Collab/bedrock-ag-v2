namespace Compliance_Tracker.Services;

using Compliance_Tracker.Models;

/// <summary>
/// Service interface for managing data classification and warning banners
/// </summary>
public interface IBannerService
{
    // Classification Settings
    /// <summary>
    /// Gets the current system classification level
    /// </summary>
    Task<DataClassificationLevel> GetClassificationLevelAsync();

    /// <summary>
    /// Sets the system classification level
    /// </summary>
    Task SetClassificationLevelAsync(DataClassificationLevel level, string modifiedBy);

    /// <summary>
    /// Gets the current display mode for classification banners
    /// </summary>
    Task<ClassificationBannerDisplayMode> GetDisplayModeAsync();

    /// <summary>
    /// Sets the display mode for classification banners
    /// </summary>
    Task SetDisplayModeAsync(ClassificationBannerDisplayMode mode, string modifiedBy);

    /// <summary>
    /// Gets whether classification banner is enabled
    /// </summary>
    Task<bool> GetShowClassificationBannerAsync();

    /// <summary>
    /// Sets whether classification banner is enabled
    /// </summary>
    Task SetShowClassificationBannerAsync(bool show, string modifiedBy);

    /// <summary>
    /// Gets all classification settings as a view model
    /// </summary>
    Task<ClassificationSettingsViewModel> GetClassificationSettingsAsync();

    /// <summary>
    /// Saves all classification settings from a view model
    /// </summary>
    Task SaveClassificationSettingsAsync(ClassificationSettingsViewModel settings, string modifiedBy);

    // Warning Banners
    /// <summary>
    /// Gets active banners for display, filtered by location
    /// </summary>
    /// <param name="isSplashPage">True if on splash/login page, false otherwise</param>
    Task<List<WarningBanner>> GetActiveBannersAsync(bool isSplashPage = false);

    /// <summary>
    /// Gets all banners for admin management
    /// </summary>
    Task<List<WarningBanner>> GetAllBannersAsync();

    /// <summary>
    /// Gets a specific banner by ID
    /// </summary>
    Task<WarningBanner?> GetBannerByIdAsync(int id);

    /// <summary>
    /// Creates a new warning banner
    /// </summary>
    Task<WarningBanner> CreateBannerAsync(WarningBanner banner, string createdBy);

    /// <summary>
    /// Updates an existing warning banner
    /// </summary>
    Task<WarningBanner> UpdateBannerAsync(WarningBanner banner, string modifiedBy);

    /// <summary>
    /// Deletes a warning banner
    /// </summary>
    Task DeleteBannerAsync(int id);

    /// <summary>
    /// Toggles the active status of a warning banner
    /// </summary>
    Task ToggleBannerActiveAsync(int id, string modifiedBy);

    /// <summary>
    /// Gets banner settings view model for admin page
    /// </summary>
    Task<BannerSettingsViewModel> GetBannerSettingsViewModelAsync();
}
