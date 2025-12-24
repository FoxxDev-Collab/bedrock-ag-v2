using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using Compliance_Tracker.Services.Validators;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Compliance_Tracker.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ActiveDirectoryService _adService;
    private readonly ActiveDirectorySettings _adSettings;
    private readonly PasswordPolicyService _passwordPolicyService;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        ActiveDirectoryService adService,
        IOptions<ActiveDirectorySettings> adSettings,
        PasswordPolicyService passwordPolicyService,
        ILogger<AccountController> logger)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _adService = adService;
        _adSettings = adSettings.Value;
        _passwordPolicyService = passwordPolicyService;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // STIG AU-2: Capture IP address for all security logging
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        ApplicationUser? user = null;

        // STIG SI-10 & CWE-90: LDAP Injection Prevention - Defense in Depth
        // Layer 1: Input Validation (Allowlist) - OWASP Best Practice: "Accept Known Good"
        var emailValidation = LdapInputValidator.ValidateEmailForLdap(model.Email);
        if (!emailValidation.IsValid)
        {
            if (emailValidation.IsPotentialInjectionAttempt)
            {
                // STIG AU-2: Log potential LDAP injection attempts
                _logger.LogWarning("SECURITY EVENT: Potential LDAP injection attempt blocked. " +
                    "Email: {Email}, IP: {IPAddress}, Reason: {Reason}",
                    model.Email, ipAddress, emailValidation.ErrorMessage);
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View(model);
        }

        // Try Active Directory authentication first if enabled
        if (_adSettings.Enabled)
        {
            // SECURITY NOTE - Multi-Layer LDAP Injection Prevention:
            // Layer 1 (above): Allowlist validation - only alphanumeric, dots, hyphens, underscores allowed
            // Layer 2 (in service): RFC 4515 escaping in ActiveDirectoryService.EscapeLdapFilterValue()
            //
            // The validated email flows to ActiveDirectoryService.AuthenticateAsync() which internally
            // calls GetUserInfoFromLdap(). Inside GetUserInfoFromLdap(), the username undergoes ADDITIONAL
            // RFC 4515 compliant escaping before being used in any LDAP SearchRequest.
            //
            // Defense-in-depth approach ensures protection even if one layer fails.
            // See LDAP_INJECTION_MITIGATION.md for complete security documentation.
            var adResult = await _adService.AuthenticateAsync(emailValidation.SanitizedValue!, model.Password);

            if (adResult.Success)
            {
                // AD authentication succeeded - find or create user
                user = await FindOrCreateAdUserAsync(adResult);

                if (user == null)
                {
                    _logger.LogError("Failed to create or find user for AD account {Username}", adResult.Username);
                    ModelState.AddModelError(string.Empty, "Failed to provision user account. Please contact an administrator.");
                    return View(model);
                }

                if (!user.IsActive)
                {
                    ModelState.AddModelError(string.Empty, "Your account has been deactivated. Please contact an administrator.");
                    return View(model);
                }

                // Sign in the user without password (already authenticated by AD)
                await _signInManager.SignInAsync(user, model.RememberMe);

                user.LastLoginDate = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);

                // STIG AU-2: Log successful authentication events with source IP
                _logger.LogInformation("SECURITY EVENT: Successful login for user {Username} ({Email}) via Active Directory from IP {IPAddress}",
                    user.UserName, user.Email, ipAddress);

                // STIG IA-5(1): Check password expiration policy
                if (_passwordPolicyService.IsPasswordExpired(user) || user.MustChangePassword)
                {
                    _logger.LogWarning("SECURITY EVENT: Password expired for user {Username} ({Email}). Forcing password change.",
                        user.UserName, user.Email);

                    TempData["PasswordExpired"] = true;
                    TempData["ReturnUrl"] = model.ReturnUrl;
                    return RedirectToAction("ChangePassword", "Account");
                }

                // STIG IA-5(1): Check if password expiration warning should be shown
                if (_passwordPolicyService.ShouldShowExpirationWarning(user))
                {
                    var daysRemaining = _passwordPolicyService.GetDaysUntilExpiration(user);
                    TempData["PasswordExpirationWarning"] = $"Your password will expire in {daysRemaining} day(s). Please change it soon.";
                }

                // Use LocalRedirect instead of Redirect to prevent open redirect attacks
                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                {
                    return LocalRedirect(model.ReturnUrl);
                }

                return RedirectToAction("Index", "Home");
            }
            else if (!adResult.AllowLocalFallback)
            {
                // AD auth failed and fallback not allowed
                ModelState.AddModelError(string.Empty, adResult.ErrorMessage ?? "Authentication failed");
                return View(model);
            }

            _logger.LogDebug("Active Directory authentication failed for {Email}, attempting local fallback", model.Email);
        }

        // Fallback to local authentication
        user = await _userManager.FindByEmailAsync(model.Email);

        if (user == null)
        {
            // STIG AU-2: Log failed login attempts with IP address for security monitoring
            _logger.LogWarning("Failed login attempt for non-existent user {Email} from IP {IPAddress}",
                model.Email, ipAddress);

            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        // Don't allow local authentication for AD users if AD is enabled
        if (_adSettings.Enabled && user.IsActiveDirectoryUser && !_adSettings.AllowLocalFallback)
        {
            ModelState.AddModelError(string.Empty, "This account uses Active Directory authentication. Please contact an administrator if you're having trouble logging in.");
            return View(model);
        }

        if (!user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Your account has been deactivated. Please contact an administrator.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user.UserName!,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            user.LastLoginDate = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);

            // STIG AU-2: Log successful authentication events with source IP
            _logger.LogInformation("SECURITY EVENT: Successful login for user {Username} ({Email}) via local authentication from IP {IPAddress}",
                user.UserName, user.Email, ipAddress);

            // STIG IA-5(1): Check password expiration policy
            if (_passwordPolicyService.IsPasswordExpired(user) || user.MustChangePassword)
            {
                _logger.LogWarning("SECURITY EVENT: Password expired for user {Username} ({Email}). Forcing password change.",
                    user.UserName, user.Email);

                TempData["PasswordExpired"] = true;
                TempData["ReturnUrl"] = model.ReturnUrl;
                return RedirectToAction("ChangePassword", "Account");
            }

            // STIG IA-5(1): Check if password expiration warning should be shown
            if (_passwordPolicyService.ShouldShowExpirationWarning(user))
            {
                var daysRemaining = _passwordPolicyService.GetDaysUntilExpiration(user);
                TempData["PasswordExpirationWarning"] = $"Your password will expire in {daysRemaining} day(s). Please change it soon.";
            }

            // Use LocalRedirect instead of Redirect to prevent open redirect attacks
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        // STIG AU-2: Log security events for failed authentication
        if (result.IsLockedOut)
        {
            // CRITICAL: Account lockout is a security event that must be logged
            _logger.LogWarning("SECURITY EVENT: Account lockout for user {Username} ({Email}) from IP {IPAddress}. " +
                "Account locked due to multiple failed login attempts.",
                user.UserName, user.Email, ipAddress);

            ModelState.AddModelError(string.Empty, "Your account has been locked due to multiple failed login attempts. Please try again later.");
        }
        else if (result.RequiresTwoFactor)
        {
            // Future enhancement: Log 2FA required event
            _logger.LogInformation("Two-factor authentication required for user {Username} from IP {IPAddress}",
                user.UserName, ipAddress);
        }
        else
        {
            // Log failed login attempt with details
            _logger.LogWarning("SECURITY EVENT: Failed login attempt for user {Username} ({Email}) from IP {IPAddress}. " +
                "Attempt {FailedAttempts} of {MaxAttempts}.",
                user.UserName, user.Email, ipAddress,
                await _userManager.GetAccessFailedCountAsync(user) + 1,
                _signInManager.Options.Lockout.MaxFailedAccessAttempts);

            ModelState.AddModelError(string.Empty, "Invalid email or password.");
        }

        return View(model);
    }

    /// <summary>
    /// Find or create a user from Active Directory authentication result
    /// </summary>
    private async Task<ApplicationUser?> FindOrCreateAdUserAsync(ActiveDirectoryAuthResult adResult)
    {
        // Try to find existing user by email or username
        var user = await _userManager.FindByEmailAsync(adResult.Email!)
                   ?? await _userManager.FindByNameAsync(adResult.Username!);

        if (user != null)
        {
            // Update existing user with AD info if sync is enabled
            if (_adSettings.SyncUserDetailsOnLogin)
            {
                user.Email = adResult.Email;
                user.FirstName = adResult.FirstName;
                user.LastName = adResult.LastName;
                user.IsActiveDirectoryUser = true;
                user.ActiveDirectoryDomain = _adSettings.Domain;
                user.DistinguishedName = adResult.DistinguishedName;
                user.LastActiveDirectorySync = DateTime.UtcNow;

                await _userManager.UpdateAsync(user);

                // Update role if changed
                await UpdateUserRoleAsync(user, adResult.Role);
            }

            return user;
        }

        // Create new user if auto-provisioning is enabled
        if (!_adSettings.AutoProvisionUsers)
        {
            _logger.LogWarning("Active Directory user {Username} not found and auto-provisioning is disabled", adResult.Username);
            return null;
        }

        user = new ApplicationUser
        {
            UserName = adResult.Username,
            Email = adResult.Email,
            EmailConfirmed = true, // AD users are pre-confirmed
            FirstName = adResult.FirstName,
            LastName = adResult.LastName,
            IsActiveDirectoryUser = true,
            ActiveDirectoryDomain = _adSettings.Domain,
            DistinguishedName = adResult.DistinguishedName,
            LastActiveDirectorySync = DateTime.UtcNow,
            CreatedDate = DateTime.UtcNow,
            IsActive = true
        };

        // Create user without password (AD handles authentication)
        var createResult = await _userManager.CreateAsync(user);

        if (!createResult.Succeeded)
        {
            _logger.LogError("Failed to create AD user {Username}: {Errors}",
                adResult.Username,
                string.Join(", ", createResult.Errors.Select(e => e.Description)));
            return null;
        }

        // Assign role
        await UpdateUserRoleAsync(user, adResult.Role);

        _logger.LogInformation("Auto-provisioned Active Directory user {Username} with role {Role}",
            adResult.Username, adResult.Role);

        return user;
    }

    /// <summary>
    /// Update user's role based on AD group mapping
    /// </summary>
    private async Task UpdateUserRoleAsync(ApplicationUser user, string roleName)
    {
        // Get current roles
        var currentRoles = await _userManager.GetRolesAsync(user);
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

        // Remove user from all current roles
        if (currentRoles.Any())
        {
            // STIG AU-2: Log role removal as a security event
            _logger.LogWarning("SECURITY EVENT: Roles removed from user {Username} ({Email}): {OldRoles}. " +
                "Action performed from IP {IPAddress}",
                user.UserName, user.Email, string.Join(", ", currentRoles), ipAddress);

            await _userManager.RemoveFromRolesAsync(user, currentRoles);
        }

        // Add to new role (create role if it doesn't exist)
        if (!await _userManager.IsInRoleAsync(user, roleName))
        {
            var roleExists = await _userManager.GetRolesAsync(user);
            // For simplicity, just add the role - role creation should be handled by initial setup
            try
            {
                await _userManager.AddToRoleAsync(user, roleName);

                // STIG AU-2: Log role assignment as a security event
                _logger.LogWarning("SECURITY EVENT: Role assigned to user {Username} ({Email}): {NewRole}. " +
                    "Previous roles: {OldRoles}. Action performed from IP {IPAddress}",
                    user.UserName, user.Email, roleName,
                    currentRoles.Any() ? string.Join(", ", currentRoles) : "None", ipAddress);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SECURITY EVENT: FAILED to add user {Username} ({Email}) to role {Role} from IP {IPAddress}",
                    user.UserName, user.Email, roleName, ipAddress);
            }
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        // STIG AU-2: Log logout events for security audit trail
        var username = User.Identity?.Name ?? "Unknown";
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

        _logger.LogInformation("SECURITY EVENT: User {Username} logged out from IP {IPAddress}",
            username, ipAddress);

        await _signInManager.SignOutAsync();
        return RedirectToAction("Login", "Account");
    }

    /// <summary>
    /// STIG IA-5(1): Change password functionality with policy enforcement
    /// </summary>
    [HttpGet]
    [Authorize]
    public IActionResult ChangePassword(string? returnUrl = null)
    {
        var model = new ChangePasswordViewModel
        {
            ReturnUrl = returnUrl,
            IsExpired = TempData["PasswordExpired"] as bool? ?? false
        };

        if (model.IsExpired)
        {
            ViewBag.Message = "Your password has expired. You must change your password to continue.";
        }

        return View(model);
    }

    /// <summary>
    /// STIG IA-5(1): Process password change with history and expiration tracking
    /// </summary>
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return RedirectToAction("Login", "Account");
        }

        // STIG AU-2: Capture IP address for security logging
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

        // Don't allow AD users to change passwords locally
        if (user.IsActiveDirectoryUser && _adSettings.Enabled)
        {
            ModelState.AddModelError(string.Empty, "Active Directory users must change their password through the domain. Please contact your system administrator.");
            return View(model);
        }

        // Verify current password
        var passwordValid = await _userManager.CheckPasswordAsync(user, model.CurrentPassword);
        if (!passwordValid)
        {
            _logger.LogWarning("SECURITY EVENT: Failed password change attempt for user {Username} ({Email}) from IP {IPAddress}. " +
                "Current password verification failed.",
                user.UserName, user.Email, ipAddress);

            ModelState.AddModelError("CurrentPassword", "Current password is incorrect.");
            return View(model);
        }

        // Change password (this will trigger CustomPasswordValidator)
        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);

        if (result.Succeeded)
        {
            // Record password change in history
            var newPasswordHash = _userManager.PasswordHasher.HashPassword(user, model.NewPassword);
            await _passwordPolicyService.RecordPasswordChangeAsync(user, newPasswordHash, user.UserName, ipAddress);

            // Cleanup old password history entries
            await _passwordPolicyService.CleanupPasswordHistoryAsync(user.Id);

            // STIG AU-2: Log successful password change
            _logger.LogInformation("SECURITY EVENT: Password changed successfully for user {Username} ({Email}) from IP {IPAddress}",
                user.UserName, user.Email, ipAddress);

            // Re-sign in the user with new password
            await _signInManager.RefreshSignInAsync(user);

            TempData["SuccessMessage"] = "Your password has been changed successfully.";

            // Redirect to return URL or home
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        // STIG AU-2: Log failed password change
        _logger.LogWarning("SECURITY EVENT: Failed password change for user {Username} ({Email}) from IP {IPAddress}. " +
            "Errors: {Errors}",
            user.UserName, user.Email, ipAddress,
            string.Join(", ", result.Errors.Select(e => e.Description)));

        // Add errors to model state
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return View(model);
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
