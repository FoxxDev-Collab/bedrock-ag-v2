namespace Compliance_Tracker.Services.Database;

/// <summary>
/// Interface for database migration services
/// Supports SQLite and SQL Server providers
/// </summary>
public interface ISqlMigrationService
{
    /// <summary>
    /// Apply all pending migrations to the database
    /// </summary>
    Task ApplyMigrationsAsync();

    /// <summary>
    /// Get the set of migration numbers that have been applied
    /// </summary>
    Task<HashSet<string>> GetAppliedMigrationsAsync();

    /// <summary>
    /// Get the latest applied migration number
    /// </summary>
    Task<string> GetLatestMigrationNumberAsync();

    /// <summary>
    /// Get the total count of applied migrations
    /// </summary>
    Task<int> GetMigrationCountAsync();

    /// <summary>
    /// Name of the database provider (SQLite, SqlServer)
    /// </summary>
    string ProviderName { get; }
}
