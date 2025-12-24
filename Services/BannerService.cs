namespace Compliance_Tracker.Services;

using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Service for managing data classification and warning banners
/// </summary>
public class BannerService : IBannerService
{
    private readonly ApplicationDbContext _context;

    // Setting keys
    private const string ClassificationLevelKey = "DataClassificationLevel";
    private const string DisplayModeKey = "ClassificationBannerDisplayMode";
    private const string ShowBannerKey = "ShowClassificationBanner";

    public BannerService(ApplicationDbContext context)
    {
        _context = context;
    }

    #region Classification Settings

    public async Task<DataClassificationLevel> GetClassificationLevelAsync()
    {
        var setting = await _context.SystemSettings
            .FirstOrDefaultAsync(s => s.SettingKey == ClassificationLevelKey);

        if (setting?.SettingValue != null && int.TryParse(setting.SettingValue, out var level))
        {
            return (DataClassificationLevel)level;
        }

        return DataClassificationLevel.CUI; // Default
    }

    public async Task SetClassificationLevelAsync(DataClassificationLevel level, string modifiedBy)
    {
        await SetSettingAsync(ClassificationLevelKey, ((int)level).ToString(), "Int",
            "DoD data classification level (0=Unclassified, 1=CUI, 2=Confidential, 3=Secret, 4=TopSecret, 5=TSSCI)",
            modifiedBy);
    }

    public async Task<ClassificationBannerDisplayMode> GetDisplayModeAsync()
    {
        var setting = await _context.SystemSettings
            .FirstOrDefaultAsync(s => s.SettingKey == DisplayModeKey);

        if (setting?.SettingValue != null && int.TryParse(setting.SettingValue, out var mode))
        {
            return (ClassificationBannerDisplayMode)mode;
        }

        return ClassificationBannerDisplayMode.Both; // Default
    }

    public async Task SetDisplayModeAsync(ClassificationBannerDisplayMode mode, string modifiedBy)
    {
        await SetSettingAsync(DisplayModeKey, ((int)mode).ToString(), "Int",
            "Where to show classification banner (0=Everywhere, 1=SplashOnly, 2=Both)",
            modifiedBy);
    }

    public async Task<bool> GetShowClassificationBannerAsync()
    {
        var setting = await _context.SystemSettings
            .FirstOrDefaultAsync(s => s.SettingKey == ShowBannerKey);

        if (setting?.SettingValue != null)
        {
            return setting.SettingValue.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        return true; // Default
    }

    public async Task SetShowClassificationBannerAsync(bool show, string modifiedBy)
    {
        await SetSettingAsync(ShowBannerKey, show.ToString().ToLower(), "Bool",
            "Enable/disable classification banner display",
            modifiedBy);
    }

    public async Task<ClassificationSettingsViewModel> GetClassificationSettingsAsync()
    {
        return new ClassificationSettingsViewModel
        {
            ClassificationLevel = await GetClassificationLevelAsync(),
            DisplayMode = await GetDisplayModeAsync(),
            ShowClassificationBanner = await GetShowClassificationBannerAsync()
        };
    }

    public async Task SaveClassificationSettingsAsync(ClassificationSettingsViewModel settings, string modifiedBy)
    {
        await SetClassificationLevelAsync(settings.ClassificationLevel, modifiedBy);
        await SetDisplayModeAsync(settings.DisplayMode, modifiedBy);
        await SetShowClassificationBannerAsync(settings.ShowClassificationBanner, modifiedBy);
    }

    private async Task SetSettingAsync(string key, string value, string type, string description, string modifiedBy)
    {
        var setting = await _context.SystemSettings
            .FirstOrDefaultAsync(s => s.SettingKey == key);

        if (setting == null)
        {
            setting = new SystemSetting
            {
                SettingKey = key,
                SettingValue = value,
                SettingType = type,
                Description = description,
                LastModifiedDate = DateTime.UtcNow,
                LastModifiedBy = modifiedBy
            };
            _context.SystemSettings.Add(setting);
        }
        else
        {
            setting.SettingValue = value;
            setting.LastModifiedDate = DateTime.UtcNow;
            setting.LastModifiedBy = modifiedBy;
        }

        await _context.SaveChangesAsync();
    }

    #endregion

    #region Warning Banners

    public async Task<List<WarningBanner>> GetActiveBannersAsync(bool isSplashPage = false)
    {
        var now = DateTime.UtcNow;

        var query = _context.WarningBanners
            .Where(b => b.IsActive)
            .Where(b => !b.ExpirationDate.HasValue || b.ExpirationDate > now);

        if (isSplashPage)
        {
            // On splash page, show banners marked for splash page OR all pages
            query = query.Where(b => b.ShowOnSplashOnly || b.ShowOnAllPages);
        }
        else
        {
            // On other pages, show only banners marked for all pages (not splash-only)
            query = query.Where(b => b.ShowOnAllPages && !b.ShowOnSplashOnly);
        }

        return await query
            .OrderBy(b => b.DisplayOrder)
            .ThenBy(b => b.CreatedDate)
            .ToListAsync();
    }

    public async Task<List<WarningBanner>> GetAllBannersAsync()
    {
        return await _context.WarningBanners
            .OrderBy(b => b.DisplayOrder)
            .ThenByDescending(b => b.CreatedDate)
            .ToListAsync();
    }

    public async Task<WarningBanner?> GetBannerByIdAsync(int id)
    {
        return await _context.WarningBanners.FindAsync(id);
    }

    public async Task<WarningBanner> CreateBannerAsync(WarningBanner banner, string createdBy)
    {
        banner.CreatedDate = DateTime.UtcNow;
        banner.CreatedBy = createdBy;
        banner.ModifiedDate = null;
        banner.ModifiedBy = null;

        _context.WarningBanners.Add(banner);
        await _context.SaveChangesAsync();

        return banner;
    }

    public async Task<WarningBanner> UpdateBannerAsync(WarningBanner banner, string modifiedBy)
    {
        var existing = await _context.WarningBanners.FindAsync(banner.Id);
        if (existing == null)
        {
            throw new InvalidOperationException($"Banner with ID {banner.Id} not found");
        }

        existing.Title = banner.Title;
        existing.Message = banner.Message;
        existing.BannerType = banner.BannerType;
        existing.DisplayOrder = banner.DisplayOrder;
        existing.IsActive = banner.IsActive;
        existing.ExpirationDate = banner.ExpirationDate;
        existing.ShowOnAllPages = banner.ShowOnAllPages;
        existing.ShowOnSplashOnly = banner.ShowOnSplashOnly;
        existing.IsDismissible = banner.IsDismissible;
        existing.ModifiedDate = DateTime.UtcNow;
        existing.ModifiedBy = modifiedBy;

        await _context.SaveChangesAsync();

        return existing;
    }

    public async Task DeleteBannerAsync(int id)
    {
        var banner = await _context.WarningBanners.FindAsync(id);
        if (banner != null)
        {
            _context.WarningBanners.Remove(banner);
            await _context.SaveChangesAsync();
        }
    }

    public async Task ToggleBannerActiveAsync(int id, string modifiedBy)
    {
        var banner = await _context.WarningBanners.FindAsync(id);
        if (banner != null)
        {
            banner.IsActive = !banner.IsActive;
            banner.ModifiedDate = DateTime.UtcNow;
            banner.ModifiedBy = modifiedBy;
            await _context.SaveChangesAsync();
        }
    }

    public async Task<BannerSettingsViewModel> GetBannerSettingsViewModelAsync()
    {
        return new BannerSettingsViewModel
        {
            ClassificationLevel = await GetClassificationLevelAsync(),
            DisplayMode = await GetDisplayModeAsync(),
            ShowClassificationBanner = await GetShowClassificationBannerAsync(),
            WarningBanners = await GetAllBannersAsync()
        };
    }

    #endregion
}
