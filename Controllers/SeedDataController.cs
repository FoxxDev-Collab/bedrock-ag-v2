using Compliance_Tracker.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Compliance_Tracker.Controllers;

/// <summary>
/// Controller for seeding test data (development/testing only)
/// </summary>
[Authorize(Roles = "Admin")]
public class SeedDataController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ILogger<SeedDataController> _logger;

    public SeedDataController(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ILogger<SeedDataController> logger)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _logger = logger;
    }

    /// <summary>
    /// Seeds test users into the database
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SeedUsers()
    {
        var results = new List<string>();
        var testUsers = GetTestUsers();

        // Ensure all roles exist
        var allRoles = new[] { "Admin", "ISSM", "ISSO", "System Admin", "Auditor" };
        foreach (var role in allRoles)
        {
            if (!await _roleManager.RoleExistsAsync(role))
            {
                await _roleManager.CreateAsync(new IdentityRole(role));
                results.Add($"Created role: {role}");
            }
        }

        foreach (var testUser in testUsers)
        {
            var existingUser = await _userManager.FindByEmailAsync(testUser.Email);
            if (existingUser != null)
            {
                results.Add($"User {testUser.Email} already exists - skipped");
                continue;
            }

            var user = new ApplicationUser
            {
                UserName = testUser.Username,
                Email = testUser.Email,
                FirstName = testUser.FirstName,
                LastName = testUser.LastName,
                EmailConfirmed = true,
                IsActive = true,
                CreatedDate = DateTime.UtcNow,
                AvatarColor = testUser.AvatarColor
            };

            var result = await _userManager.CreateAsync(user, testUser.Password);

            if (result.Succeeded)
            {
                foreach (var role in testUser.Roles)
                {
                    await _userManager.AddToRoleAsync(user, role);
                }
                results.Add($"Created user: {testUser.Email} with roles: {string.Join(", ", testUser.Roles)}");
                _logger.LogInformation("Seeded test user: {Email}", testUser.Email);
            }
            else
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                results.Add($"Failed to create {testUser.Email}: {errors}");
                _logger.LogWarning("Failed to seed user {Email}: {Errors}", testUser.Email, errors);
            }
        }

        TempData["SuccessMessage"] = $"Seed completed. {results.Count(r => r.StartsWith("Created user"))} users created.";
        TempData["SeedResults"] = results;

        return RedirectToAction("Index", "UserManagement");
    }

    /// <summary>
    /// API endpoint for seeding users (for PowerShell script)
    /// Uses key-based authentication instead of user login
    /// </summary>
    [HttpPost]
    [Route("api/seed/users")]
    [AllowAnonymous]
    public async Task<IActionResult> SeedUsersApi([FromHeader(Name = "X-Seed-Key")] string? seedKey)
    {
        // Simple key-based auth for the seed endpoint (check appsettings or use a fixed dev key)
        var expectedKey = Environment.GetEnvironmentVariable("SEED_KEY") ?? "BedrockAG-Seed-2025!";

        if (string.IsNullOrEmpty(seedKey) || seedKey != expectedKey)
        {
            return Unauthorized(new { error = "Invalid or missing seed key. Set X-Seed-Key header." });
        }

        var results = new List<object>();
        var testUsers = GetTestUsers();

        // Ensure all roles exist
        var allRoles = new[] { "Admin", "ISSM", "ISSO", "System Admin", "Auditor" };
        foreach (var role in allRoles)
        {
            if (!await _roleManager.RoleExistsAsync(role))
            {
                await _roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        foreach (var testUser in testUsers)
        {
            var existingUser = await _userManager.FindByEmailAsync(testUser.Email);
            if (existingUser != null)
            {
                results.Add(new { email = testUser.Email, status = "skipped", reason = "already exists" });
                continue;
            }

            var user = new ApplicationUser
            {
                UserName = testUser.Username,
                Email = testUser.Email,
                FirstName = testUser.FirstName,
                LastName = testUser.LastName,
                EmailConfirmed = true,
                IsActive = true,
                CreatedDate = DateTime.UtcNow,
                AvatarColor = testUser.AvatarColor
            };

            var result = await _userManager.CreateAsync(user, testUser.Password);

            if (result.Succeeded)
            {
                foreach (var role in testUser.Roles)
                {
                    await _userManager.AddToRoleAsync(user, role);
                }
                results.Add(new { email = testUser.Email, status = "created", roles = testUser.Roles });
                _logger.LogInformation("Seeded test user via API: {Email}", testUser.Email);
            }
            else
            {
                var errors = result.Errors.Select(e => e.Description).ToList();
                results.Add(new { email = testUser.Email, status = "failed", errors });
            }
        }

        return Ok(new
        {
            message = "Seed operation completed",
            totalUsers = testUsers.Count,
            created = results.Count(r => ((dynamic)r).status == "created"),
            skipped = results.Count(r => ((dynamic)r).status == "skipped"),
            failed = results.Count(r => ((dynamic)r).status == "failed"),
            details = results
        });
    }

    private List<TestUserData> GetTestUsers()
    {
        // All users have the same password for easy testing: Test@123456!
        const string defaultPassword = "Test@123456!";

        return new List<TestUserData>
        {
            new()
            {
                Username = "admin",
                Email = "admin@bedrock.local",
                FirstName = "System",
                LastName = "Administrator",
                Password = defaultPassword,
                Roles = new[] { "Admin" },
                AvatarColor = "#dc3545" // Red
            },
            new()
            {
                Username = "jsmith",
                Email = "jsmith@bedrock.local",
                FirstName = "John",
                LastName = "Smith",
                Password = defaultPassword,
                Roles = new[] { "ISSM" },
                AvatarColor = "#0d6efd" // Blue
            },
            new()
            {
                Username = "mjohnson",
                Email = "mjohnson@bedrock.local",
                FirstName = "Mary",
                LastName = "Johnson",
                Password = defaultPassword,
                Roles = new[] { "ISSO" },
                AvatarColor = "#198754" // Green
            },
            new()
            {
                Username = "rwilliams",
                Email = "rwilliams@bedrock.local",
                FirstName = "Robert",
                LastName = "Williams",
                Password = defaultPassword,
                Roles = new[] { "System Admin" },
                AvatarColor = "#6f42c1" // Purple
            },
            new()
            {
                Username = "sbrown",
                Email = "sbrown@bedrock.local",
                FirstName = "Sarah",
                LastName = "Brown",
                Password = defaultPassword,
                Roles = new[] { "Auditor" },
                AvatarColor = "#fd7e14" // Orange
            },
            new()
            {
                Username = "dgarcia",
                Email = "dgarcia@bedrock.local",
                FirstName = "David",
                LastName = "Garcia",
                Password = defaultPassword,
                Roles = new[] { "ISSO", "Auditor" },
                AvatarColor = "#20c997" // Teal
            },
            new()
            {
                Username = "lmiller",
                Email = "lmiller@bedrock.local",
                FirstName = "Lisa",
                LastName = "Miller",
                Password = defaultPassword,
                Roles = new[] { "ISSM", "Admin" },
                AvatarColor = "#e83e8c" // Pink
            },
            new()
            {
                Username = "jdavis",
                Email = "jdavis@bedrock.local",
                FirstName = "James",
                LastName = "Davis",
                Password = defaultPassword,
                Roles = new[] { "System Admin", "ISSO" },
                AvatarColor = "#17a2b8" // Cyan
            }
        };
    }

    private class TestUserData
    {
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public string Password { get; set; } = "";
        public string[] Roles { get; set; } = Array.Empty<string>();
        public string AvatarColor { get; set; } = "#1e9df1";
    }
}
