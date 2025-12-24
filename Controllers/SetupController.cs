using Compliance_Tracker.Constants;
using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Compliance_Tracker.Controllers;

[AllowAnonymous]
public class SetupController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ISetupService _setupService;
    private readonly IDatabaseSetupService _databaseSetupService;
    private readonly IDatabaseHealthService _healthService;
    private readonly IWebHostEnvironment _environment;

    public SetupController(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        SignInManager<ApplicationUser> signInManager,
        ISetupService setupService,
        IDatabaseSetupService databaseSetupService,
        IDatabaseHealthService healthService,
        IWebHostEnvironment environment)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _signInManager = signInManager;
        _setupService = setupService;
        _databaseSetupService = databaseSetupService;
        _healthService = healthService;
        _environment = environment;
    }

    public IActionResult Index()
    {
        if (_setupService.IsSetupComplete())
        {
            return RedirectToAction("Index", "Home");
        }

        return View();
    }

    public IActionResult Database()
    {
        if (_setupService.IsSetupComplete())
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new SetupDatabaseViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TestConnection([FromBody] SetupDatabaseViewModel model)
    {
        if (model.Provider == "SQLite")
        {
            // For SQLite, just verify the path is valid
            var dbPath = model.DatabasePath;
            if (!Path.IsPathRooted(dbPath))
            {
                dbPath = Path.Combine(_environment.ContentRootPath, dbPath);
            }

            var directory = Path.GetDirectoryName(dbPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                return Json(new { success = false, message = $"Directory does not exist: {directory}" });
            }

            // Test creating/opening the database
            var connectionString = $"Data Source={dbPath}";
            var result = await _databaseSetupService.TestSqliteConnectionAsync(connectionString);
            return Json(new { success = result.Success, message = result.Message });
        }
        else
        {
            // SQL Server
            var masterConnectionString = model.BuildMasterConnectionString();
            var result = await _databaseSetupService.TestMasterConnectionAsync(masterConnectionString);
            return Json(new { success = result.Success, message = result.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDatabase([FromBody] SetupDatabaseViewModel model)
    {
        if (model.Provider == "SQLite")
        {
            // SQLite setup
            var dbPath = model.DatabasePath;
            if (!Path.IsPathRooted(dbPath))
            {
                dbPath = Path.Combine(_environment.ContentRootPath, dbPath);
            }

            // Create the database file
            var createResult = await _databaseSetupService.CreateSqliteDatabaseAsync(dbPath);
            if (!createResult.Success)
            {
                return Json(new { success = false, message = createResult.Message });
            }

            var connectionString = $"Data Source={dbPath}";

            // Test the connection
            var testResult = await _databaseSetupService.TestSqliteConnectionAsync(connectionString);
            if (!testResult.Success)
            {
                return Json(new { success = false, message = testResult.Message });
            }

            // Save the connection string with provider
            _setupService.SaveConnectionString(connectionString, "SQLite");

            return Json(new { success = true, message = "SQLite database configured successfully." });
        }
        else
        {
            // SQL Server setup
            var masterConnectionString = model.BuildMasterConnectionString();
            var testResult = await _databaseSetupService.TestMasterConnectionAsync(masterConnectionString);

            if (!testResult.Success)
            {
                return Json(new { success = false, message = testResult.Message });
            }

            // Check if database exists, create if not
            var existsResult = await _databaseSetupService.DatabaseExistsAsync(masterConnectionString, model.DatabaseName);

            if (!existsResult.Success)
            {
                var createResult = await _databaseSetupService.CreateDatabaseAsync(masterConnectionString, model.DatabaseName);
                if (!createResult.Success)
                {
                    return Json(new { success = false, message = createResult.Message });
                }
            }

            // Test connection to the actual database
            var connectionString = model.BuildConnectionString();
            var dbTestResult = await _databaseSetupService.TestConnectionAsync(connectionString);

            if (!dbTestResult.Success)
            {
                return Json(new { success = false, message = dbTestResult.Message });
            }

            // Save the connection string with provider
            _setupService.SaveConnectionString(connectionString, "SqlServer");

            return Json(new { success = true, message = "SQL Server database configured successfully." });
        }
    }

    public IActionResult Migrations()
    {
        if (_setupService.IsSetupComplete())
        {
            return RedirectToAction("Index", "Home");
        }

        var status = _setupService.GetStatus();
        if (!status.DatabaseConfigured)
        {
            return RedirectToAction(nameof(Database));
        }

        return View();
    }

    [HttpGet]
    public async Task<IActionResult> GetMigrations()
    {
        var connectionString = _setupService.GetConnectionString();
        var provider = _setupService.GetProvider();

        if (string.IsNullOrEmpty(connectionString))
        {
            return Json(new { success = false, message = "Database not configured." });
        }

        // Ensure migration table exists
        await _databaseSetupService.EnsureMigrationTableAsync(connectionString, provider);

        var migrations = await _databaseSetupService.GetMigrationsAsync(connectionString, provider);

        return Json(new
        {
            success = true,
            migrations = migrations,
            totalMigrations = migrations.Count,
            appliedMigrations = migrations.Count(m => m.IsApplied),
            pendingMigrations = migrations.Count(m => !m.IsApplied),
            provider = provider
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyMigration([FromBody] MigrationInfo migration)
    {
        var connectionString = _setupService.GetConnectionString();
        var provider = _setupService.GetProvider();

        if (string.IsNullOrEmpty(connectionString))
        {
            return Json(new { success = false, message = "Database not configured." });
        }

        var result = await _databaseSetupService.ApplyMigrationAsync(connectionString, migration, provider);

        return Json(new { success = result.Success, message = result.Message });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult MarkMigrationsComplete()
    {
        var status = _setupService.GetStatus();
        status.MigrationsApplied = true;
        _setupService.SaveStatus(status);

        return Json(new { success = true, message = "Migrations marked as complete." });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyAllMigrations()
    {
        var connectionString = _setupService.GetConnectionString();
        var provider = _setupService.GetProvider();

        if (string.IsNullOrEmpty(connectionString))
        {
            return Json(new { success = false, message = "Database not configured." });
        }

        // Ensure migration table exists
        var tableResult = await _databaseSetupService.EnsureMigrationTableAsync(connectionString, provider);
        if (!tableResult.Success)
        {
            return Json(new { success = false, message = tableResult.Message });
        }

        var migrations = await _databaseSetupService.GetMigrationsAsync(connectionString, provider);
        var pendingMigrations = migrations.Where(m => !m.IsApplied).ToList();
        var results = new List<object>();

        foreach (var migration in pendingMigrations)
        {
            var result = await _databaseSetupService.ApplyMigrationAsync(connectionString, migration, provider);
            results.Add(new
            {
                version = migration.Version,
                name = migration.Name,
                success = result.Success,
                message = result.Message
            });

            if (!result.Success)
            {
                return Json(new { success = false, message = result.Message, results });
            }
        }

        // Update status
        var status = _setupService.GetStatus();
        status.MigrationsApplied = true;
        _setupService.SaveStatus(status);

        return Json(new { success = true, message = "All migrations applied successfully.", results });
    }

    public IActionResult Admin()
    {
        if (_setupService.IsSetupComplete())
        {
            return RedirectToAction("Index", "Home");
        }

        var status = _setupService.GetStatus();
        if (!status.MigrationsApplied)
        {
            return RedirectToAction(nameof(Migrations));
        }

        return View(new SetupAdminViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Admin(SetupAdminViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            // Create all roles first
            foreach (var roleName in Roles.AllRoles)
            {
                if (!await _roleManager.RoleExistsAsync(roleName))
                {
                    await _roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }

            // Check if user already exists
            var existingUser = await _userManager.FindByNameAsync(model.Username);
            if (existingUser != null)
            {
                ModelState.AddModelError("", "A user with this username already exists.");
                return View(model);
            }

            var existingEmail = await _userManager.FindByEmailAsync(model.Email);
            if (existingEmail != null)
            {
                ModelState.AddModelError("", "A user with this email already exists.");
                return View(model);
            }

            // Create admin user
            var user = new ApplicationUser
            {
                UserName = model.Username,
                Email = model.Email,
                FirstName = model.FirstName ?? "",
                LastName = model.LastName ?? "",
                EmailConfirmed = true,
                IsActive = true,
                CreatedDate = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                // Assign Admin role
                await _userManager.AddToRoleAsync(user, Roles.Admin);

                // Update status
                var status = _setupService.GetStatus();
                status.AdminCreated = true;
                _setupService.SaveStatus(status);

                return RedirectToAction(nameof(Complete));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"An error occurred during setup: {ex.Message}");
        }

        return View(model);
    }

    public IActionResult Complete()
    {
        if (_setupService.IsSetupComplete())
        {
            return RedirectToAction("Index", "Home");
        }

        var status = _setupService.GetStatus();
        if (!status.AdminCreated)
        {
            return RedirectToAction(nameof(Admin));
        }

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult FinishSetup()
    {
        _setupService.MarkSetupComplete();

        // Start background health monitoring now that setup is complete
        _healthService.StartBackgroundMonitoring();

        return RedirectToAction("Index", "Home");
    }

    public IActionResult Reset()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetDatabase([FromBody] ResetDatabaseRequest request)
    {
        if (string.IsNullOrEmpty(request?.MasterConnectionString) || string.IsNullOrEmpty(request?.DatabaseName))
        {
            return Json(new { success = false, message = "Master connection string and database name are required." });
        }

        try
        {
            // Test master connection first
            var testResult = await _databaseSetupService.TestMasterConnectionAsync(request.MasterConnectionString);
            if (!testResult.Success)
            {
                return Json(new { success = false, message = $"Cannot connect to master: {testResult.Message}" });
            }

            // Check if database exists before trying to drop
            var existsResult = await _databaseSetupService.DatabaseExistsAsync(request.MasterConnectionString, request.DatabaseName);

            if (existsResult.Success)
            {
                // Drop the database if it exists
                var dropResult = await _databaseSetupService.DropDatabaseAsync(request.MasterConnectionString, request.DatabaseName);
                if (!dropResult.Success)
                {
                    return Json(new { success = false, message = dropResult.Message });
                }
            }

            // Always clear setup status, even if database was already dropped
            _setupService.ClearSetup();

            var message = existsResult.Success
                ? $"Database '{request.DatabaseName}' has been dropped successfully. Setup has been reset."
                : $"Database '{request.DatabaseName}' was not found (already dropped). Setup has been reset.";

            return Json(new { success = true, message });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ClearSetupOnly()
    {
        try
        {
            _setupService.ClearSetup();
            return Json(new { success = true, message = "Setup files cleared successfully. Redirecting to setup wizard..." });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    [HttpGet]
    public IActionResult CheckSetupRequired()
    {
        var setupRequired = !_setupService.IsSetupComplete();
        return Json(new { setupRequired });
    }

    [HttpGet]
    [Route("api/status")]
    public async Task<IActionResult> GetStatus()
    {
        var status = await _healthService.ValidateStartupAsync();
        return Json(status);
    }

    #region Admin Migrations Management

    /// <summary>
    /// Admin-accessible migrations management page (available after setup is complete)
    /// </summary>
    [Authorize(Roles = "Admin")]
    public IActionResult ManageMigrations()
    {
        return View();
    }

    /// <summary>
    /// Get migrations for admin management page
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAdminMigrations()
    {
        var connectionString = _setupService.GetConnectionString();
        var provider = _setupService.GetProvider();

        if (string.IsNullOrEmpty(connectionString))
        {
            return Json(new { success = false, message = "Database not configured." });
        }

        try
        {
            // Ensure migration table exists
            await _databaseSetupService.EnsureMigrationTableAsync(connectionString, provider);

            var migrations = await _databaseSetupService.GetMigrationsAsync(connectionString, provider);

            return Json(new
            {
                success = true,
                migrations = migrations,
                totalMigrations = migrations.Count,
                appliedMigrations = migrations.Count(m => m.IsApplied),
                pendingMigrations = migrations.Count(m => !m.IsApplied),
                provider = provider
            });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = $"Error loading migrations: {ex.Message}" });
        }
    }

    /// <summary>
    /// Apply a single migration from admin page
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyAdminMigration([FromBody] MigrationInfo migration)
    {
        var connectionString = _setupService.GetConnectionString();
        var provider = _setupService.GetProvider();

        if (string.IsNullOrEmpty(connectionString))
        {
            return Json(new { success = false, message = "Database not configured." });
        }

        var result = await _databaseSetupService.ApplyMigrationAsync(connectionString, migration, provider);

        return Json(new { success = result.Success, message = result.Message });
    }

    /// <summary>
    /// Apply all pending migrations from admin page
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyAllAdminMigrations()
    {
        var connectionString = _setupService.GetConnectionString();
        var provider = _setupService.GetProvider();

        if (string.IsNullOrEmpty(connectionString))
        {
            return Json(new { success = false, message = "Database not configured." });
        }

        // Ensure migration table exists
        var tableResult = await _databaseSetupService.EnsureMigrationTableAsync(connectionString, provider);
        if (!tableResult.Success)
        {
            return Json(new { success = false, message = tableResult.Message });
        }

        var migrations = await _databaseSetupService.GetMigrationsAsync(connectionString, provider);
        var pendingMigrations = migrations.Where(m => !m.IsApplied).ToList();
        var results = new List<object>();

        foreach (var migration in pendingMigrations)
        {
            var result = await _databaseSetupService.ApplyMigrationAsync(connectionString, migration, provider);
            results.Add(new
            {
                version = migration.Version,
                name = migration.Name,
                success = result.Success,
                message = result.Message
            });

            if (!result.Success)
            {
                return Json(new { success = false, message = result.Message, results });
            }
        }

        return Json(new { success = true, message = "All migrations applied successfully.", results });
    }

    #endregion
}
