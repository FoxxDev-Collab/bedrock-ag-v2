using Microsoft.AspNetCore.Identity;

namespace Compliance_Tracker.Models;

public class ApplicationUser : IdentityUser
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginDate { get; set; }
    public bool IsActive { get; set; } = true;
    public string AvatarColor { get; set; } = "#1e9df1"; // Default primary color

    // Active Directory Integration Properties
    public bool IsActiveDirectoryUser { get; set; } = false;
    public string? ActiveDirectoryDomain { get; set; }
    public string? ActiveDirectorySid { get; set; }
    public string? DistinguishedName { get; set; }
    public DateTime? LastActiveDirectorySync { get; set; }

    // Password Policy Properties (STIG IA-5(1) compliance)
    /// <summary>
    /// When the password was last changed (STIG IA-5(1)(d))
    /// Used to enforce password expiration
    /// </summary>
    public DateTime? PasswordLastChanged { get; set; }

    /// <summary>
    /// When the current password expires (STIG IA-5(1)(d))
    /// Standard users: 60 days, Privileged users: 45 days
    /// </summary>
    public DateTime? PasswordExpirationDate { get; set; }

    /// <summary>
    /// Whether the user must change password on next login
    /// </summary>
    public bool MustChangePassword { get; set; } = false;

    /// <summary>
    /// Number of days before expiration to start showing warnings
    /// </summary>
    public int PasswordExpirationWarningDays { get; set; } = 7;

    /// <summary>
    /// Whether this user is exempt from password expiration policies
    /// (e.g., service accounts, AD users with AD-managed policies)
    /// </summary>
    public bool IsPasswordExpirationExempt { get; set; } = false;

    // Navigation property for password history
    public virtual ICollection<PasswordHistory> PasswordHistories { get; set; } = new List<PasswordHistory>();
}
