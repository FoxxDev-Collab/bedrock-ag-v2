using Compliance_Tracker.Constants;
using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Services;

/// <summary>
/// Service for managing password policy enforcement (STIG IA-5(1) compliance)
/// </summary>
public class PasswordPolicyService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<PasswordPolicyService> _logger;

    // STIG IA-5(1)(d) - Password expiration requirements
    private const int STANDARD_USER_PASSWORD_MAX_DAYS = 60;
    private const int PRIVILEGED_USER_PASSWORD_MAX_DAYS = 45;
    private const int PASSWORD_EXPIRATION_WARNING_DAYS = 7;

    // Privileged roles with stricter password policies
    private static readonly string[] PrivilegedRoles = new[]
    {
        Roles.Admin,
        Roles.ISSM,
        Roles.ISSO,
        Roles.SystemAdmin
    };

    public PasswordPolicyService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        ILogger<PasswordPolicyService> logger)
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
    }

    /// <summary>
    /// Records a password change in the history table
    /// </summary>
    public async Task RecordPasswordChangeAsync(ApplicationUser user, string passwordHash, string? changedBy = null, string? ipAddress = null)
    {
        try
        {
            // Add to password history
            var historyEntry = new PasswordHistory
            {
                UserId = user.Id,
                PasswordHash = passwordHash,
                CreatedDate = DateTime.UtcNow,
                ChangedBy = changedBy ?? user.UserName,
                ChangeIpAddress = ipAddress
            };

            _context.PasswordHistories.Add(historyEntry);

            // Update user's password tracking fields
            user.PasswordLastChanged = DateTime.UtcNow;
            user.MustChangePassword = false;

            // Calculate expiration date based on role
            var userRoles = await _userManager.GetRolesAsync(user);
            bool isPrivileged = userRoles.Any(role => PrivilegedRoles.Contains(role));
            int maxDays = isPrivileged ? PRIVILEGED_USER_PASSWORD_MAX_DAYS : STANDARD_USER_PASSWORD_MAX_DAYS;

            user.PasswordExpirationDate = DateTime.UtcNow.AddDays(maxDays);

            await _context.SaveChangesAsync();

            _logger.LogInformation("SECURITY EVENT: Password changed for user {Username} ({Email}). " +
                "Expires in {Days} days ({RoleType} user). Changed by: {ChangedBy}, IP: {IP}",
                user.UserName, user.Email, maxDays, isPrivileged ? "privileged" : "standard",
                changedBy ?? user.UserName, ipAddress ?? "Unknown");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SECURITY ERROR: Failed to record password change for user {Username}", user.UserName);
            throw;
        }
    }

    /// <summary>
    /// Checks if user's password has expired
    /// </summary>
    public bool IsPasswordExpired(ApplicationUser user)
    {
        // AD users and exempt users are not subject to password expiration
        if (user.IsActiveDirectoryUser || user.IsPasswordExpirationExempt)
            return false;

        // If no expiration date set, assume not expired (legacy accounts)
        if (!user.PasswordExpirationDate.HasValue)
            return false;

        return DateTime.UtcNow > user.PasswordExpirationDate.Value;
    }

    /// <summary>
    /// Gets the number of days until password expires
    /// </summary>
    public int? GetDaysUntilExpiration(ApplicationUser user)
    {
        if (user.IsActiveDirectoryUser || user.IsPasswordExpirationExempt)
            return null;

        if (!user.PasswordExpirationDate.HasValue)
            return null;

        var days = (user.PasswordExpirationDate.Value - DateTime.UtcNow).Days;
        return days > 0 ? days : 0;
    }

    /// <summary>
    /// Checks if user should see password expiration warning
    /// </summary>
    public bool ShouldShowExpirationWarning(ApplicationUser user)
    {
        var daysUntilExpiration = GetDaysUntilExpiration(user);
        if (!daysUntilExpiration.HasValue)
            return false;

        return daysUntilExpiration.Value <= user.PasswordExpirationWarningDays;
    }

    /// <summary>
    /// Forces password change on next login
    /// </summary>
    public async Task RequirePasswordChangeAsync(ApplicationUser user, string reason = "Administrative action")
    {
        user.MustChangePassword = true;
        await _context.SaveChangesAsync();

        _logger.LogWarning("SECURITY EVENT: Password change required for user {Username} ({Email}). Reason: {Reason}",
            user.UserName, user.Email, reason);
    }

    /// <summary>
    /// Cleans up old password history entries (keep only last 24)
    /// </summary>
    public async Task CleanupPasswordHistoryAsync(string userId)
    {
        try
        {
            var entriesToDelete = await _context.PasswordHistories
                .Where(ph => ph.UserId == userId)
                .OrderByDescending(ph => ph.CreatedDate)
                .Skip(24) // Keep last 24
                .ToListAsync();

            if (entriesToDelete.Any())
            {
                _context.PasswordHistories.RemoveRange(entriesToDelete);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Cleaned up {Count} old password history entries for user ID {UserId}",
                    entriesToDelete.Count, userId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cleanup password history for user ID {UserId}", userId);
            // Don't throw - this is cleanup, not critical
        }
    }

    /// <summary>
    /// Initializes password policy fields for existing users
    /// </summary>
    public async Task InitializePasswordPolicyForUserAsync(ApplicationUser user)
    {
        if (user.PasswordLastChanged == null)
        {
            user.PasswordLastChanged = DateTime.UtcNow;
        }

        if (user.PasswordExpirationDate == null && !user.IsActiveDirectoryUser)
        {
            var userRoles = await _userManager.GetRolesAsync(user);
            bool isPrivileged = userRoles.Any(role => PrivilegedRoles.Contains(role));
            int maxDays = isPrivileged ? PRIVILEGED_USER_PASSWORD_MAX_DAYS : STANDARD_USER_PASSWORD_MAX_DAYS;

            user.PasswordExpirationDate = DateTime.UtcNow.AddDays(maxDays);
        }

        if (user.PasswordExpirationWarningDays == 0)
        {
            user.PasswordExpirationWarningDays = PASSWORD_EXPIRATION_WARNING_DAYS;
        }

        // AD users should be exempt from local password expiration
        if (user.IsActiveDirectoryUser)
        {
            user.IsPasswordExpirationExempt = true;
        }

        await _context.SaveChangesAsync();
    }
}
