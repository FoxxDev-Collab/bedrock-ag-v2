namespace Compliance_Tracker.Models;

/// <summary>
/// DoD standard data classification levels
/// </summary>
public enum DataClassificationLevel
{
    /// <summary>
    /// Information that is not classified and has no access restrictions
    /// </summary>
    Unclassified = 0,

    /// <summary>
    /// Controlled Unclassified Information - requires safeguarding
    /// </summary>
    CUI = 1,

    /// <summary>
    /// Information that could cause damage to national security if disclosed
    /// </summary>
    Confidential = 2,

    /// <summary>
    /// Information that could cause serious damage to national security if disclosed
    /// </summary>
    Secret = 3,

    /// <summary>
    /// Information that could cause exceptionally grave damage to national security if disclosed
    /// </summary>
    TopSecret = 4,

    /// <summary>
    /// Top Secret/Sensitive Compartmented Information - highest classification level
    /// </summary>
    TSSCI = 5
}

/// <summary>
/// Banner display mode options for classification banners
/// </summary>
public enum ClassificationBannerDisplayMode
{
    /// <summary>
    /// Show classification banner on every page
    /// </summary>
    Everywhere = 0,

    /// <summary>
    /// Show classification banner only on splash/login page
    /// </summary>
    SplashOnly = 1,

    /// <summary>
    /// Admin can configure per-page visibility
    /// </summary>
    Both = 2
}

/// <summary>
/// Helper class for classification level display information
/// </summary>
public static class ClassificationLevelHelper
{
    /// <summary>
    /// Gets the display name for a classification level
    /// </summary>
    public static string GetDisplayName(DataClassificationLevel level) => level switch
    {
        DataClassificationLevel.Unclassified => "UNCLASSIFIED",
        DataClassificationLevel.CUI => "CUI",
        DataClassificationLevel.Confidential => "CONFIDENTIAL",
        DataClassificationLevel.Secret => "SECRET",
        DataClassificationLevel.TopSecret => "TOP SECRET",
        DataClassificationLevel.TSSCI => "TOP SECRET//SCI",
        _ => "UNKNOWN"
    };

    /// <summary>
    /// Gets the full description for a classification level
    /// </summary>
    public static string GetDescription(DataClassificationLevel level) => level switch
    {
        DataClassificationLevel.Unclassified => "Unclassified",
        DataClassificationLevel.CUI => "Controlled Unclassified Information",
        DataClassificationLevel.Confidential => "Confidential",
        DataClassificationLevel.Secret => "Secret",
        DataClassificationLevel.TopSecret => "Top Secret",
        DataClassificationLevel.TSSCI => "Top Secret/Sensitive Compartmented Information",
        _ => "Unknown"
    };

    /// <summary>
    /// Gets the background color for a classification level (DoD standard)
    /// </summary>
    public static string GetBackgroundColor(DataClassificationLevel level) => level switch
    {
        DataClassificationLevel.Unclassified => "#228b22", // Green
        DataClassificationLevel.CUI => "#4b0082",          // Purple
        DataClassificationLevel.Confidential => "#0000ff", // Blue
        DataClassificationLevel.Secret => "#ff0000",       // Red
        DataClassificationLevel.TopSecret => "#ffa500",    // Orange
        DataClassificationLevel.TSSCI => "#ffff00",        // Yellow
        _ => "#808080"                                      // Gray
    };

    /// <summary>
    /// Gets the text color for a classification level
    /// </summary>
    public static string GetTextColor(DataClassificationLevel level) => level switch
    {
        DataClassificationLevel.TopSecret => "#000000",    // Black text on orange
        DataClassificationLevel.TSSCI => "#000000",        // Black text on yellow
        _ => "#ffffff"                                      // White text for others
    };

    /// <summary>
    /// Gets the CSS class name for a classification level
    /// </summary>
    public static string GetCssClass(DataClassificationLevel level) => level switch
    {
        DataClassificationLevel.Unclassified => "unclassified",
        DataClassificationLevel.CUI => "cui",
        DataClassificationLevel.Confidential => "confidential",
        DataClassificationLevel.Secret => "secret",
        DataClassificationLevel.TopSecret => "top-secret",
        DataClassificationLevel.TSSCI => "ts-sci",
        _ => "unknown"
    };
}
