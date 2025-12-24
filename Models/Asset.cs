using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Compliance_Tracker.Models;

public class Asset
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Asset name is required")]
    [StringLength(100, ErrorMessage = "Asset name cannot exceed 100 characters")]
    [Display(Name = "Asset Name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Asset type is required")]
    [Display(Name = "Asset Type")]
    public AssetType Type { get; set; } = AssetType.Physical;

    [StringLength(100, ErrorMessage = "Device category cannot exceed 100 characters")]
    [Display(Name = "Device Category")]
    public string? DeviceCategory { get; set; }

    [StringLength(100, ErrorMessage = "Operating system cannot exceed 100 characters")]
    [Display(Name = "Operating System")]
    public string? OperatingSystem { get; set; }

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
    public string? Description { get; set; }

    [Display(Name = "Status")]
    public AssetStatus Status { get; set; } = AssetStatus.Active;

    // Network Information
    [StringLength(500, ErrorMessage = "IP addresses cannot exceed 500 characters")]
    [Display(Name = "IP Address(es)")]
    public string? IPAddresses { get; set; }

    [StringLength(17, ErrorMessage = "MAC address cannot exceed 17 characters")]
    [Display(Name = "MAC Address")]
    public string? MACAddress { get; set; }

    [StringLength(100, ErrorMessage = "Hostname cannot exceed 100 characters")]
    [Display(Name = "Hostname")]
    public string? Hostname { get; set; }

    // Hardware Information
    [StringLength(100, ErrorMessage = "Serial number cannot exceed 100 characters")]
    [Display(Name = "Serial Number")]
    public string? SerialNumber { get; set; }

    [StringLength(50, ErrorMessage = "Asset tag cannot exceed 50 characters")]
    [Display(Name = "Asset Tag")]
    public string? AssetTag { get; set; }

    [StringLength(100, ErrorMessage = "Manufacturer cannot exceed 100 characters")]
    public string? Manufacturer { get; set; }

    [StringLength(100, ErrorMessage = "Model cannot exceed 100 characters")]
    public string? Model { get; set; }

    [Display(Name = "Purchase Date")]
    public DateTime? PurchaseDate { get; set; }

    [Display(Name = "Warranty Expiration")]
    public DateTime? WarrantyExpiration { get; set; }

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

    // Foreign key relationship to Site
    [Required(ErrorMessage = "Site is required")]
    [Display(Name = "Site")]
    public int SiteId { get; set; }

    [ForeignKey(nameof(SiteId))]
    public virtual Site? Site { get; set; }

    // Navigation property for PPSM
    public virtual ICollection<PPSM> PPSMEntries { get; set; } = [];

    // Navigation property for Software
    public virtual ICollection<Software> SoftwareInstallations { get; set; } = [];

    // Navigation property for Software Baselines (many-to-many via junction table)
    public virtual ICollection<AssetSoftwareBaseline> BaselineLinks { get; set; } = [];
}

public enum AssetType
{
    [Display(Name = "Physical")]
    Physical,
    [Display(Name = "Virtual")]
    Virtual,
    [Display(Name = "Cloud")]
    Cloud,
    [Display(Name = "Container")]
    Container
}

public enum AssetStatus
{
    [Display(Name = "Active")]
    Active,
    [Display(Name = "Inactive")]
    Inactive,
    [Display(Name = "Maintenance")]
    Maintenance,
    [Display(Name = "Decommissioned")]
    Decommissioned,
    [Display(Name = "Staging")]
    Staging,
    [Display(Name = "Reserved")]
    Reserved
}