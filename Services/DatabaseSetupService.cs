using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Compliance_Tracker.Models;
using System.Text.RegularExpressions;

namespace Compliance_Tracker.Services;

public interface IDatabaseSetupService
{
    // SQL Server methods
    Task<(bool Success, string Message)> TestConnectionAsync(string connectionString);
    Task<(bool Success, string Message)> TestMasterConnectionAsync(string masterConnectionString);
    Task<(bool Success, string Message)> CreateDatabaseAsync(string masterConnectionString, string databaseName);
    Task<(bool Success, string Message)> DatabaseExistsAsync(string masterConnectionString, string databaseName);
    Task<(bool Success, string Message)> DropDatabaseAsync(string masterConnectionString, string databaseName);

    // SQLite methods
    Task<(bool Success, string Message)> TestSqliteConnectionAsync(string connectionString);
    Task<(bool Success, string Message)> CreateSqliteDatabaseAsync(string databasePath);

    // Common methods
    Task<List<MigrationInfo>> GetMigrationsAsync(string connectionString, string provider);
    Task<(bool Success, string Message)> ApplyMigrationAsync(string connectionString, MigrationInfo migration, string provider);
    Task<(bool Success, string Message)> EnsureMigrationTableAsync(string connectionString, string provider);
}

public class DatabaseSetupService : IDatabaseSetupService
{
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<DatabaseSetupService> _logger;

    public DatabaseSetupService(IWebHostEnvironment environment, ILogger<DatabaseSetupService> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    private string GetMigrationsPath(string provider)
    {
        var subFolder = provider == "SQLite" ? "SQLite" : "SqlServer";
        var path = Path.Combine(_environment.ContentRootPath, "SQL", "Migrations", subFolder);

        if (!Directory.Exists(path))
        {
            path = Path.Combine(AppContext.BaseDirectory, "SQL", "Migrations", subFolder);
        }

        return path;
    }

    #region SQL Server Methods

    public async Task<(bool Success, string Message)> TestConnectionAsync(string connectionString)
    {
        try
        {
            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();
            return (true, "Connection successful!");
        }
        catch (Exception ex)
        {
            return (false, $"Connection failed: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> TestMasterConnectionAsync(string masterConnectionString)
    {
        try
        {
            using var connection = new SqlConnection(masterConnectionString);
            await connection.OpenAsync();

            using var command = new SqlCommand("SELECT HAS_PERMS_BY_NAME(null, null, 'CREATE ANY DATABASE')", connection);
            var hasPermission = await command.ExecuteScalarAsync();

            if (Convert.ToInt32(hasPermission) == 1)
            {
                return (true, "Connection successful with database creation permissions.");
            }
            else
            {
                return (true, "Connection successful. Note: Limited permissions - database must already exist.");
            }
        }
        catch (Exception ex)
        {
            return (false, $"Connection failed: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> DatabaseExistsAsync(string masterConnectionString, string databaseName)
    {
        try
        {
            using var connection = new SqlConnection(masterConnectionString);
            await connection.OpenAsync();

            using var command = new SqlCommand(
                "SELECT COUNT(*) FROM sys.databases WHERE name = @DatabaseName", connection);
            command.Parameters.AddWithValue("@DatabaseName", databaseName);

            var count = (int)(await command.ExecuteScalarAsync() ?? 0);

            if (count > 0)
            {
                return (true, $"Database '{databaseName}' exists.");
            }
            return (false, $"Database '{databaseName}' does not exist.");
        }
        catch (Exception ex)
        {
            return (false, $"Error checking database: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> CreateDatabaseAsync(string masterConnectionString, string databaseName)
    {
        try
        {
            using var connection = new SqlConnection(masterConnectionString);
            await connection.OpenAsync();

            using var checkCommand = new SqlCommand(
                "SELECT COUNT(*) FROM sys.databases WHERE name = @DatabaseName", connection);
            checkCommand.Parameters.AddWithValue("@DatabaseName", databaseName);

            var exists = (int)(await checkCommand.ExecuteScalarAsync() ?? 0) > 0;

            if (exists)
            {
                return (true, $"Database '{databaseName}' already exists.");
            }

            using var createCommand = new SqlCommand($"CREATE DATABASE [{databaseName}]", connection);
            await createCommand.ExecuteNonQueryAsync();

            return (true, $"Database '{databaseName}' created successfully.");
        }
        catch (Exception ex)
        {
            return (false, $"Error creating database: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> DropDatabaseAsync(string masterConnectionString, string databaseName)
    {
        try
        {
            using var connection = new SqlConnection(masterConnectionString);
            await connection.OpenAsync();

            var setSingleUserSql = $@"
                IF EXISTS (SELECT 1 FROM sys.databases WHERE name = @DatabaseName)
                BEGIN
                    ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{databaseName}];
                END";

            using var command = new SqlCommand(setSingleUserSql, connection);
            command.Parameters.AddWithValue("@DatabaseName", databaseName);
            await command.ExecuteNonQueryAsync();

            return (true, $"Database '{databaseName}' dropped successfully.");
        }
        catch (Exception ex)
        {
            return (false, $"Error dropping database: {ex.Message}");
        }
    }

    #endregion

    #region SQLite Methods

    public async Task<(bool Success, string Message)> TestSqliteConnectionAsync(string connectionString)
    {
        try
        {
            using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync();

            // Run a simple query to verify the connection works
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1";
            await command.ExecuteScalarAsync();

            return (true, "SQLite connection successful!");
        }
        catch (Exception ex)
        {
            return (false, $"SQLite connection failed: {ex.Message}");
        }
    }

    public Task<(bool Success, string Message)> CreateSqliteDatabaseAsync(string databasePath)
    {
        try
        {
            // Ensure directory exists
            var directory = Path.GetDirectoryName(databasePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // SQLite creates the database file automatically when connecting
            // Just verify the path is valid
            if (File.Exists(databasePath))
            {
                return Task.FromResult<(bool, string)>((true, $"Database file '{databasePath}' already exists."));
            }

            // Create an empty database by connecting to it
            var connectionString = $"Data Source={databasePath}";
            using var connection = new SqliteConnection(connectionString);
            connection.Open();
            connection.Close();

            return Task.FromResult<(bool, string)>((true, $"Database file '{databasePath}' created successfully."));
        }
        catch (Exception ex)
        {
            return Task.FromResult<(bool, string)>((false, $"Error creating SQLite database: {ex.Message}"));
        }
    }

    #endregion

    #region Common Methods

    public async Task<(bool Success, string Message)> EnsureMigrationTableAsync(string connectionString, string provider)
    {
        try
        {
            if (provider == "SQLite")
            {
                return await EnsureSqliteMigrationTableAsync(connectionString);
            }
            else
            {
                return await EnsureSqlServerMigrationTableAsync(connectionString);
            }
        }
        catch (Exception ex)
        {
            return (false, $"Error creating migration table: {ex.Message}");
        }
    }

    private async Task<(bool Success, string Message)> EnsureSqlServerMigrationTableAsync(string connectionString)
    {
        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        const string sql = @"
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

        using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();

        return (true, "Migration tracking table ready.");
    }

    private async Task<(bool Success, string Message)> EnsureSqliteMigrationTableAsync(string connectionString)
    {
        using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync();

        const string sql = @"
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

        using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();

        return (true, "Migration tracking table ready.");
    }

    public async Task<List<MigrationInfo>> GetMigrationsAsync(string connectionString, string provider)
    {
        var result = new List<MigrationInfo>();
        var appliedMigrations = new Dictionary<string, DateTime>();
        var migrationsPath = GetMigrationsPath(provider);

        // Get applied migrations from database
        try
        {
            if (provider == "SQLite")
            {
                appliedMigrations = await GetAppliedSqliteMigrationsAsync(connectionString);
            }
            else
            {
                appliedMigrations = await GetAppliedSqlServerMigrationsAsync(connectionString);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not read applied migrations from database");
        }

        // Get available migration files
        if (Directory.Exists(migrationsPath))
        {
            var migrationFiles = Directory.GetFiles(migrationsPath, "*.sql")
                .Select(f => new FileInfo(f))
                .OrderBy(f => f.Name)
                .ToList();

            foreach (var file in migrationFiles)
            {
                var migrationNumber = ExtractMigrationNumber(file.Name);
                if (string.IsNullOrEmpty(migrationNumber))
                    continue;

                var migrationName = ExtractMigrationName(file.Name);
                var isApplied = appliedMigrations.ContainsKey(migrationNumber);

                result.Add(new MigrationInfo
                {
                    Version = migrationNumber,
                    Name = migrationName,
                    Description = $"Migration {migrationNumber}: {migrationName}",
                    IsApplied = isApplied,
                    AppliedDate = isApplied ? appliedMigrations[migrationNumber] : null
                });
            }
        }
        else
        {
            _logger.LogWarning("Migrations path not found: {Path}", migrationsPath);
        }

        return result;
    }

    private async Task<Dictionary<string, DateTime>> GetAppliedSqlServerMigrationsAsync(string connectionString)
    {
        var appliedMigrations = new Dictionary<string, DateTime>();

        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        // Check if migration table exists
        using var checkCommand = new SqlCommand(
            "SELECT COUNT(*) FROM sys.tables WHERE name = '__SqlMigrations'",
            connection);
        var tableExists = (int)(await checkCommand.ExecuteScalarAsync() ?? 0) > 0;

        if (tableExists)
        {
            using var command = new SqlCommand("SELECT MigrationNumber, AppliedDate FROM __SqlMigrations", connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                appliedMigrations[reader.GetString(0)] = reader.GetDateTime(1);
            }
        }

        return appliedMigrations;
    }

    private async Task<Dictionary<string, DateTime>> GetAppliedSqliteMigrationsAsync(string connectionString)
    {
        var appliedMigrations = new Dictionary<string, DateTime>();

        using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync();

        // Check if migration table exists
        using var checkCommand = connection.CreateCommand();
        checkCommand.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='__SqlMigrations'";
        var tableExists = Convert.ToInt32(await checkCommand.ExecuteScalarAsync()) > 0;

        if (tableExists)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT MigrationNumber, AppliedDate FROM __SqlMigrations";
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                appliedMigrations[reader.GetString(0)] = reader.GetDateTime(1);
            }
        }

        return appliedMigrations;
    }

    public async Task<(bool Success, string Message)> ApplyMigrationAsync(string connectionString, MigrationInfo migration, string provider)
    {
        try
        {
            var migrationsPath = GetMigrationsPath(provider);
            var migrationFile = Directory.GetFiles(migrationsPath, $"{migration.Version}_*.sql")
                .FirstOrDefault();

            if (migrationFile == null)
            {
                return (false, $"Migration file not found for {migration.Version}");
            }

            var sql = await File.ReadAllTextAsync(migrationFile);
            var hash = CalculateHash(sql);

            if (provider == "SQLite")
            {
                return await ApplySqliteMigrationAsync(connectionString, migration, sql, hash);
            }
            else
            {
                return await ApplySqlServerMigrationAsync(connectionString, migration, sql, hash);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error applying migration {Version}", migration.Version);
            return (false, $"Error applying migration {migration.Version}: {ex.Message}");
        }
    }

    private async Task<(bool Success, string Message)> ApplySqlServerMigrationAsync(
        string connectionString, MigrationInfo migration, string sql, string hash)
    {
        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        // Split SQL by GO statements
        var batches = SplitIntoBatches(sql);

        using var transaction = connection.BeginTransaction();
        try
        {
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch))
                    continue;

                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = batch;
                await command.ExecuteNonQueryAsync();
            }

            stopwatch.Stop();

            // Record the migration
            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = @"
                    INSERT INTO __SqlMigrations
                        (MigrationNumber, MigrationName, AppliedBy, ExecutionTimeMs, ScriptHash)
                    VALUES
                        (@MigrationNumber, @MigrationName, @AppliedBy, @ExecutionTimeMs, @ScriptHash)";

                command.Parameters.AddWithValue("@MigrationNumber", migration.Version);
                command.Parameters.AddWithValue("@MigrationName", migration.Name);
                command.Parameters.AddWithValue("@AppliedBy", "SetupWizard");
                command.Parameters.AddWithValue("@ExecutionTimeMs", stopwatch.ElapsedMilliseconds);
                command.Parameters.AddWithValue("@ScriptHash", hash);

                await command.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();

            return (true, $"Migration {migration.Version} ({migration.Name}) applied successfully in {stopwatch.ElapsedMilliseconds}ms.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private async Task<(bool Success, string Message)> ApplySqliteMigrationAsync(
        string connectionString, MigrationInfo migration, string sql, string hash)
    {
        using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync();

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        using var transaction = connection.BeginTransaction();
        try
        {
            // Execute the migration SQL
            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = sql;
                await command.ExecuteNonQueryAsync();
            }

            stopwatch.Stop();

            // Record the migration
            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = @"
                    INSERT INTO __SqlMigrations
                        (MigrationNumber, MigrationName, AppliedBy, ExecutionTimeMs, ScriptHash)
                    VALUES
                        (@MigrationNumber, @MigrationName, @AppliedBy, @ExecutionTimeMs, @ScriptHash)";

                command.Parameters.AddWithValue("@MigrationNumber", migration.Version);
                command.Parameters.AddWithValue("@MigrationName", migration.Name);
                command.Parameters.AddWithValue("@AppliedBy", "SetupWizard");
                command.Parameters.AddWithValue("@ExecutionTimeMs", stopwatch.ElapsedMilliseconds);
                command.Parameters.AddWithValue("@ScriptHash", hash);

                await command.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();

            return (true, $"Migration {migration.Version} ({migration.Name}) applied successfully in {stopwatch.ElapsedMilliseconds}ms.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    #endregion

    #region Helper Methods

    private List<string> SplitIntoBatches(string sql)
    {
        var pattern = @"^\s*GO\s*$";
        var batches = Regex.Split(sql, pattern, RegexOptions.Multiline | RegexOptions.IgnoreCase)
            .Where(b => !string.IsNullOrWhiteSpace(b))
            .Select(b => b.Trim())
            .ToList();

        return batches;
    }

    private string ExtractMigrationNumber(string fileName)
    {
        var match = Regex.Match(fileName, @"^(\d+)_");
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    private string ExtractMigrationName(string fileName)
    {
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

    #endregion
}
