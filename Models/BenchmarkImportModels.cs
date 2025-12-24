namespace BedrockAG.Models;

/// <summary>
/// Comparison result between importing and existing benchmark versions
/// </summary>
public enum VersionComparison
{
    New,        // No existing benchmark with this ID
    Newer,      // Importing version is newer than current
    Same,       // Same version already exists
    Older       // Importing version is older than current
}

/// <summary>
/// Action to take when importing a benchmark
/// </summary>
public enum ImportAction
{
    CreateNew,      // First time importing this benchmark
    AddNewVersion,  // Add as new version, keep old versions
    SkipExisting    // Don't import, already exists
}

/// <summary>
/// Information about an existing benchmark version in the database
/// </summary>
public class ExistingBenchmarkVersion
{
    public int Id { get; set; }
    public string BenchmarkId { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string? Release { get; set; }
    public bool IsCurrentVersion { get; set; }
    public DateTime ImportDate { get; set; }
    public string? ImportedBy { get; set; }
    public int RuleCount { get; set; }
}

/// <summary>
/// Preview result from analyzing an uploaded file before import
/// </summary>
public class BenchmarkImportPreview
{
    public string TempFileId { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;

    // Parsed benchmark metadata
    public string BenchmarkId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string? Release { get; set; }
    public string? Description { get; set; }

    // Rule statistics
    public int RuleCount { get; set; }
    public int HighCount { get; set; }
    public int MediumCount { get; set; }
    public int LowCount { get; set; }

    // Existing benchmark info
    public bool ExistsInDatabase { get; set; }
    public List<ExistingBenchmarkVersion> ExistingVersions { get; set; } = new();
    public string? CurrentVersion { get; set; }
    public VersionComparison Comparison { get; set; }

    // Suggested action based on analysis
    public ImportAction SuggestedAction { get; set; }

    // Error information if parsing failed
    public bool ParseSuccess { get; set; } = true;
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Request to execute a benchmark import
/// </summary>
public class BenchmarkImportRequest
{
    public string TempFileId { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public ImportAction Action { get; set; }
    public bool SetAsCurrentVersion { get; set; } = true;
}

/// <summary>
/// Request for bulk import of multiple benchmarks
/// </summary>
public class BulkBenchmarkImportRequest
{
    public List<BenchmarkImportRequest> Imports { get; set; } = new();
}

/// <summary>
/// Result from importing a single benchmark
/// </summary>
public class BenchmarkImportResult
{
    public bool Success { get; set; }
    public string BenchmarkId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public ImportAction ActionTaken { get; set; }

    // Created/updated record ID
    public int? BenchmarkRecordId { get; set; }

    // Import statistics
    public int RulesImported { get; set; }
    public int RulesSkipped { get; set; }
    public int RulesUpdated { get; set; }

    // Error information
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Result from bulk import operation
/// </summary>
public class BulkBenchmarkImportResult
{
    public bool OverallSuccess { get; set; }
    public int TotalProcessed { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public int SkippedCount { get; set; }
    public List<BenchmarkImportResult> Results { get; set; } = new();
}

/// <summary>
/// Metadata extracted from a STIG benchmark file
/// </summary>
public class BenchmarkMetadata
{
    public string BenchmarkId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string? Release { get; set; }
    public string? Description { get; set; }
    public DateTime? ReleaseDate { get; set; }
    public string? Publisher { get; set; }
    public string? Source { get; set; }

    // Parsed rules
    public List<STIGRuleData> Rules { get; set; } = new();
}

/// <summary>
/// Individual STIG rule data parsed from file
/// </summary>
public class STIGRuleData
{
    public string VulnId { get; set; } = string.Empty;
    public string RuleId { get; set; } = string.Empty;
    public string? GroupId { get; set; }
    public string? Severity { get; set; }
    public string? CAT { get; set; }
    public string? RuleTitle { get; set; }
    public string? Description { get; set; }
    public string? FixText { get; set; }
    public string? CheckContent { get; set; }
    public string? CCIs { get; set; }
    public string? LegacyIds { get; set; }
    public string? STIGRef { get; set; }
}
