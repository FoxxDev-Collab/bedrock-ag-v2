using Microsoft.Data.SqlClient;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Compliance_Tracker.Services.Database;

/// <summary>
/// SQL Server implementation of the SQL migration service
/// </summary>
public class SqlServerMigrationService : ISqlMigrationService
{
    private readonly string _connectionString;
    private readonly string _migrationsPath;
    private readonly ILogger<SqlServerMigrationService> _logger;

    public string ProviderName => "SqlServer";

    public SqlServerMigrationService(IConfiguration configuration, ILogger<SqlServerMigrationService> logger, IWebHostEnvironment environment)
    {
        _connectionString = configuration.GetConnectionString("SqlServer")
            ?? throw new InvalidOperationException("SqlServer connection string not found");

        // Use ContentRootPath for more reliable path resolution across different hosting environments
        _migrationsPath = Path.Combine(environment.ContentRootPath, "SQL", "Migrations", "SqlServer");

        // Fallback to AppContext.BaseDirectory if ContentRootPath doesn't have the migrations
        if (!Directory.Exists(_migrationsPath))
        {
            _migrationsPath = Path.Combine(AppContext.BaseDirectory, "SQL", "Migrations", "SqlServer");
        }

        _logger = logger;
        _logger.LogInformation("SQL Server Migrations path: {MigrationsPath}", _migrationsPath);
    }

    /// <summary>
    /// Applies all pending migrations
    /// </summary>
    public async Task ApplyMigrationsAsync()
    {
        _logger.LogInformation("Starting SQL Server migration process...");

        if (!Directory.Exists(_migrationsPath))
        {
            _logger.LogWarning("SQL Server migrations directory not found: {Path}", _migrationsPath);
            _logger.LogWarning("Current working directory: {CurrentDir}", Directory.GetCurrentDirectory());
            _logger.LogWarning("AppContext.BaseDirectory: {BaseDir}", AppContext.BaseDirectory);
            return;
        }

        await using var connection = new SqlConnection(_connectionString);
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
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await EnsureMigrationTrackingTableAsync(connection);
        return await GetAppliedMigrationsInternalAsync(connection);
    }

    public async Task<string> GetLatestMigrationNumberAsync()
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT TOP 1 MigrationNumber FROM __SqlMigrations ORDER BY MigrationNumber DESC";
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
        await using var connection = new SqlConnection(_connectionString);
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

    private async Task EnsureMigrationTrackingTableAsync(SqlConnection connection)
    {
        var createTableSql = @"
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = '__SqlMigrations')
            BEGIN
                CREATE TABLE __SqlMigrations (
                    Id INT IDENTITY(1,1) PRIMARY KEY,
                    MigrationNumber NVARCHAR(10) NOT NULL UNIQUE,
                    MigrationName NVARCHAR(200) NOT NULL,
                    AppliedDate DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
                    AppliedBy NVARCHAR(100) NOT NULL,
                    ExecutionTimeMs INT,
                    ScriptHash NVARCHAR(64),
                    Notes NVARCHAR(MAX)
                );

                CREATE INDEX IX_SqlMigrations_MigrationNumber
                    ON __SqlMigrations(MigrationNumber);
                CREATE INDEX IX_SqlMigrations_AppliedDate
                    ON __SqlMigrations(AppliedDate);
            END";

        await using var command = connection.CreateCommand();
        command.CommandText = createTableSql;
        await command.ExecuteNonQueryAsync();
    }

    private async Task<HashSet<string>> GetAppliedMigrationsInternalAsync(SqlConnection connection)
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

    private async Task ApplyMigrationAsync(SqlConnection connection, FileInfo file, string migrationNumber)
    {
        var sql = await File.ReadAllTextAsync(file.FullName);
        var migrationName = ExtractMigrationName(file.Name);

        // Calculate hash for integrity checking
        var hash = CalculateHash(sql);

        var stopwatch = Stopwatch.StartNew();

        // Split SQL by GO statements (SQL Server batch separator)
        var batches = SplitIntoBatches(sql);

        await using var transaction = connection.BeginTransaction();
        try
        {
            // Execute each batch in the migration
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch))
                    continue;

                await using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = batch;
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

    /// <summary>
    /// Split SQL script into batches by GO statement
    /// GO must be on its own line (standard SQL Server Management Studio behavior)
    /// </summary>
    private List<string> SplitIntoBatches(string sql)
    {
        // Split by GO on its own line (case insensitive, allowing whitespace before/after)
        var pattern = @"^\s*GO\s*$";
        var batches = Regex.Split(sql, pattern, RegexOptions.Multiline | RegexOptions.IgnoreCase)
            .Where(b => !string.IsNullOrWhiteSpace(b))
            .Select(b => b.Trim())
            .ToList();

        return batches;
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
