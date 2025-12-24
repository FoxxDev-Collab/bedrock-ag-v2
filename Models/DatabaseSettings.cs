namespace Compliance_Tracker.Models;

/// <summary>
/// Database provider configuration settings
/// </summary>
public class DatabaseSettings
{
    /// <summary>
    /// Database provider type: "SQLite" or "SqlServer"
    /// Default: SQLite (lightweight, file-based, works out of box)
    /// </summary>
    public string Provider { get; set; } = "SQLite";

    /// <summary>
    /// Check if SQLite provider is configured
    /// </summary>
    public bool IsSqlite => string.Equals(Provider, "SQLite", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Check if SQL Server provider is configured
    /// </summary>
    public bool IsSqlServer => string.Equals(Provider, "SqlServer", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Validate the configuration
    /// </summary>
    public bool IsValid()
    {
        return IsSqlite || IsSqlServer;
    }

    /// <summary>
    /// Get the connection string key to use based on provider
    /// </summary>
    public string GetConnectionStringKey()
    {
        return IsSqlServer ? "SqlServer" : "DefaultConnection";
    }
}

/// <summary>
/// Enum for database provider types (for strongly-typed scenarios)
/// </summary>
public enum DatabaseProvider
{
    SQLite,
    SqlServer
}
