using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

/// <summary>
/// Represents a Control Correlation Identifier (CCI) from the DISA CCI List.
/// CCIs provide a standard identifier and definition to specify control implementation requirements.
/// </summary>
public class CCIControl
{
    public int Id { get; set; }

    // CCI Identification
    [Required]
    [MaxLength(20)]
    public string CCINumber { get; set; } = string.Empty; // e.g., "CCI-000001"

    // Status and Metadata
    [MaxLength(20)]
    public string? Status { get; set; } // draft, final, deprecated

    public DateTime? PublishDate { get; set; }

    [MaxLength(100)]
    public string? Contributor { get; set; } // e.g., "DISA FSO"

    // Definition
    [Required]
    public string Definition { get; set; } = string.Empty;

    // Type
    [MaxLength(50)]
    public string? Type { get; set; } // policy, technical, policy/technical

    // CCI List Metadata
    [MaxLength(50)]
    public string? CCIListVersion { get; set; } // e.g., "2025-01-23"

    public DateTime? CCIListPublishDate { get; set; }

    // Import Tracking
    public DateTime? ImportDate { get; set; }

    [MaxLength(100)]
    public string? ImportedBy { get; set; }

    [MaxLength(500)]
    public string? SourceFileName { get; set; }

    // Audit Fields
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public DateTime? LastModifiedDate { get; set; }

    [MaxLength(100)]
    public string? CreatedBy { get; set; }

    [MaxLength(100)]
    public string? ModifiedBy { get; set; }

    // Navigation Properties
    public virtual ICollection<CCIReference> References { get; set; } = [];

    // Search Helper
    public string? SearchableText { get; set; }
}

/// <summary>
/// Represents a reference from a CCI to a specific NIST control or other framework.
/// Each CCI can map to multiple framework controls across different versions.
/// </summary>
public class CCIReference
{
    public int Id { get; set; }

    // Foreign Key
    [Required]
    public int CCIControlId { get; set; }

    public virtual CCIControl? CCIControl { get; set; }

    // Reference Details
    [Required]
    [MaxLength(100)]
    public string Creator { get; set; } = string.Empty; // e.g., "NIST"

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty; // e.g., "NIST SP 800-53"

    [MaxLength(50)]
    public string? Version { get; set; } // e.g., "3", "4", "5", "Revision 4"

    [MaxLength(500)]
    public string? Location { get; set; } // URL to the framework

    [Required]
    [MaxLength(200)]
    public string Index { get; set; } = string.Empty; // e.g., "AC-1 a", "AC-2 (1)"

    // Parsed Index Components (for easier querying)
    [MaxLength(50)]
    public string? ControlFamily { get; set; } // e.g., "AC" (Access Control)

    [MaxLength(50)]
    public string? ControlNumber { get; set; } // e.g., "AC-1", "AC-2"

    [MaxLength(50)]
    public string? ControlEnhancement { get; set; } // e.g., "(1)", "(2)"

    [MaxLength(200)]
    public string? ControlPart { get; set; } // e.g., "a", "b 1", "a 1 (a)"

    // Audit
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}

public enum CCIStatus
{
    Draft,
    Final,
    Deprecated
}

public enum CCIType
{
    Policy,
    Technical,
    PolicyAndTechnical
}
