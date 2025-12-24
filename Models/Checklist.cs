using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

/// <summary>
/// Represents a saved STIG checklist for an asset
/// </summary>
public class Checklist
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    // Asset Relationship
    [Required]
    public int AssetId { get; set; }
    public virtual Asset? Asset { get; set; }

    // Optional STIG filter
    [MaxLength(255)]
    public string? BenchmarkId { get; set; }

    // Metadata
    public DateTime CreatedDate { get; set; }

    [MaxLength(100)]
    public string? CreatedBy { get; set; }

    public DateTime? LastModifiedDate { get; set; }

    [MaxLength(100)]
    public string? ModifiedBy { get; set; }

    // Status tracking
    [MaxLength(50)]
    public string Status { get; set; } = "Draft"; // Draft, InReview, Approved, Submitted

    public DateTime? SubmittedDate { get; set; }

    [MaxLength(100)]
    public string? SubmittedBy { get; set; }

    public DateTime? ApprovedDate { get; set; }

    [MaxLength(100)]
    public string? ApprovedBy { get; set; }

    public string? Notes { get; set; }

    // Checklist Items
    public virtual ICollection<ChecklistItemEntity> Items { get; set; } = new List<ChecklistItemEntity>();

    // Summary stats
    public int TotalItems { get; set; }
    public int CompletedItems { get; set; }
    public int FailedItems { get; set; }
    public int PassedItems { get; set; }
}

/// <summary>
/// Individual checklist item linked to an asset finding
/// </summary>
public class ChecklistItemEntity
{
    public int Id { get; set; }

    [Required]
    public int ChecklistId { get; set; }
    public virtual Checklist? Checklist { get; set; }

    [Required]
    public int FindingId { get; set; }
    public virtual AssetFinding? Finding { get; set; }

    // User annotations
    public string? Comments { get; set; }

    public string? RemediationPlan { get; set; }

    public DateTime? TargetRemediationDate { get; set; }

    [MaxLength(100)]
    public string? AssignedTo { get; set; }

    // Override status if needed
    [MaxLength(50)]
    public string? StatusOverride { get; set; }

    public string? StatusJustification { get; set; }

    // Tracking
    public DateTime CreatedDate { get; set; }
    public DateTime? LastModifiedDate { get; set; }

    [MaxLength(100)]
    public string? ModifiedBy { get; set; }
}
