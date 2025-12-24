using Compliance_Tracker.Constants;
using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

[Authorize(Roles = Roles.Admin)]
public class UserManagementController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly PasswordPolicyService _passwordPolicyService;
    private readonly ILogger<UserManagementController> _logger;

    public UserManagementController(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        PasswordPolicyService passwordPolicyService,
        ILogger<UserManagementController> logger)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _passwordPolicyService = passwordPolicyService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users.ToListAsync();
        var userViewModels = new List<UserListViewModel>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            userViewModels.Add(new UserListViewModel
            {
                Id = user.Id,
                Username = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                IsActive = user.IsActive,
                CreatedDate = user.CreatedDate,
                LastLoginDate = user.LastLoginDate,
                Roles = roles
            });
        }

        ViewBag.AllRoles = Roles.AllRoles;
        return View(userViewModels);
    }

    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.AllRoles = Roles.AllRoles;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.AllRoles = Roles.AllRoles;
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Username,
            Email = model.Email,
            FirstName = model.FirstName,
            LastName = model.LastName,
            IsActive = model.IsActive,
            EmailConfirmed = true,
            CreatedDate = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, model.Password);

        if (result.Succeeded)
        {
            // STIG AU-2: Log user creation as a critical security event
            var adminUser = User.Identity?.Name ?? "Unknown";
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

            _logger.LogWarning("SECURITY EVENT: User account created - Username: {NewUsername}, Email: {NewEmail}, " +
                "Created by: {AdminUser}, IP: {IPAddress}",
                user.UserName, user.Email, adminUser, ipAddress);

            // STIG IA-5(1): Record initial password in history for password policy enforcement
            var passwordHash = _userManager.PasswordHasher.HashPassword(user, model.Password);
            await _passwordPolicyService.RecordPasswordChangeAsync(user, passwordHash, adminUser, ipAddress);

            // Assign selected roles
            if (model.SelectedRoles != null && model.SelectedRoles.Any())
            {
                await _userManager.AddToRolesAsync(user, model.SelectedRoles);

                // STIG AU-2: Log role assignments for new user
                _logger.LogWarning("SECURITY EVENT: Roles assigned to new user {Username}: {Roles}. " +
                    "Assigned by: {AdminUser}, IP: {IPAddress}",
                    user.UserName, string.Join(", ", model.SelectedRoles), adminUser, ipAddress);
            }

            TempData["SuccessMessage"] = $"User {model.Username} created successfully.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        ViewBag.AllRoles = Roles.AllRoles;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        var roles = await _userManager.GetRolesAsync(user);

        var model = new EditUserViewModel
        {
            Id = user.Id,
            Username = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName ?? string.Empty,
            LastName = user.LastName ?? string.Empty,
            IsActive = user.IsActive,
            SelectedRoles = roles.ToList()
        };

        ViewBag.AllRoles = Roles.AllRoles;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditUserViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.AllRoles = Roles.AllRoles;
            return View(model);
        }

        var user = await _userManager.FindByIdAsync(model.Id);
        if (user == null)
        {
            return NotFound();
        }

        user.UserName = model.Username;
        user.Email = model.Email;
        user.FirstName = model.FirstName;
        user.LastName = model.LastName;
        user.IsActive = model.IsActive;

        var result = await _userManager.UpdateAsync(user);

        if (result.Succeeded)
        {
            // STIG AU-2: Log user profile modification
            var adminUser = User.Identity?.Name ?? "Unknown";
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

            _logger.LogWarning("SECURITY EVENT: User account modified - Username: {Username}, Email: {Email}, " +
                "IsActive: {IsActive}. Modified by: {AdminUser}, IP: {IPAddress}",
                user.UserName, user.Email, user.IsActive, adminUser, ipAddress);

            // Update roles
            var currentRoles = await _userManager.GetRolesAsync(user);
            var rolesToAdd = model.SelectedRoles.Except(currentRoles).ToList();
            var rolesToRemove = currentRoles.Except(model.SelectedRoles).ToList();

            if (rolesToAdd.Any())
            {
                await _userManager.AddToRolesAsync(user, rolesToAdd);

                // STIG AU-2: Log role additions (CRITICAL security event)
                _logger.LogWarning("SECURITY EVENT: Roles ADDED to user {Username}: {AddedRoles}. " +
                    "Modified by: {AdminUser}, IP: {IPAddress}",
                    user.UserName, string.Join(", ", rolesToAdd), adminUser, ipAddress);
            }

            if (rolesToRemove.Any())
            {
                await _userManager.RemoveFromRolesAsync(user, rolesToRemove);

                // STIG AU-2: Log role removals (CRITICAL security event)
                _logger.LogWarning("SECURITY EVENT: Roles REMOVED from user {Username}: {RemovedRoles}. " +
                    "Modified by: {AdminUser}, IP: {IPAddress}",
                    user.UserName, string.Join(", ", rolesToRemove), adminUser, ipAddress);
            }

            TempData["SuccessMessage"] = $"User {model.Username} updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        ViewBag.AllRoles = Roles.AllRoles;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ChangePassword(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        var model = new AdminChangePasswordViewModel
        {
            UserId = user.Id,
            Username = user.UserName ?? string.Empty
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(AdminChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByIdAsync(model.UserId);
        if (user == null)
        {
            return NotFound();
        }

        // Remove old password and set new one
        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);

        if (result.Succeeded)
        {
            // STIG AU-2: Password changes are CRITICAL security events that must be logged
            var adminUser = User.Identity?.Name ?? "Unknown";
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

            _logger.LogWarning("SECURITY EVENT: Password RESET for user {Username} ({Email}). " +
                "Reset performed by administrator: {AdminUser}, IP: {IPAddress}",
                user.UserName, user.Email, adminUser, ipAddress);

            // STIG IA-5(1): Record password change in history for password policy enforcement
            var newPasswordHash = _userManager.PasswordHasher.HashPassword(user, model.NewPassword);
            await _passwordPolicyService.RecordPasswordChangeAsync(user, newPasswordHash, adminUser, ipAddress);

            // Cleanup old password history entries
            await _passwordPolicyService.CleanupPasswordHistoryAsync(user.Id);

            TempData["SuccessMessage"] = $"Password for {user.UserName} changed successfully.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return Json(new { success = false, message = "User not found" });
        }

        // Prevent deleting yourself
        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser != null && currentUser.Id == user.Id)
        {
            return Json(new { success = false, message = "You cannot delete your own account" });
        }

        var result = await _userManager.DeleteAsync(user);

        if (result.Succeeded)
        {
            // STIG AU-2: User deletion is a CRITICAL security event
            var adminUser = User.Identity?.Name ?? "Unknown";
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

            _logger.LogError("SECURITY EVENT: User account DELETED - Username: {DeletedUsername}, Email: {DeletedEmail}. " +
                "Deleted by: {AdminUser}, IP: {IPAddress}",
                user.UserName, user.Email, adminUser, ipAddress);

            return Json(new { success = true, message = $"User {user.UserName} deleted successfully" });
        }

        return Json(new { success = false, message = "Failed to delete user" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return Json(new { success = false, message = "User not found" });
        }

        // Prevent deactivating yourself
        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser != null && currentUser.Id == user.Id)
        {
            return Json(new { success = false, message = "You cannot deactivate your own account" });
        }

        user.IsActive = !user.IsActive;
        var result = await _userManager.UpdateAsync(user);

        if (result.Succeeded)
        {
            // STIG AU-2: Account activation/deactivation is a HIGH priority security event
            var adminUser = User.Identity?.Name ?? "Unknown";
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
            var status = user.IsActive ? "ACTIVATED" : "DEACTIVATED";

            _logger.LogWarning("SECURITY EVENT: User account {Status} - Username: {Username}, Email: {Email}. " +
                "Action performed by: {AdminUser}, IP: {IPAddress}",
                status, user.UserName, user.Email, adminUser, ipAddress);

            return Json(new { success = true, message = $"User {user.UserName} {status.ToLower()} successfully", isActive = user.IsActive });
        }

        return Json(new { success = false, message = "Failed to update user status" });
    }
}
