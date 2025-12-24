using Compliance_Tracker.Data;
using Compliance_Tracker.Middleware;
using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using Compliance_Tracker.Services.Database;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.IO;
using System.Diagnostics;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

// Detect Azure App Service and load specific configuration
var isAzureAppServiceDetected = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID"))
                               || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME"));
if (isAzureAppServiceDetected)
{
    builder.Configuration.AddJsonFile("appsettings.AzureAppService.json", optional: true, reloadOnChange: true);
    
    // For Azure App Service, explicitly override Kestrel to disable HTTPS
    // IMPORTANT: Clear configuration first to prevent loading endpoints from other config files
    builder.WebHost.UseKestrel(options =>
    {
        // Clear all endpoints (removes any from appsettings.json/appsettings.Production.json)
        options.ConfigurationLoader = null;
    });
    
    builder.WebHost.ConfigureKestrel(serverOptions =>
    {
        // Listen only on HTTP port 8080 - Azure handles HTTPS at the platform level
        serverOptions.ListenAnyIP(8080);
    });
}

// Simple helper to install/uninstall the service via sc.exe when running the published EXE
// Usage: MyApp.exe install
//        MyApp.exe uninstall
if (args.Length > 0)
{
    var cmd = args[0].ToLowerInvariant();
    string serviceName = "BedrockAGService"; // change if you want a different service name
    string displayName = "Bedrock AG Compliance Service";

    static int RunProcess(string fileName, string arguments)
    {
        var psi = new ProcessStartInfo(fileName, arguments)
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var proc = Process.Start(psi)!;
        var outText = proc.StandardOutput.ReadToEnd();
        var errText = proc.StandardError.ReadToEnd();
        proc.WaitForExit();
        if (!string.IsNullOrEmpty(outText)) Console.WriteLine(outText);
        if (!string.IsNullOrEmpty(errText)) Console.Error.WriteLine(errText);
        return proc.ExitCode;
    }

    if (cmd == "install" || cmd == "--install")
    {
        var exePath = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName ?? "";
        // sc requires binPath= to be followed by the quoted path
        var binPathArg = "binPath= \"" + exePath + "\"";
        var argsForSc = $"create \"{serviceName}\" {binPathArg} DisplayName= \"{displayName}\" start= auto";
        Console.WriteLine("Installing service: " + serviceName);
        var code = RunProcess("sc.exe", argsForSc);
        Environment.Exit(code);
    }
    else if (cmd == "uninstall" || cmd == "--uninstall" || cmd == "remove")
    {
        Console.WriteLine("Removing service: " + serviceName);
        var code = RunProcess("sc.exe", $"delete \"{serviceName}\"");
        Environment.Exit(code);
    }
}

// STIG SC-13: FIPS 140-2 Cryptography Enforcement
// Note: FIPS compliance checks moved to runtime logging (see appsettings.json for configuration)
// For STIG compliance, enable FIPS mode via Group Policy:
// HKLM\System\CurrentControlSet\Control\Lsa\FipsAlgorithmPolicy\Enabled = 1

// Enable Windows Service support ONLY when running as a service (not under IIS)
// IIS uses its own hosting model via AspNetCoreModuleV2
// Check for APP_POOL_ID environment variable - if present, we're running under IIS
var appPoolId = Environment.GetEnvironmentVariable("APP_POOL_ID");
var isRunningUnderIIS = !string.IsNullOrEmpty(appPoolId);

if (!isRunningUnderIIS && OperatingSystem.IsWindows())
{
    builder.Host.UseWindowsService();
}

// Add services to the container.

// Determine database provider from configuration (default: SQLite)
var databaseProvider = builder.Configuration.GetValue<string>("Database:Provider") ?? "SQLite";
var isSqlServer = string.Equals(databaseProvider, "SqlServer", StringComparison.OrdinalIgnoreCase);

Console.WriteLine($"Database Provider: {databaseProvider}");

// Get the appropriate connection string based on provider
string connectionString;
if (isSqlServer)
{
    connectionString = builder.Configuration.GetConnectionString("SqlServer")
        ?? throw new InvalidOperationException("Connection string 'SqlServer' not found.");
}
else
{
    connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
}

// If running in Azure App Service with SQLite, move DB to writable D:\home\data
var isAzureAppService = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID"))
                      || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME"));
if (isAzureAppService && !isSqlServer)
{
    try
    {
        var csb = new SqliteConnectionStringBuilder(connectionString);
        var dataSource = csb.DataSource ?? "bedrock.db";
        var fileName = Path.GetFileName(dataSource);

        // Use D:\home\data on App Service (HOME env var points to D:\home)
        var home = Environment.GetEnvironmentVariable("HOME") ?? "D:\\home";
        var dataDir = Path.Combine(home, "data");
        Directory.CreateDirectory(dataDir);

        var newPath = Path.Combine(dataDir, fileName);
        csb.DataSource = newPath;
        connectionString = csb.ToString();

        Console.WriteLine($"Adjusted SQLite database path for App Service: {newPath}");

        // Update configuration for SqlMigrationService to use the adjusted connection string
        builder.Configuration["ConnectionStrings:DefaultConnection"] = connectionString;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine("Failed to adjust SQLite path for App Service: " + ex);
    }
}

// Configure Entity Framework with the appropriate provider
builder.Services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
{
    // First check if setup service has a saved connection string (setup wizard flow)
    var setupService = serviceProvider.GetService<ISetupService>();
    var setupConnectionString = setupService?.GetConnectionString();
    var setupProvider = setupService?.GetProvider();

    // Use setup service values if available, otherwise fall back to config
    var config = serviceProvider.GetRequiredService<IConfiguration>();
    var provider = !string.IsNullOrEmpty(setupProvider)
        ? setupProvider
        : config.GetValue<string>("Database:Provider") ?? "SQLite";
    var useSqlServer = string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase);

    if (useSqlServer)
    {
        var sqlServerConnectionString = !string.IsNullOrEmpty(setupConnectionString)
            ? setupConnectionString
            : config.GetConnectionString("SqlServer")
                ?? throw new InvalidOperationException("Connection string 'SqlServer' not found.");
        options.UseSqlServer(sqlServerConnectionString, sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorNumbersToAdd: null);
        });
    }
    else
    {
        var sqliteConnectionString = !string.IsNullOrEmpty(setupConnectionString)
            ? setupConnectionString
            : config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
        options.UseSqlite(sqliteConnectionString);
    }
});

// Register the appropriate migration service based on provider
if (isSqlServer)
{
    builder.Services.AddScoped<ISqlMigrationService, SqlServerMigrationService>();
}
else
{
    builder.Services.AddScoped<ISqlMigrationService, SqliteMigrationService>();
}

// Configure ASP.NET Core Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Password settings (STIG IA-5(1) base requirements)
    // Note: Custom validator enforces role-based lengths (15 for privileged, 8 for standard)
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 8; // Minimum - custom validator enforces higher for privileged users

    // Lockout settings (STIG IA-5(1))
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    // User settings
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedEmail = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders()
.AddPasswordValidator<Compliance_Tracker.Services.Validators.CustomPasswordValidator>(); // STIG IA-5(1) - Custom validation

// Configure application cookie with security settings
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(4);
    options.SlidingExpiration = true;

    // Security settings
    options.Cookie.HttpOnly = true;
    // Azure App Service handles TLS termination at the load balancer level
    options.Cookie.SecurePolicy = isAzureAppService ? CookieSecurePolicy.None : CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.IsEssential = true;
});

// Configure Active Directory settings
builder.Services.Configure<ActiveDirectorySettings>(
    builder.Configuration.GetSection("ActiveDirectory"));

// Register application services
builder.Services.AddScoped<CCIXmlParserService>();
builder.Services.AddScoped<XCCDFParserService>();
builder.Services.AddScoped<ChecklistParserService>();
builder.Services.AddSingleton<ImportProgressService>(); // Singleton to maintain progress state across requests
builder.Services.AddScoped<ActiveDirectoryService>();
builder.Services.AddScoped<PasswordPolicyService>(); // STIG IA-5(1) - Password policy management
builder.Services.AddScoped<FileValidationService>(); // Evidence Locker - File validation
builder.Services.AddScoped<FileStorageService>(); // Evidence Locker - File storage
builder.Services.AddScoped<ReportGenerationService>(); // Report Center - Report generation
builder.Services.AddScoped<SqlMigrationService>(); // SQL migration runner
builder.Services.AddScoped<ITeamAuthorizationService, TeamAuthorizationService>(); // Team-based authorization
builder.Services.AddScoped<BenchmarkImportService>(); // STIG Benchmark import with version tracking
builder.Services.AddScoped<IBannerService, BannerService>(); // Banner System - Classification and warning banners
builder.Services.AddScoped<ImportAnalysisService>(); // Import protection analysis for STP/POAM
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>(); // RMF/Compliance Analytics Dashboard

// Register Setup Wizard services
builder.Services.AddSingleton<ISetupService, SetupService>();
builder.Services.AddScoped<IDatabaseSetupService, DatabaseSetupService>();
builder.Services.AddSingleton<IDatabaseHealthService, DatabaseHealthService>();

// STIG SC-8: Configure HSTS with 1-year max-age (STIG requirement)
// Skip HSTS for Azure App Service since TLS termination happens at the Azure load balancer
if (!isAzureAppService)
{
    builder.Services.AddHsts(options =>
    {
        options.MaxAge = TimeSpan.FromDays(365);
        options.IncludeSubDomains = true;
        options.Preload = true; // Allow HSTS preloading
    });
}

builder.Services.AddControllersWithViews();

// Add SignalR for real-time messaging
builder.Services.AddSignalR();

// Ensure WebRootPath points to the project's wwwroot (avoid hardcoded absolute paths)
var webRootPath = Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
if (!Directory.Exists(webRootPath))
{
    Directory.CreateDirectory(webRootPath);
}
builder.Environment.WebRootPath = webRootPath;

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var sqlMigrationService = scope.ServiceProvider.GetRequiredService<SqlMigrationService>();
    var setupService = scope.ServiceProvider.GetRequiredService<ISetupService>();

    try
    {
        // Check if setup is complete before attempting auto-migration
        var isSetupComplete = setupService.IsSetupComplete();

        if (!isSetupComplete)
        {
            logger.LogInformation("Setup is not complete. Skipping auto-migration. Please complete setup wizard at /Setup");
        }
        else
        {
            // Apply SQL migrations automatically (unless SKIP_AUTO_MIGRATE=true)
            logger.LogInformation("Applying SQL migrations...");
            if (!string.Equals(Environment.GetEnvironmentVariable("SKIP_AUTO_MIGRATE"), "true", StringComparison.OrdinalIgnoreCase))
            {
                await sqlMigrationService.ApplyMigrationsAsync();
                logger.LogInformation("SQL migrations applied successfully");
            }
            else
            {
                logger.LogWarning("Automatic SQL migrations are disabled (SKIP_AUTO_MIGRATE=true)");
            }

            // Record application version after successful migration
            var assembly = System.Reflection.Assembly.GetExecutingAssembly();
            var version = assembly.GetName().Version?.ToString() ?? "1.0.0.0";
            var informationalVersionAttr = System.Reflection.CustomAttributeExtensions.GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>(assembly);
            var informationalVersion = informationalVersionAttr?.InformationalVersion ?? version;

            // Get latest SQL migration from tracking table using the migration service interface
            var migrationService = scope.ServiceProvider.GetRequiredService<ISqlMigrationService>();
            string latestMigration;
            try
            {
                latestMigration = await migrationService.GetLatestMigrationNumberAsync();
            }
            catch
            {
                latestMigration = "None (migration tracking table not found)";
            }

            // Check if this version has already been recorded as current
            var existingVersion = db.ApplicationVersions
                .FirstOrDefault(v => v.Version == informationalVersion && v.IsCurrent);

            if (existingVersion == null)
            {
                logger.LogInformation("Recording new application version: {Version}", informationalVersion);

                // Mark all previous versions as not current
                var previousVersions = db.ApplicationVersions.Where(v => v.IsCurrent).ToList();
                foreach (var pv in previousVersions)
                {
                    pv.IsCurrent = false;
                }

                // Detect installation type
                var installationType = Compliance_Tracker.Models.InstallationType.IIS;
                if (Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true")
                {
                    installationType = Compliance_Tracker.Models.InstallationType.Docker;
                }
                else if (System.Diagnostics.Process.GetCurrentProcess().ProcessName.Contains("BedrockAG"))
                {
                    installationType = Compliance_Tracker.Models.InstallationType.WindowsService;
                }

                // Count SQL migrations using the migration service interface
                int migrationCount = 0;
                try
                {
                    migrationCount = await migrationService.GetMigrationCountAsync();
                }
                catch { }

                // Add new version record
                db.ApplicationVersions.Add(new Compliance_Tracker.Models.ApplicationVersion
                {
                    Version = informationalVersion,
                    DeployedDate = DateTime.UtcNow,
                    DeployedBy = "System",
                    MigrationVersion = latestMigration,
                    BuildNumber = version,
                    IsCurrent = true,
                    InstallationType = installationType,
                    ReleaseNotes = $"Application version {informationalVersion} deployed with {migrationCount} SQL migrations applied."
                });

                db.SaveChanges();
                logger.LogInformation("Application version recorded: {Version}, Migration: {Migration}", informationalVersion, latestMigration);
            }
            else
            {
                logger.LogInformation("Application version {Version} already recorded as current", informationalVersion);
            }
        } // end isSetupComplete
    }
    catch (Exception ex)
    {
        // Log error and write detailed trace to disk to aid diagnostics on App Service (Kudu)
        logger.LogError(ex, "Error during database migration or version tracking");
        try
        {
            var logsFolder = Path.Combine(builder.Environment.ContentRootPath, "wwwroot", "logs");
            Directory.CreateDirectory(logsFolder);
            var dumpFile = Path.Combine(logsFolder, $"startup_error_{DateTime.UtcNow:yyyyMMdd_HHmmss}.log");
            File.WriteAllText(dumpFile, ex.ToString());
            Console.Error.WriteLine($"Startup exception written to: {dumpFile}");
        }
        catch { /* best-effort only */ }

        // Do not rethrow to allow the process to start so ANCM/out-of-process can produce stdout logs for further diagnosis
    }
}

// Configure forwarded headers for Azure App Service (must be early in pipeline)
if (isAzureAppService)
{
    app.UseForwardedHeaders(new ForwardedHeadersOptions
    {
        ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
        // Azure App Service uses dynamic IPs for load balancers, so we trust all proxies in this environment
        KnownNetworks = { },
        KnownProxies = { }
    });
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment() && !isAzureAppService)
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

if (!isAzureAppService)
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

// Add security headers
app.UseSecurityHeaders();

app.UseRouting();

// Authentication and Authorization must be between UseRouting and UseEndpoints
app.UseAuthentication();
app.UseAuthorization();

// Custom middleware for setup check
app.UseSetupCheck();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Map SignalR hub for real-time messaging
app.MapHub<Compliance_Tracker.Hubs.MessageHub>("/messageHub");

app.Run();
