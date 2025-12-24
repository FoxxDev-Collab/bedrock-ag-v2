namespace Compliance_Tracker.Models;

/// <summary>
/// Represents a system-wide configuration setting stored as key/value pairs
/// </summary>
public class SystemSetting
{
    public int Id { get; set; }

    /// <summary>
    /// Unique key identifier for the setting
    /// </summary>
    public string SettingKey { get; set; } = string.Empty;

    /// <summary>
    /// Value of the setting (stored as string, parsed based on SettingType)
    /// </summary>
    public string? SettingValue { get; set; }

    /// <summary>
    /// Type of the setting value (String, Int, Bool, Json)
    /// </summary>
    public string SettingType { get; set; } = "String";

    /// <summary>
    /// Description of what this setting controls
    /// </summary>
    public string? Description { get; set; }

    public DateTime LastModifiedDate { get; set; } = DateTime.UtcNow;
    public string LastModifiedBy { get; set; } = string.Empty;
}
