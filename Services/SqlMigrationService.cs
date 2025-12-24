using Compliance_Tracker.Services.Database;

namespace Compliance_Tracker.Services;

/// <summary>
/// Backwards-compatible wrapper for SQL migration services.
/// Delegates to the appropriate provider-specific implementation (SQLite or SQL Server).
/// </summary>
public class SqlMigrationService
{
    private readonly ISqlMigrationService _migrationService;
    private readonly ILogger<SqlMigrationService> _logger;

    public SqlMigrationService(
        ISqlMigrationService migrationService,
        ILogger<SqlMigrationService> logger)
    {
        _migrationService = migrationService;
        _logger = logger;
        _logger.LogInformation("SqlMigrationService initialized with provider: {Provider}", _migrationService.ProviderName);
    }

    /// <summary>
    /// Applies all pending migrations using the configured database provider
    /// </summary>
    public Task ApplyMigrationsAsync()
    {
        return _migrationService.ApplyMigrationsAsync();
    }

    /// <summary>
    /// Get the name of the current database provider
    /// </summary>
    public string ProviderName => _migrationService.ProviderName;
}
