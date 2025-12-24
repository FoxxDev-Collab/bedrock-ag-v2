using Compliance_Tracker.Models;
using Compliance_Tracker.Constants;
using Compliance_Tracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Compliance_Tracker.Controllers;

[Authorize(Roles = Roles.Admin)]
public class ActiveDirectoryController : Controller
{
    private readonly IConfiguration _configuration;
    private readonly IOptionsMonitor<ActiveDirectorySettings> _adSettings;
    private readonly ActiveDirectoryService _adService;
    private readonly ILogger<ActiveDirectoryController> _logger;
    private readonly IWebHostEnvironment _environment;

    public ActiveDirectoryController(
        IConfiguration configuration,
        IOptionsMonitor<ActiveDirectorySettings> adSettings,
        ActiveDirectoryService adService,
        ILogger<ActiveDirectoryController> logger,
        IWebHostEnvironment environment)
    {
        _configuration = configuration;
        _adSettings = adSettings;
        _adService = adService;
        _logger = logger;
        _environment = environment;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var currentSettings = _adSettings.CurrentValue;
        var viewModel = ActiveDirectoryConfigViewModel.FromSettings(currentSettings);

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ActiveDirectoryConfigViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Index", model);
        }

        try
        {
            // Convert view model to settings
            var settings = model.ToSettings();

            // STIG IA-5(1) & CWE-90: Validate LDAP settings to prevent injection attacks
            // This validation ensures BaseDN and search filters follow proper LDAP syntax
            // and prevents malicious admin users from injecting LDAP filter syntax
            if (!settings.IsValid())
            {
                _logger.LogWarning("SECURITY: Active Directory configuration validation failed for user {User}. " +
                    "Potential LDAP injection attempt detected in configuration values.", User.Identity?.Name);

                ModelState.AddModelError(string.Empty,
                    "Invalid Active Directory configuration. Please ensure BaseDN follows proper LDAP DN format " +
                    "(e.g., DC=example,DC=com) and search filters contain valid LDAP syntax with exactly one {0} placeholder.");
                return View("Index", model);
            }

            // Save to appsettings.Production.json
            var configPath = Path.Combine(_environment.ContentRootPath, "appsettings.Production.json");

            if (!System.IO.File.Exists(configPath))
            {
                // Create if doesn't exist
                var newConfig = new
                {
                    ActiveDirectory = settings
                };
                await System.IO.File.WriteAllTextAsync(configPath, JsonSerializer.Serialize(newConfig, new JsonSerializerOptions { WriteIndented = true }));
            }
            else
            {
                // Read existing config
                var jsonString = await System.IO.File.ReadAllTextAsync(configPath);
                var jsonDoc = JsonDocument.Parse(jsonString);
                var root = jsonDoc.RootElement;

                // Build new JSON with updated AD settings
                using var stream = new MemoryStream();
                using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
                {
                    writer.WriteStartObject();

                    // Copy all existing properties except ActiveDirectory
                    foreach (var property in root.EnumerateObject())
                    {
                        if (property.Name != "ActiveDirectory")
                        {
                            property.WriteTo(writer);
                        }
                    }

                    // Add updated ActiveDirectory section
                    writer.WritePropertyName("ActiveDirectory");
                    JsonSerializer.Serialize(writer, settings, new JsonSerializerOptions { WriteIndented = true });

                    writer.WriteEndObject();
                }

                // Write back to file
                var updatedJson = System.Text.Encoding.UTF8.GetString(stream.ToArray());
                await System.IO.File.WriteAllTextAsync(configPath, updatedJson);
            }

            // Also update appsettings.json for development
            var devConfigPath = Path.Combine(_environment.ContentRootPath, "appsettings.json");
            if (System.IO.File.Exists(devConfigPath))
            {
                var jsonString = await System.IO.File.ReadAllTextAsync(devConfigPath);
                var jsonDoc = JsonDocument.Parse(jsonString);
                var root = jsonDoc.RootElement;

                using var stream = new MemoryStream();
                using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
                {
                    writer.WriteStartObject();

                    foreach (var property in root.EnumerateObject())
                    {
                        if (property.Name != "ActiveDirectory")
                        {
                            property.WriteTo(writer);
                        }
                    }

                    writer.WritePropertyName("ActiveDirectory");
                    JsonSerializer.Serialize(writer, settings, new JsonSerializerOptions { WriteIndented = true });

                    writer.WriteEndObject();
                }

                var updatedJson = System.Text.Encoding.UTF8.GetString(stream.ToArray());
                await System.IO.File.WriteAllTextAsync(devConfigPath, updatedJson);
            }

            _logger.LogInformation("Active Directory configuration updated by {User}", User.Identity?.Name);

            TempData["SuccessMessage"] = "Active Directory configuration saved successfully. Please restart the application for changes to take effect.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving Active Directory configuration");
            ModelState.AddModelError(string.Empty, $"Failed to save configuration: {ex.Message}");
            return View("Index", model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TestConnection(ActiveDirectoryConfigViewModel model)
    {
        try
        {
            // Create temporary settings from the model
            var settings = model.ToSettings();

            // Create a temporary AD service with these settings
            var tempOptions = Microsoft.Extensions.Options.Options.Create(settings);
            var loggerFactory = HttpContext.RequestServices.GetRequiredService<ILoggerFactory>();
            var adLogger = loggerFactory.CreateLogger<ActiveDirectoryService>();
            var tempService = new ActiveDirectoryService(tempOptions, adLogger);

            // Test the connection
            var (success, message) = await tempService.TestConnectionAsync();

            model.TestSuccess = success;
            model.TestResult = message;

            if (success)
            {
                TempData["SuccessMessage"] = message;
            }
            else
            {
                TempData["ErrorMessage"] = message;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error testing Active Directory connection");
            model.TestSuccess = false;
            model.TestResult = $"Connection test failed: {ex.Message}";
            TempData["ErrorMessage"] = model.TestResult;
        }

        return View("Index", model);
    }

    [HttpGet]
    public IActionResult Help()
    {
        return View();
    }
}
