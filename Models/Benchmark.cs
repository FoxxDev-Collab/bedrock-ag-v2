using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

public class Benchmark
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    [Display(Name = "Benchmark ID")]
    public string BenchmarkId { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(50)]
    public string? Version { get; set; }

    [MaxLength(100)]
    public string? Release { get; set; }

    [Display(Name = "Benchmark Date")]
    public DateTime? BenchmarkDate { get; set; }

    [Display(Name = "Status Date")]
    public DateTime? StatusDate { get; set; }

    [MaxLength(50)]
    public string? Status { get; set; }

    [MaxLength(200)]
    public string? Publisher { get; set; }

    [MaxLength(200)]
    public string? Source { get; set; }

    // Version History Support
    [Display(Name = "Is Current Version")]
    public bool IsCurrentVersion { get; set; } = true;

    [Display(Name = "Previous Version ID")]
    public int? PreviousVersionId { get; set; }

    [MaxLength(500)]
    [Display(Name = "Version Notes")]
    public string? VersionNotes { get; set; }

    // New: Version tracking
    [Display(Name = "Import Date")]
    public DateTime ImportDate { get; set; } = DateTime.UtcNow;

    [MaxLength(100)]
    [Display(Name = "Imported By")]
    public string? ImportedBy { get; set; }

    [MaxLength(500)]
    [Display(Name = "Source File Name")]
    public string? SourceFileName { get; set; }

    // Statistics (computed from STIGLibrary)
    public int TotalRules { get; set; }
    public int HighSeverityCount { get; set; }
    public int MediumSeverityCount { get; set; }
    public int LowSeverityCount { get; set; }
    public int ImplementedCount { get; set; }
    public int NotImplementedCount { get; set; }

    // Audit Fields
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? LastModifiedDate { get; set; }

    [MaxLength(100)]
    public string? CreatedBy { get; set; }

    [MaxLength(100)]
    public string? ModifiedBy { get; set; }

    // Navigation property for previous version
    public virtual Benchmark? PreviousVersion { get; set; }
}
