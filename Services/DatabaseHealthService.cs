using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Compliance_Tracker.Services;

public class DatabaseHealthStatus
{
    public bool IsConnected { get; set; }
    public string StatusMessage { get; set; } = string.Empty;
    public DateTime LastChecked { get; set; }
    public TimeSpan? ResponseTime { get; set; }
    public string ServerVersion { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
    public string ServerName { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
}

public class StartupStatus
{
    public bool SetupRequired { get; set; }
    public bool DatabaseConnected { get; set; }
    public bool MigrationsValid { get; set; }
    public bool IsReady { get; set; }
    public string StatusMessage { get; set; } = string.Empty;
    public List<StartupCheck> Checks { get; set; } = new();
}

public class StartupCheck
{
    public string Name { get; set; } = string.Empty;
    public bool Passed { get; set; }
    public string Message { get; set; } = string.Empty;
    public int Order { get; set; }
}

public interface IDatabaseHealthService
{
    Task<DatabaseHealthStatus> CheckHealthAsync();
    Task<StartupStatus> ValidateStartupAsync();
    DatabaseHealthStatus GetCachedStatus();
    void StartBackgroundMonitoring();
    void StopBackgroundMonitoring();
}

public class DatabaseHealthService : IDatabaseHealthService, IDisposable
{
    private readonly ISetupService _setupService;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DatabaseHealthService> _logger;
    private DatabaseHealthStatus _cachedStatus;
    private Timer? _monitorTimer;
    private readonly object _lock = new();
    private bool _isMonitoring;

    public DatabaseHealthService(
        ISetupService setupService,
        IServiceScopeFactory scopeFactory,
        ILogger<DatabaseHealthService> logger)
    {
        _setupService = setupService;
        _scopeFactory = scopeFactory;
        _logger = logger;
        _cachedStatus = new DatabaseHealthStatus
        {
            IsConnected = false,
            StatusMessage = "Not checked yet",
            LastChecked = DateTime.MinValue
        };
    }

    public async Task<DatabaseHealthStatus> CheckHealthAsync()
    {
        var status = new DatabaseHealthStatus
        {
            LastChecked = DateTime.UtcNow
        };

        var connectionString = _setupService.GetConnectionString();
        var provider = _setupService.GetProvider();
        status.Provider = provider;

        if (string.IsNullOrEmpty(connectionString))
        {
            status.IsConnected = false;
            status.StatusMessage = "Database not configured";
            UpdateCache(status);
            return status;
        }

        try
        {
            var startTime = DateTime.UtcNow;

            if (provider == "SQLite")
            {
                status = await CheckSqliteHealthAsync(connectionString, status, startTime);
            }
            else
            {
                status = await CheckSqlServerHealthAsync(connectionString, status, startTime);
            }

            _logger.LogDebug("Database health check passed. Response time: {ResponseTime}ms",
                status.ResponseTime?.TotalMilliseconds ?? 0);
        }
        catch (Exception ex)
        {
            status.IsConnected = false;
            status.StatusMessage = $"Connection failed: {ex.Message}";
            _logger.LogWarning(ex, "Database health check failed");
        }

        UpdateCache(status);
        return status;
    }

    private async Task<DatabaseHealthStatus> CheckSqliteHealthAsync(string connectionString, DatabaseHealthStatus status, DateTime startTime)
    {
        using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync();

        status.ResponseTime = DateTime.UtcNow - startTime;
        status.ServerVersion = connection.ServerVersion;

        // Extract database name from connection string
        var builder = new SqliteConnectionStringBuilder(connectionString);
        status.DatabaseName = Path.GetFileName(builder.DataSource);
        status.ServerName = "SQLite (Local)";

        // Quick health check query
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1";
        await command.ExecuteScalarAsync();

        status.IsConnected = true;
        status.StatusMessage = "Connected";

        return status;
    }

    private async Task<DatabaseHealthStatus> CheckSqlServerHealthAsync(string connectionString, DatabaseHealthStatus status, DateTime startTime)
    {
        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        status.ResponseTime = DateTime.UtcNow - startTime;
        status.ServerVersion = connection.ServerVersion;
        status.DatabaseName = connection.Database;
        status.ServerName = connection.DataSource;

        // Quick health check query
        using var command = new SqlCommand("SELECT 1", connection);
        await command.ExecuteScalarAsync();

        status.IsConnected = true;
        status.StatusMessage = "Connected";

        return status;
    }

    public async Task<StartupStatus> ValidateStartupAsync()
    {
        var status = new StartupStatus();
        var checks = new List<StartupCheck>();
        var provider = _setupService.GetProvider();

        // Check 1: Setup completion
        var setupCheck = new StartupCheck
        {
            Name = "Setup Status",
            Order = 1
        };

        if (!_setupService.IsSetupComplete())
        {
            setupCheck.Passed = false;
            setupCheck.Message = "Initial setup required";
            status.SetupRequired = true;
            checks.Add(setupCheck);

            status.Checks = checks;
            status.IsReady = false;
            status.StatusMessage = "Setup required";
            return status;
        }

        setupCheck.Passed = true;
        setupCheck.Message = "Setup completed";
        checks.Add(setupCheck);

        // Check 2: Database connection
        var connectionCheck = new StartupCheck
        {
            Name = "Database Connection",
            Order = 2
        };

        var connectionString = _setupService.GetConnectionString();

        if (string.IsNullOrEmpty(connectionString))
        {
            connectionCheck.Passed = false;
            connectionCheck.Message = "Connection string not configured";
            checks.Add(connectionCheck);

            status.Checks = checks;
            status.IsReady = false;
            status.StatusMessage = "Database configuration missing";
            return status;
        }

        var healthStatus = await CheckHealthAsync();
        status.DatabaseConnected = healthStatus.IsConnected;

        if (!healthStatus.IsConnected)
        {
            connectionCheck.Passed = false;
            connectionCheck.Message = healthStatus.StatusMessage;
            checks.Add(connectionCheck);

            status.Checks = checks;
            status.IsReady = false;
            status.StatusMessage = "Database connection failed";
            return status;
        }

        connectionCheck.Passed = true;
        connectionCheck.Message = $"Connected to {healthStatus.DatabaseName} ({provider})";
        checks.Add(connectionCheck);

        // Check 3: Migrations
        var migrationCheck = new StartupCheck
        {
            Name = "Database Schema",
            Order = 3
        };

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var databaseSetupService = scope.ServiceProvider.GetRequiredService<IDatabaseSetupService>();
            var migrations = await databaseSetupService.GetMigrationsAsync(connectionString, provider);
            var pendingMigrations = migrations.Count(m => !m.IsApplied);

            if (pendingMigrations > 0)
            {
                migrationCheck.Passed = false;
                migrationCheck.Message = $"{pendingMigrations} pending migration(s)";
                status.MigrationsValid = false;
            }
            else
            {
                migrationCheck.Passed = true;
                migrationCheck.Message = $"All {migrations.Count} migrations applied";
                status.MigrationsValid = true;
            }
        }
        catch (Exception ex)
        {
            migrationCheck.Passed = false;
            migrationCheck.Message = $"Error checking migrations: {ex.Message}";
            status.MigrationsValid = false;
        }

        checks.Add(migrationCheck);

        // Check 4: Admin user exists
        var adminCheck = new StartupCheck
        {
            Name = "Administrator Account",
            Order = 4
        };

        try
        {
            if (provider == "SQLite")
            {
                adminCheck = await CheckSqliteAdminAsync(connectionString, adminCheck);
            }
            else
            {
                adminCheck = await CheckSqlServerAdminAsync(connectionString, adminCheck);
            }
        }
        catch (Exception ex)
        {
            adminCheck.Passed = false;
            adminCheck.Message = $"Error checking admins: {ex.Message}";
        }

        checks.Add(adminCheck);

        // Final status
        status.Checks = checks.OrderBy(c => c.Order).ToList();
        status.IsReady = checks.All(c => c.Passed);
        status.StatusMessage = status.IsReady ? "System ready" : "System has issues";

        return status;
    }

    private async Task<StartupCheck> CheckSqliteAdminAsync(string connectionString, StartupCheck adminCheck)
    {
        using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT COUNT(*)
            FROM AspNetUsers u
            INNER JOIN AspNetUserRoles ur ON u.Id = ur.UserId
            INNER JOIN AspNetRoles r ON ur.RoleId = r.Id
            WHERE r.Name = 'Admin' AND u.IsActive = 1";

        var adminCount = Convert.ToInt32(await command.ExecuteScalarAsync() ?? 0);

        if (adminCount > 0)
        {
            adminCheck.Passed = true;
            adminCheck.Message = $"{adminCount} active administrator(s)";
        }
        else
        {
            adminCheck.Passed = false;
            adminCheck.Message = "No active administrators found";
        }

        return adminCheck;
    }

    private async Task<StartupCheck> CheckSqlServerAdminAsync(string connectionString, StartupCheck adminCheck)
    {
        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        using var command = new SqlCommand(@"
            SELECT COUNT(*)
            FROM AspNetUsers u
            INNER JOIN AspNetUserRoles ur ON u.Id = ur.UserId
            INNER JOIN AspNetRoles r ON ur.RoleId = r.Id
            WHERE r.Name = 'Admin' AND u.IsActive = 1", connection);

        var adminCount = (int)(await command.ExecuteScalarAsync() ?? 0);

        if (adminCount > 0)
        {
            adminCheck.Passed = true;
            adminCheck.Message = $"{adminCount} active administrator(s)";
        }
        else
        {
            adminCheck.Passed = false;
            adminCheck.Message = "No active administrators found";
        }

        return adminCheck;
    }

    public DatabaseHealthStatus GetCachedStatus()
    {
        lock (_lock)
        {
            return _cachedStatus;
        }
    }

    public void StartBackgroundMonitoring()
    {
        if (_isMonitoring) return;

        _isMonitoring = true;
        _monitorTimer = new Timer(async _ =>
        {
            try
            {
                await CheckHealthAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in background health monitoring");
            }
        }, null, TimeSpan.Zero, TimeSpan.FromSeconds(30));

        _logger.LogInformation("Database health monitoring started");
    }

    public void StopBackgroundMonitoring()
    {
        _monitorTimer?.Dispose();
        _monitorTimer = null;
        _isMonitoring = false;
        _logger.LogInformation("Database health monitoring stopped");
    }

    private void UpdateCache(DatabaseHealthStatus status)
    {
        lock (_lock)
        {
            _cachedStatus = status;
        }
    }

    public void Dispose()
    {
        StopBackgroundMonitoring();
    }
}
