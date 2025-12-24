using Compliance_Tracker.Constants;
using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Services.Validators;

/// <summary>
/// Custom password validator for STIG IA-5(1) compliance
/// Implements:
/// - Role-based password length requirements (15+ for privileged, 8+ for standard)
/// - Password history checking (prevents reuse of last 24 passwords)
/// </summary>
public class CustomPasswordValidator : IPasswordValidator<ApplicationUser>
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<ApplicationUser> _passwordHasher;
    private readonly ILogger<CustomPasswordValidator> _logger;

    // STIG IA-5(1) requirements
    private const int PRIVILEGED_MIN_LENGTH = 15;
    private const int STANDARD_MIN_LENGTH = 8;
    private const int PASSWORD_HISTORY_COUNT = 24;

    // Privileged roles requiring longer passwords
    private static readonly string[] PrivilegedRoles = new[]
    {
        Roles.Admin,
        Roles.ISSM,
        Roles.ISSO,
        Roles.SystemAdmin
    };

    public CustomPasswordValidator(
        ApplicationDbContext context,
        IPasswordHasher<ApplicationUser> passwordHasher,
        ILogger<CustomPasswordValidator> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
    {
        var errors = new List<IdentityError>();

        if (string.IsNullOrEmpty(password))
        {
            errors.Add(new IdentityError
            {
                Code = "PasswordRequired",
                Description = "Password is required."
            });
            return IdentityResult.Failed(errors.ToArray());
        }

        // Get user's roles
        var userRoles = await manager.GetRolesAsync(user);
        bool isPrivileged = userRoles.Any(role => PrivilegedRoles.Contains(role));

        // STIG IA-5(1): Role-based password length requirements
        int requiredLength = isPrivileged ? PRIVILEGED_MIN_LENGTH : STANDARD_MIN_LENGTH;
        if (password.Length < requiredLength)
        {
            var roleType = isPrivileged ? "privileged" : "standard";
            errors.Add(new IdentityError
            {
                Code = "PasswordTooShort",
                Description = $"Password must be at least {requiredLength} characters for {roleType} users. " +
                             $"Current length: {password.Length} characters."
            });

            _logger.LogWarning("SECURITY: Password too short for {RoleType} user {Username}. " +
                "Required: {RequiredLength}, Provided: {ActualLength}",
                roleType, user.UserName, requiredLength, password.Length);
        }

        // STIG IA-5(1)(e): Password history validation (prevent reuse of last 24 passwords)
        if (!string.IsNullOrEmpty(user.Id))
        {
            var recentPasswords = await _context.PasswordHistories
                .Where(ph => ph.UserId == user.Id)
                .OrderByDescending(ph => ph.CreatedDate)
                .Take(PASSWORD_HISTORY_COUNT)
                .Select(ph => ph.PasswordHash)
                .ToListAsync();

            foreach (var historicHash in recentPasswords)
            {
                var verificationResult = _passwordHasher.VerifyHashedPassword(user, historicHash, password);
                if (verificationResult == PasswordVerificationResult.Success ||
                    verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
                {
                    errors.Add(new IdentityError
                    {
                        Code = "PasswordRecentlyUsed",
                        Description = $"This password was recently used. Please choose a different password. " +
                                     $"You cannot reuse any of your last {PASSWORD_HISTORY_COUNT} passwords."
                    });

                    _logger.LogWarning("SECURITY: User {Username} ({Email}) attempted to reuse a recent password from IP {IP}",
                        user.UserName, user.Email, "Unknown"); // IP would need to be passed via context

                    break; // No need to check further
                }
            }
        }

        return errors.Count == 0
            ? IdentityResult.Success
            : IdentityResult.Failed(errors.ToArray());
    }
}
