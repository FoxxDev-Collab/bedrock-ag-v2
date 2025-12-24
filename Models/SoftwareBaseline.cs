using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

/// <summary>
/// Software Baseline - Master software definition that can be shared across multiple assets
/// This allows you to define software once and link it to many assets
/// </summary>
public class SoftwareBaseline
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Software name is required")]
    [StringLength(200)]
    [Display(Name = "Software Name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vendor is required")]
    [StringLength(200)]
    [Display(Name = "Vendor/Publisher")]
    public string Vendor { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "Version")]
    public string Version { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Build Number")]
    public string? BuildNumber { get; set; }

    [Display(Name = "Software Category")]
    public SoftwareCategory Category { get; set; } = SoftwareCategory.Application;

    [Display(Name = "Software Type")]
    public SoftwareType Type { get; set; } = SoftwareType.Commercial;

    [StringLength(2000)]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    // Licensing and Compliance
    [Display(Name = "License Type")]
    public LicenseType LicenseType { get; set; } = LicenseType.Commercial;

    [StringLength(500)]
    [Display(Name = "License Key")]
    public string? LicenseKey { get; set; }

    [Display(Name = "License Expiration")]
    public DateTime? LicenseExpiration { get; set; }

    [Display(Name = "Number of Licenses")]
    public int? LicenseCount { get; set; }

    [Display(Name = "License Cost per Install")]
    public decimal? LicenseCostPerInstall { get; set; }

    [Display(Name = "Is Licensed")]
    public bool IsLicensed { get; set; } = true;

    // Security and Compliance
    [Display(Name = "Security Status")]
    public SecurityStatus SecurityStatus { get; set; } = SecurityStatus.Unknown;

    [Display(Name = "Compliance Status")]
    public ComplianceStatus ComplianceStatus { get; set; } = ComplianceStatus.UnderReview;

    [Display(Name = "Has Known Vulnerabilities")]
    public bool HasKnownVulnerabilities { get; set; } = false;

    [StringLength(2000)]
    [Display(Name = "Vulnerability Details")]
    public string? VulnerabilityDetails { get; set; }

    [Display(Name = "CVE References")]
    [StringLength(1000)]
    public string? CVEReferences { get; set; }

    [Display(Name = "STIG Compliant")]
    public bool? IsSTIGCompliant { get; set; }

    [Display(Name = "FISMA Approved")]
    public bool? IsFISMAApproved { get; set; }

    [Display(Name = "ATO Status")]
    public ATOStatus? ATOStatus { get; set; }

    // Support and Maintenance
    [Display(Name = "Support End Date")]
    public DateTime? SupportEndDate { get; set; }

    [Display(Name = "Extended Support End Date")]
    public DateTime? ExtendedSupportEndDate { get; set; }

    [StringLength(200)]
    [Display(Name = "Support Contact")]
    public string? SupportContact { get; set; }

    [StringLength(500)]
    [Display(Name = "Support Website")]
    public string? SupportWebsite { get; set; }

    // Configuration Management
    [Display(Name = "Approved for Use")]
    public bool IsApproved { get; set; } = false;

    [Display(Name = "Approval Date")]
    public DateTime? ApprovalDate { get; set; }

    [StringLength(256)]
    [Display(Name = "Approved By")]
    public string? ApprovedBy { get; set; }

    [StringLength(2000)]
    [Display(Name = "Approval Justification")]
    public string? ApprovalJustification { get; set; }

    [StringLength(2000)]
    [Display(Name = "Notes")]
    public string? Notes { get; set; }

    [StringLength(500)]
    [Display(Name = "Documentation URL")]
    public string? DocumentationURL { get; set; }

    // Status
    [Display(Name = "Is Active")]
    public bool IsActive { get; set; } = true;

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

    // Navigation properties
    public virtual ICollection<AssetSoftwareBaseline> AssetLinks { get; set; } = new List<AssetSoftwareBaseline>();
}

/// <summary>
/// Links an Asset to a Software Baseline
/// This allows many assets to share the same baseline software definition
/// </summary>
public class AssetSoftwareBaseline
{
    public int Id { get; set; }

    [Required]
    public int AssetId { get; set; }
    public virtual Asset? Asset { get; set; }

    [Required]
    public int SoftwareBaselineId { get; set; }
    public virtual SoftwareBaseline? SoftwareBaseline { get; set; }

    // Asset-specific overrides (optional)
    [Display(Name = "Installation Date")]
    public DateTime? InstallationDate { get; set; }

    [StringLength(500)]
    [Display(Name = "Installation Path")]
    public string? InstallationPath { get; set; }

    [Display(Name = "Install Size (MB)")]
    public decimal? InstallSizeMB { get; set; }

    [StringLength(2000)]
    [Display(Name = "Asset-Specific Notes")]
    public string? Notes { get; set; }

    // Audit Fields
    public DateTime LinkedDate { get; set; } = DateTime.UtcNow;

    [StringLength(256)]
    public string? LinkedBy { get; set; }

    public DateTime? LastModifiedDate { get; set; }

    [StringLength(256)]
    public string? ModifiedBy { get; set; }
}
