using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Compliance_Tracker.Models;

/// <summary>
/// Software Lifecycle Management
/// Tracks software installations, licenses, versions, and compliance for cyber security programs
/// </summary>
public class Software
{
    public int Id { get; set; }

    // Basic Software Information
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

    // Installation Information
    [Display(Name = "Installation Date")]
    public DateTime? InstallationDate { get; set; }

    [StringLength(500)]
    [Display(Name = "Installation Path")]
    public string? InstallationPath { get; set; }

    [Display(Name = "Install Size (MB)")]
    public decimal? InstallSizeMB { get; set; }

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

    [Display(Name = "License Cost")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal? LicenseCost { get; set; }

    [StringLength(100)]
    [Display(Name = "Purchase Order Number")]
    public string? PurchaseOrderNumber { get; set; }

    [Display(Name = "Is Licensed")]
    public bool IsLicensed { get; set; } = true;

    // Version and Update Management
    [StringLength(100)]
    [Display(Name = "Latest Available Version")]
    public string? LatestVersion { get; set; }

    [Display(Name = "Last Update Check")]
    public DateTime? LastUpdateCheck { get; set; }

    [Display(Name = "Auto Update Enabled")]
    public bool AutoUpdateEnabled { get; set; } = false;

    [Display(Name = "Last Patched Date")]
    public DateTime? LastPatchedDate { get; set; }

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
    public string? CVEReferences { get; set; } // Comma-separated CVE IDs

    [Display(Name = "STIG Compliant")]
    public bool? IsSTIGCompliant { get; set; }

    [Display(Name = "FISMA Approved")]
    public bool? IsFISMAApproved { get; set; }

    [Display(Name = "ATO Status")]
    public ATOStatus? ATOStatus { get; set; }

    [Display(Name = "ATO Expiration Date")]
    public DateTime? ATOExpirationDate { get; set; }

    // Support and Maintenance
    [Display(Name = "Support End Date")]
    public DateTime? SupportEndDate { get; set; }

    [Display(Name = "Extended Support End Date")]
    public DateTime? ExtendedSupportEndDate { get; set; }

    [StringLength(200)]
    [Display(Name = "Support Contact")]
    public string? SupportContact { get; set; }

    [StringLength(100)]
    [Display(Name = "Support Phone")]
    public string? SupportPhone { get; set; }

    [StringLength(200)]
    [Display(Name = "Support Email")]
    public string? SupportEmail { get; set; }

    [StringLength(500)]
    [Display(Name = "Support Website")]
    public string? SupportWebsite { get; set; }

    // Hash and Integrity
    [StringLength(128)]
    [Display(Name = "SHA256 Hash")]
    public string? SHA256Hash { get; set; }

    [StringLength(64)]
    [Display(Name = "MD5 Hash")]
    public string? MD5Hash { get; set; }

    [Display(Name = "Digital Signature Verified")]
    public bool? DigitalSignatureVerified { get; set; }

    [StringLength(500)]
    [Display(Name = "Digital Signature Issuer")]
    public string? DigitalSignatureIssuer { get; set; }

    // Configuration Management
    [StringLength(100)]
    [Display(Name = "Configuration Management ID")]
    public string? ConfigurationManagementID { get; set; }

    [Display(Name = "Is Baseline Software")]
    public bool IsBaselineSoftware { get; set; } = false;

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

    // Additional Information
    [StringLength(2000)]
    [Display(Name = "Notes")]
    public string? Notes { get; set; }

    [StringLength(500)]
    [Display(Name = "Documentation URL")]
    public string? DocumentationURL { get; set; }

    // Relationship to Asset
    [Required(ErrorMessage = "Asset is required")]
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

// Enums for Software Management

public enum SoftwareCategory
{
    [Display(Name = "Operating System")]
    OperatingSystem,
    [Display(Name = "Application")]
    Application,
    [Display(Name = "Database")]
    Database,
    [Display(Name = "Middleware")]
    Middleware,
    [Display(Name = "Security Software")]
    SecuritySoftware,
    [Display(Name = "Development Tool")]
    DevelopmentTool,
    [Display(Name = "Utility")]
    Utility,
    [Display(Name = "Firmware")]
    Firmware,
    [Display(Name = "Driver")]
    Driver,
    [Display(Name = "Web Server")]
    WebServer,
    [Display(Name = "Virtualization")]
    Virtualization,
    [Display(Name = "Backup/Recovery")]
    BackupRecovery,
    [Display(Name = "Monitoring")]
    Monitoring,
    [Display(Name = "Other")]
    Other
}

public enum SoftwareType
{
    [Display(Name = "Commercial")]
    Commercial,
    [Display(Name = "Open Source")]
    OpenSource,
    [Display(Name = "Freeware")]
    Freeware,
    [Display(Name = "Shareware")]
    Shareware,
    [Display(Name = "Government Off-the-Shelf (GOTS)")]
    GOTS,
    [Display(Name = "Custom/In-House")]
    Custom,
    [Display(Name = "Trial/Evaluation")]
    Trial
}

public enum LicenseType
{
    [Display(Name = "Commercial")]
    Commercial,
    [Display(Name = "Perpetual")]
    Perpetual,
    [Display(Name = "Subscription")]
    Subscription,
    [Display(Name = "Volume License")]
    VolumeLicense,
    [Display(Name = "Site License")]
    SiteLicense,
    [Display(Name = "Enterprise License")]
    EnterpriseLicense,
    [Display(Name = "Open Source")]
    OpenSource,
    [Display(Name = "Freeware")]
    Freeware,
    [Display(Name = "GNU GPL")]
    GPL,
    [Display(Name = "MIT License")]
    MIT,
    [Display(Name = "Apache License")]
    Apache,
    [Display(Name = "BSD License")]
    BSD,
    [Display(Name = "Trial/Evaluation")]
    Trial,
    [Display(Name = "Government License")]
    GovernmentLicense,
    [Display(Name = "Other")]
    Other
}

public enum SecurityStatus
{
    [Display(Name = "Unknown")]
    Unknown,
    [Display(Name = "Secure")]
    Secure,
    [Display(Name = "Vulnerable")]
    Vulnerable,
    [Display(Name = "Critical Vulnerabilities")]
    CriticalVulnerabilities,
    [Display(Name = "Under Investigation")]
    UnderInvestigation,
    [Display(Name = "Patched")]
    Patched,
    [Display(Name = "End of Life")]
    EndOfLife
}

public enum ComplianceStatus
{
    [Display(Name = "Under Review")]
    UnderReview,
    [Display(Name = "Compliant")]
    Compliant,
    [Display(Name = "Non-Compliant")]
    NonCompliant,
    [Display(Name = "Conditionally Compliant")]
    ConditionallyCompliant,
    [Display(Name = "Exempted")]
    Exempted,
    [Display(Name = "Not Applicable")]
    NotApplicable
}

public enum ATOStatus
{
    [Display(Name = "Not Required")]
    NotRequired,
    [Display(Name = "In Progress")]
    InProgress,
    [Display(Name = "Approved")]
    Approved,
    [Display(Name = "Denied")]
    Denied,
    [Display(Name = "Expired")]
    Expired,
    [Display(Name = "Renewal Required")]
    RenewalRequired
}
