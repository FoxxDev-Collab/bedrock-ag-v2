using Microsoft.Data.Sqlite;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Compliance_Tracker.Services.Database;

/// <summary>
/// SQLite implementation of the SQL migration service
/// </summary>
public class SqliteMigrationService : ISqlMigrationService
{
    private readonly string _connectionString;
    private readonly string _migrationsPath;
    private readonly ILogger<SqliteMigrationService> _logger;

    public string ProviderName => "SQLite";

    public SqliteMigrationService(IConfiguration configuration, ILogger<SqliteMigrationService> logger, IWebHostEnvironment environment)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection not found");

        // Use ContentRootPath for more reliable path resolution across different hosting environments
        _migrationsPath = Path.Combine(environment.ContentRootPath, "SQL", "Migrations", "SQLite");

        // Fallback to AppContext.BaseDirectory if ContentRootPath doesn't have the migrations
        if (!Directory.Exists(_migrationsPath))
        {
            _migrationsPath = Path.Combine(AppContext.BaseDirectory, "SQL", "Migrations", "SQLite");
        }

        // Also check for legacy path (flat structure) for backwards compatibility
        if (!Directory.Exists(_migrationsPath))
        {
            var legacyPath = Path.Combine(environment.ContentRootPath, "SQL", "Migrations");
            if (Directory.Exists(legacyPath) && Directory.GetFiles(legacyPath, "*.sql").Length > 0)
            {
                _migrationsPath = legacyPath;
                logger.LogWarning("Using legacy migration path: {LegacyPath}. Consider moving files to SQLite subfolder.", legacyPath);
            }
        }

        _logger = logger;
        _logger.LogInformation("SQLite Migrations path: {MigrationsPath}", _migrationsPath);
    }

    /// <summary>
    /// Applies all pending migrations
    /// </summary>
    public async Task ApplyMigrationsAsync()
    {
        _logger.LogInformation("Starting SQLite migration process...");

        if (!Directory.Exists(_migrationsPath))
        {
            _logger.LogWarning("Migrations directory not found: {Path}", _migrationsPath);
            _logger.LogWarning("Current working directory: {CurrentDir}", Directory.GetCurrentDirectory());
            _logger.LogWarning("AppContext.BaseDirectory: {BaseDir}", AppContext.BaseDirectory);
            return;
        }

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        // Ensure migration tracking table exists
        await EnsureMigrationTrackingTableAsync(connection);

        // Get applied migrations
        var appliedMigrations = await GetAppliedMigrationsInternalAsync(connection);
        _logger.LogInformation("Found {Count} applied migrations", appliedMigrations.Count);

        // Get all migration files
        var migrationFiles = Directory.GetFiles(_migrationsPath, "*.sql")
            .Select(f => new FileInfo(f))
            .OrderBy(f => f.Name)
            .ToList();

        _logger.LogInformation("Found {Count} migration files", migrationFiles.Count);

        // Apply pending migrations
        var pendingCount = 0;
        foreach (var file in migrationFiles)
        {
            var migrationNumber = ExtractMigrationNumber(file.Name);
            if (string.IsNullOrEmpty(migrationNumber))
            {
                _logger.LogWarning("Skipping file with invalid name format: {FileName}", file.Name);
                continue;
            }

            if (appliedMigrations.Contains(migrationNumber))
            {
                _logger.LogDebug("Skipping already applied migration: {MigrationNumber}", migrationNumber);
                continue;
            }

            _logger.LogInformation("Applying migration {MigrationNumber}: {FileName}", migrationNumber, file.Name);

            var stopwatch = Stopwatch.StartNew();
            try
            {
                await ApplyMigrationAsync(connection, file, migrationNumber);
                stopwatch.Stop();

                _logger.LogInformation(
                    "Successfully applied migration {MigrationNumber} in {ElapsedMs}ms",
                    migrationNumber,
                    stopwatch.ElapsedMilliseconds);

                pendingCount++;
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(
                    ex,
                    "Failed to apply migration {MigrationNumber} after {ElapsedMs}ms",
                    migrationNumber,
                    stopwatch.ElapsedMilliseconds);
                throw new InvalidOperationException(
                    $"Migration {migrationNumber} failed: {ex.Message}", ex);
            }
        }

        if (pendingCount == 0)
        {
            _logger.LogInformation("No pending migrations to apply");
        }
        else
        {
            _logger.LogInformation("Successfully applied {Count} migrations", pendingCount);
        }
    }

    public async Task<HashSet<string>> GetAppliedMigrationsAsync()
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await EnsureMigrationTrackingTableAsync(connection);
        return await GetAppliedMigrationsInternalAsync(connection);
    }

    public async Task<string> GetLatestMigrationNumberAsync()
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT MigrationNumber FROM __SqlMigrations ORDER BY MigrationNumber DESC LIMIT 1";
            var result = await command.ExecuteScalarAsync();
            return result?.ToString() ?? "None";
        }
        catch
        {
            return "None";
        }
    }

    public async Task<int> GetMigrationCountAsync()
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM __SqlMigrations";
            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }
        catch
        {
            return 0;
        }
    }

    private async Task EnsureMigrationTrackingTableAsync(SqliteConnection connection)
    {
        var createTableSql = @"
            CREATE TABLE IF NOT EXISTS __SqlMigrations (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                MigrationNumber VARCHAR(10) NOT NULL UNIQUE,
                MigrationName VARCHAR(200) NOT NULL,
                AppliedDate DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                AppliedBy VARCHAR(100) NOT NULL,
                ExecutionTimeMs INTEGER,
                ScriptHash VARCHAR(64),
                Notes TEXT
            );

            CREATE INDEX IF NOT EXISTS IX_SqlMigrations_MigrationNumber
                ON __SqlMigrations(MigrationNumber);
            CREATE INDEX IF NOT EXISTS IX_SqlMigrations_AppliedDate
                ON __SqlMigrations(AppliedDate);";

        await using var command = connection.CreateCommand();
        command.CommandText = createTableSql;
        await command.ExecuteNonQueryAsync();
    }

    private async Task<HashSet<string>> GetAppliedMigrationsInternalAsync(SqliteConnection connection)
    {
        var applied = new HashSet<string>();

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT MigrationNumber FROM __SqlMigrations ORDER BY MigrationNumber";

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            applied.Add(reader.GetString(0));
        }

        return applied;
    }

    private async Task ApplyMigrationAsync(SqliteConnection connection, FileInfo file, string migrationNumber)
    {
        var sql = await File.ReadAllTextAsync(file.FullName);
        var migrationName = ExtractMigrationName(file.Name);

        // Calculate hash for integrity checking
        var hash = CalculateHash(sql);

        var stopwatch = Stopwatch.StartNew();

        await using var transaction = connection.BeginTransaction();
        try
        {
            // Execute the migration SQL
            await using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = sql;
                await command.ExecuteNonQueryAsync();
            }

            stopwatch.Stop();

            // Record the migration
            await using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = @"
                    INSERT INTO __SqlMigrations
                        (MigrationNumber, MigrationName, AppliedBy, ExecutionTimeMs, ScriptHash)
                    VALUES
                        (@MigrationNumber, @MigrationName, @AppliedBy, @ExecutionTimeMs, @ScriptHash)";

                command.Parameters.AddWithValue("@MigrationNumber", migrationNumber);
                command.Parameters.AddWithValue("@MigrationName", migrationName);
                command.Parameters.AddWithValue("@AppliedBy", "System");
                command.Parameters.AddWithValue("@ExecutionTimeMs", stopwatch.ElapsedMilliseconds);
                command.Parameters.AddWithValue("@ScriptHash", hash);

                await command.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private string ExtractMigrationNumber(string fileName)
    {
        // Extract number from pattern like "001_MigrationName.sql"
        var match = Regex.Match(fileName, @"^(\d+)_");
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    private string ExtractMigrationName(string fileName)
    {
        // Extract name from pattern like "001_MigrationName.sql"
        var match = Regex.Match(fileName, @"^\d+_(.+)\.sql$");
        return match.Success ? match.Groups[1].Value : fileName;
    }

    private string CalculateHash(string content)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(content);
        var hash = sha256.ComputeHash(bytes);
        return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
    }
}
