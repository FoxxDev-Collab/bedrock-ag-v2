using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

/// <summary>
/// Stores password history to prevent password reuse (STIG IA-5(1)(e))
/// Tracks last 24 passwords per DoD requirements
/// </summary>
public class PasswordHistory
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Hashed password value (same format as Identity stores)
    /// </summary>
    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// When this password was set
    /// </summary>
    [Required]
    public DateTime CreatedDate { get; set; }

    /// <summary>
    /// Who changed the password (user themselves or admin)
    /// </summary>
    public string? ChangedBy { get; set; }

    /// <summary>
    /// IP address from which the password was changed
    /// </summary>
    public string? ChangeIpAddress { get; set; }

    // Navigation property
    public virtual ApplicationUser? User { get; set; }
}
