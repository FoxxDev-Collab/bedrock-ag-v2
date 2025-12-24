using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

public class STIGLibrary
{
    public int Id { get; set; }

    // Benchmark Information
    [Required]
    [MaxLength(200)]
    public string BenchmarkId { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    [MaxLength(50)]
    public string? Version { get; set; }

    [MaxLength(100)]
    public string? Release { get; set; }

    public DateTime? BenchmarkDate { get; set; }

    public DateTime? StatusDate { get; set; }

    [MaxLength(50)]
    public string? Status { get; set; }

    // Rule/Group Information
    [Required]
    [MaxLength(50)]
    public string VulnId { get; set; } = string.Empty; // V-221558

    [Required]
    [MaxLength(100)]
    public string RuleId { get; set; } = string.Empty; // SV-221558r960804_rule

    [MaxLength(50)]
    public string? GroupId { get; set; }

    [MaxLength(50)]
    public string? RuleVersion { get; set; } // DTBC-0001

    [MaxLength(100)]
    public string? SRGTitle { get; set; } // SRG-APP-000039

    // Severity and Classification
    [Required]
    [MaxLength(20)]
    public string Severity { get; set; } = "medium"; // low, medium, high

    public decimal Weight { get; set; } = 10.0m;

    [MaxLength(50)]
    public string? CAT { get; set; } // Category (CAT I, II, III)

    // Rule Details
    [Required]
    public string RuleTitle { get; set; } = string.Empty;

    public string? VulnDiscussion { get; set; }

    public string? FalsePositives { get; set; }

    public string? FalseNegatives { get; set; }

    public string? Documentable { get; set; }

    public string? Mitigations { get; set; }

    public string? SeverityOverrideGuidance { get; set; }

    public string? PotentialImpacts { get; set; }

    public string? ThirdPartyTools { get; set; }

    public string? MitigationControl { get; set; }

    public string? Responsibility { get; set; }

    public string? IAControls { get; set; }

    // Fix Information
    [MaxLength(100)]
    public string? FixId { get; set; }

    public string? FixText { get; set; }

    // Check Information
    [MaxLength(100)]
    public string? CheckId { get; set; }

    public string? CheckContent { get; set; }

    [MaxLength(200)]
    public string? CheckContentRef { get; set; }

    // CCI (Control Correlation Identifier)
    [MaxLength(500)]
    public string? CCIReferences { get; set; } // Comma-separated CCI-XXXXXX

    // Legacy Identifiers
    [MaxLength(500)]
    public string? LegacyIds { get; set; } // Comma-separated legacy IDs

    // Reference Information
    [MaxLength(200)]
    public string? DCPublisher { get; set; }

    [MaxLength(200)]
    public string? DCSource { get; set; }

    [MaxLength(200)]
    public string? DCType { get; set; }

    [MaxLength(200)]
    public string? DCSubject { get; set; }

    [MaxLength(100)]
    public string? DCIdentifier { get; set; }

    // Compliance Tracking
    public bool IsApplicable { get; set; } = true;

    public bool IsImplemented { get; set; } = false;

    public DateTime? ImplementationDate { get; set; }

    [MaxLength(1000)]
    public string? ImplementationNotes { get; set; }

    [MaxLength(500)]
    public string? ComplianceStatus { get; set; } // Open, NotAFinding, Not_Applicable, Not_Reviewed

    // File Metadata
    [MaxLength(500)]
    public string? SourceFileName { get; set; }

    public DateTime? ImportDate { get; set; }

    [MaxLength(100)]
    public string? ImportedBy { get; set; }

    // Audit Fields
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public DateTime? LastModifiedDate { get; set; }

    [MaxLength(100)]
    public string? CreatedBy { get; set; }

    [MaxLength(100)]
    public string? ModifiedBy { get; set; }

    // Search Helper - Concatenated searchable text
    public string? SearchableText { get; set; }
}

public enum STIGSeverity
{
    Low,
    Medium,
    High
}

public enum STIGComplianceStatus
{
    NotReviewed,
    Open,
    NotAFinding,
    NotApplicable
}

public enum STIGCategory
{
    CAT_I,   // High
    CAT_II,  // Medium
    CAT_III  // Low
}
