using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models;

/// <summary>
/// Represents a SCAP/XCCDF scan session for a specific asset
/// </summary>
public class AssetScan
{
    public int Id { get; set; }

    // Asset Relationship - PRIMARY LINK
    [Required]
    public int AssetId { get; set; }
    public virtual Asset? Asset { get; set; }

    // XCCDF Metadata (informational only, not primary identifier)
    [MaxLength(255)]
    public string? Hostname { get; set; } // From XCCDF target

    [MaxLength(500)]
    public string? IPAddresses { get; set; } // Comma-separated list of IPs

    [MaxLength(100)]
    public string? MACAddress { get; set; }

    [MaxLength(100)]
    public string? TargetIdRef { get; set; } // SCC_FOXXLEGION7 format

    // Scan Metadata
    [Required]
    public DateTime ScanStartTime { get; set; }

    public DateTime? ScanEndTime { get; set; }

    [MaxLength(200)]
    public string? TestSystem { get; set; } // cpe:/a:niwc:scc:5.11

    [MaxLength(100)]
    public string? ToolName { get; set; } // SCC, SCAP Compliance Checker, etc.

    [MaxLength(50)]
    public string? ToolVersion { get; set; } // 5.11

    // Benchmark Information
    [Required]
    [MaxLength(255)]
    public string BenchmarkId { get; set; } = string.Empty; // Google_Chrome_Current_Windows

    [MaxLength(500)]
    public string? BenchmarkTitle { get; set; }

    [MaxLength(100)]
    public string? BenchmarkVersion { get; set; } // 002.010.009

    [MaxLength(100)]
    public string? STIGId { get; set; } // From rear-matter

    [MaxLength(500)]
    public string? ReleaseInfo { get; set; } // Release: 10 Benchmark Date: 24 Oct 2024

    // Profile Information
    [MaxLength(255)]
    public string? ProfileId { get; set; } // MAC-1_Classified, MAC-1_Public, etc.

    [MaxLength(200)]
    public string? ProfileTitle { get; set; }

    // Scan Results Summary
    public int TotalRules { get; set; }
    public int PassCount { get; set; }
    public int FailCount { get; set; }
    public int NotCheckedCount { get; set; }
    public int NotApplicableCount { get; set; }
    public int ErrorCount { get; set; }
    public int UnknownCount { get; set; }

    // Scoring
    public decimal? DefaultScore { get; set; } // 0-100
    public decimal? FlatScore { get; set; }
    public decimal? AbsoluteScore { get; set; }

    // Import Tracking
    public DateTime ImportDate { get; set; }

    [MaxLength(100)]
    public string? ImportedBy { get; set; }

    [Required]
    [MaxLength(500)]
    public string SourceFileName { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? SourceFilePath { get; set; }

    // Additional Metadata
    [MaxLength(50)]
    public string? Classification { get; set; } // UNCLASSIFIED, etc.

    public string? Notes { get; set; }

    public DateTime? LastModifiedDate { get; set; }

    [MaxLength(100)]
    public string? ModifiedBy { get; set; }

    // Computed Properties
    public double CompliancePercentage
    {
        get
        {
            if (TotalRules == 0) return 0;
            return Math.Round((double)PassCount / TotalRules * 100, 2);
        }
    }

    public int ApplicableRules
    {
        get
        {
            return TotalRules - NotApplicableCount;
        }
    }
}

/// <summary>
/// Represents an individual STIG finding result for an asset
/// Findings persist across scans and are updated when new scan results are imported
/// </summary>
public class AssetFinding
{
    public int Id { get; set; }

    // Asset Relationship - PRIMARY LINK
    [Required]
    public int AssetId { get; set; }
    public virtual Asset? Asset { get; set; }

    // Rule Identification
    [Required]
    [MaxLength(500)]
    public string RuleId { get; set; } = string.Empty; // Full XCCDF rule ID

    [MaxLength(50)]
    public string? VulnId { get; set; } // V-221593 (links to STIGLibrary)

    [MaxLength(50)]
    public string? GroupId { get; set; } // Group identifier

    [MaxLength(100)]
    public string? RuleVersion { get; set; } // DTBC-0061

    [MaxLength(100)]
    public string? StigId { get; set; } // SV-221593r960879

    // Legacy Identifiers
    [MaxLength(500)]
    public string? LegacyIds { get; set; } // Comma-separated: SV-96307, V-81593

    // CCI References
    [MaxLength(1000)]
    public string? CCIReferences { get; set; } // Comma-separated: CCI-000169

    // Result Information
    [Required]
    [MaxLength(50)]
    public string Result { get; set; } = string.Empty; // pass, fail, notchecked, notapplicable, error, unknown

    [MaxLength(50)]
    public string? Severity { get; set; } // high, medium, low

    [MaxLength(10)]
    public string? CAT { get; set; } // CAT I, CAT II, CAT III

    public decimal? Weight { get; set; } // 10.0

    public DateTime? CheckTime { get; set; }

    // Finding Details
    public string? Message { get; set; } // Detailed result analysis from XCCDF

    public string? FindingDetails { get; set; } // Additional context

    public string? Comments { get; set; } // User/analyst comments

    public string? SeverityOverride { get; set; }

    public string? SeverityJustification { get; set; }

    // Check Information
    [MaxLength(500)]
    public string? CheckSystem { get; set; } // http://oval.mitre.org/XMLSchema/oval-definitions-5

    [MaxLength(500)]
    public string? CheckContentRef { get; set; } // Reference to OVAL/OCIL definition

    [MaxLength(500)]
    public string? FixId { get; set; }

    // Remediation Tracking
    public bool IsRemediated { get; set; }

    public DateTime? RemediatedDate { get; set; }

    [MaxLength(100)]
    public string? RemediatedBy { get; set; }

    public string? RemediationNotes { get; set; }

    // Manual Override Protection - Prevents scan imports from overwriting manually verified findings
    public bool ManualOverride { get; set; }

    public DateTime? ManualOverrideDate { get; set; }

    [MaxLength(100)]
    public string? ManualOverrideBy { get; set; }

    [MaxLength(1000)]
    public string? ManualOverrideReason { get; set; }

    // Link to STP Test Case (if finding was verified through STP)
    public int? STPTestCaseId { get; set; }

    // Benchmark/STIG Association (to group findings by STIG)
    [MaxLength(255)]
    public string? BenchmarkId { get; set; }

    // Scan History Tracking
    public DateTime FirstDetectedDate { get; set; } // When this finding was first imported
    public DateTime LastScanDate { get; set; } // When this finding was last scanned/updated

    [MaxLength(500)]
    public string? LastScanFileName { get; set; } // Which file last updated this finding

    // Change Tracking
    public DateTime? LastStatusChangeDate { get; set; } // When result changed (e.g., fail -> pass)

    [MaxLength(50)]
    public string? PreviousResult { get; set; } // Previous result before last update

    // Link to STIG Library (computed, not stored)
    // This will be joined via VulnId -> STIGLibrary.VulnId

    public DateTime? LastModifiedDate { get; set; }

    [MaxLength(100)]
    public string? ModifiedBy { get; set; }
}
