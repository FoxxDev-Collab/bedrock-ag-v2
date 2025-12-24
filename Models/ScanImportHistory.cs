using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

/// <summary>
/// Tracks each XCCDF import session for audit purposes
/// Findings are stored separately and linked to Asset, not to individual imports
/// </summary>
public class ScanImportHistory
{
    public int Id { get; set; }

    // Asset Relationship
    [Required]
    public int AssetId { get; set; }
    public virtual Asset? Asset { get; set; }

    // Import Metadata
    [Required]
    public DateTime ImportDate { get; set; }

    [MaxLength(100)]
    public string? ImportedBy { get; set; }

    [Required]
    [MaxLength(500)]
    public string SourceFileName { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? SourceFilePath { get; set; }

    // Scan Session Information
    [Required]
    public DateTime ScanStartTime { get; set; }

    public DateTime? ScanEndTime { get; set; }

    // XCCDF Metadata (informational only)
    [MaxLength(255)]
    public string? Hostname { get; set; }

    [MaxLength(500)]
    public string? IPAddresses { get; set; }

    [MaxLength(100)]
    public string? MACAddress { get; set; }

    // Benchmark Information
    [Required]
    [MaxLength(255)]
    public string BenchmarkId { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? BenchmarkTitle { get; set; }

    [MaxLength(100)]
    public string? BenchmarkVersion { get; set; }

    [MaxLength(100)]
    public string? STIGId { get; set; }

    [MaxLength(500)]
    public string? ReleaseInfo { get; set; }

    [MaxLength(255)]
    public string? ProfileId { get; set; }

    [MaxLength(200)]
    public string? ProfileTitle { get; set; }

    // Tool Information
    [MaxLength(200)]
    public string? TestSystem { get; set; }

    [MaxLength(100)]
    public string? ToolName { get; set; }

    [MaxLength(50)]
    public string? ToolVersion { get; set; }

    // Import Summary (what was processed in this import)
    public int TotalRulesProcessed { get; set; }
    public int FindingsAdded { get; set; }
    public int FindingsUpdated { get; set; }

    // Protection Analysis (for import protection feature)
    /// <summary>
    /// Number of rules skipped due to active STP/POAM protection
    /// </summary>
    public int ProtectedRulesSkipped { get; set; }

    /// <summary>
    /// Summary of why rules were skipped (e.g., "V-123456: Active STP STP-2025-001")
    /// </summary>
    public string? SkipReasons { get; set; }

    /// <summary>
    /// Whether admin override was used to force update protected rules
    /// </summary>
    public bool AdminOverrideUsed { get; set; }

    /// <summary>
    /// User who authorized the admin override (if used)
    /// </summary>
    [MaxLength(100)]
    public string? AdminOverrideBy { get; set; }

    /// <summary>
    /// Reason for admin override (if used)
    /// </summary>
    public string? AdminOverrideReason { get; set; }

    public string? Notes { get; set; }
}
