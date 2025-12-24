using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Compliance_Tracker.Models;

/// <summary>
/// Ports, Protocols, and Services Management (PPSM) entry
/// Tracks network ports, protocols, and services for compliance and security auditing
/// </summary>
public class PPSM
{
    public int Id { get; set; }

    // Port Information
    [Required]
    [Display(Name = "Port Number")]
    [Range(1, 65535, ErrorMessage = "Port number must be between 1 and 65535")]
    public int PortNumber { get; set; }

    [Required]
    [Display(Name = "Protocol")]
    [StringLength(10)]
    public string Protocol { get; set; } = "TCP"; // TCP, UDP, ICMP, etc.

    // Service Information
    [Required]
    [Display(Name = "Service Name")]
    [StringLength(200)]
    public string ServiceName { get; set; } = string.Empty;

    [Display(Name = "Service Description")]
    [StringLength(1000)]
    public string? ServiceDescription { get; set; }

    // Status and Direction
    [Required]
    [Display(Name = "Status")]
    public PortStatus Status { get; set; } = PortStatus.Open;

    [Required]
    [Display(Name = "Direction")]
    public TrafficDirection Direction { get; set; } = TrafficDirection.Inbound;

    // Security and Compliance
    [Display(Name = "Approved")]
    public bool IsApproved { get; set; } = false;

    [Display(Name = "Approval Date")]
    public DateTime? ApprovalDate { get; set; }

    [Display(Name = "Approved By")]
    [StringLength(256)]
    public string? ApprovedBy { get; set; }

    [Display(Name = "Justification")]
    [StringLength(2000)]
    public string? Justification { get; set; }

    [Display(Name = "Risk Level")]
    public RiskLevel RiskLevel { get; set; } = RiskLevel.Medium;

    // Additional Details
    [Display(Name = "Source")]
    [StringLength(500)]
    public string? Source { get; set; } // Source IP/Network

    [Display(Name = "Destination")]
    [StringLength(500)]
    public string? Destination { get; set; } // Destination IP/Network

    [Display(Name = "Notes")]
    [StringLength(2000)]
    public string? Notes { get; set; }

    // Relationship to Asset
    [Required]
    [Display(Name = "Asset")]
    public int AssetId { get; set; }

    [ForeignKey(nameof(AssetId))]
    public virtual Asset? Asset { get; set; }

    // Audit Fields
    [Display(Name = "Created Date")]
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    [Display(Name = "Last Modified")]
    public DateTime? LastModifiedDate { get; set; }

    [Display(Name = "Created By")]
    [StringLength(256)]
    public string? CreatedBy { get; set; }

    [Display(Name = "Modified By")]
    [StringLength(256)]
    public string? ModifiedBy { get; set; }
}

public enum PortStatus
{
    [Display(Name = "Open")]
    Open,
    [Display(Name = "Closed")]
    Closed,
    [Display(Name = "Filtered")]
    Filtered,
    [Display(Name = "Pending Approval")]
    PendingApproval,
    [Display(Name = "Pending Closure")]
    PendingClosure
}

public enum TrafficDirection
{
    [Display(Name = "Inbound")]
    Inbound,
    [Display(Name = "Outbound")]
    Outbound,
    [Display(Name = "Bidirectional")]
    Bidirectional
}

public enum RiskLevel
{
    [Display(Name = "Low")]
    Low,
    [Display(Name = "Medium")]
    Medium,
    [Display(Name = "High")]
    High,
    [Display(Name = "Critical")]
    Critical
}
