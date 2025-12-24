# STIG Analysis & Comparison Feature

## Overview

This enhanced feature provides comprehensive STIG analysis and comparison capabilities, allowing users to:

1. **Compare Scan Results Over Time** - Side-by-side comparison of scan results from different dates
2. **Track Security Posture Trends** - Historical analysis of compliance improvements/degradations
3. **Compare STIG Benchmark Versions** - Analyze changes between different versions of STIG benchmarks
4. **Maintain Version History** - Keep multiple versions of STIG benchmarks instead of overwriting

## Key Features

### 1. Scan Result Comparisons

**Purpose**: Compare scan results for the same asset at different points in time to track security improvements.

**Features**:
- Side-by-side comparison of findings (oldest vs newest, or any two scans)
- Automatic categorization of changes:
  - **Improved**: Findings that changed from fail ? pass
  - **Degraded**: Findings that changed from pass ? fail
  - **New**: Findings that appeared in the newer scan
  - **Removed**: Findings that no longer appear
  - **Unchanged**: Findings with the same result
- Severity-based impact analysis (track critical changes)
- Filtering by status, severity, and search
- Compliance percentage tracking over time

**Use Cases**:
- Demonstrate security posture improvements to management
- Identify regressions after system updates
- Track remediation effectiveness
- Generate compliance trend reports

### 2. Benchmark Version Comparisons

**Purpose**: Analyze what changed between different versions of the same STIG benchmark.

**Features**:
- Compare any two versions of a STIG benchmark
- Track rule additions and removals
- Identify content changes:
  - Severity changes (upgrades/downgrades)
  - Check content modifications
  - Fix text updates
  - Vulnerability discussion updates
  - CCI reference changes
- Version history tracking
- Impact analysis for new requirements

**Use Cases**:
- Plan testing efforts when new STIG versions are released
- Understand what new requirements have been added
- Identify rules that have been deprecated
- Assess impact of severity changes on compliance status
- Document changes for security documentation

### 3. Trend Analysis

**Purpose**: Visualize security posture changes across multiple scans over time.

**Features**:
- Multi-scan comparison (3+ scans)
- Trend direction identification:
  - Compliance percentage trends
  - Critical findings trends
  - Open findings trends
- Time-series analysis
- Trend classifications: Improving, Declining, Stable, Insufficient Data

**Use Cases**:
- Executive dashboards showing security improvements
- Identify patterns in security posture
- Demonstrate compliance journey
- Early warning for declining security posture

## Implementation Details

### New Models

#### ScanComparisonModel
Compares two scan results for the same asset.

```csharp
public class ScanComparisonModel
{
    public AssetScan? OlderScan { get; set; }
    public AssetScan? NewerScan { get; set; }
    public Asset? Asset { get; set; }
    public List<FindingComparison> FindingComparisons { get; set; }
    
    // Summary statistics
    public int TotalFindings { get; set; }
    public int Improved { get; set; }
    public int Degraded { get; set; }
    public int New { get; set; }
    public int Removed { get; set; }
    public int Unchanged { get; set; }
}
```

#### BenchmarkComparisonModel
Compares two versions of a STIG benchmark.

```csharp
public class BenchmarkComparisonModel
{
    public Benchmark? OlderBenchmark { get; set; }
    public Benchmark? NewerBenchmark { get; set; }
    public List<RuleComparison> RuleComparisons { get; set; }
    
    // Summary statistics
    public int AddedRules { get; set; }
    public int RemovedRules { get; set; }
    public int ModifiedRules { get; set; }
    public int UnchangedRules { get; set; }
}
```

### Controller: STIGComparisonController

**Actions**:
- `Index` - Main comparison dashboard showing available comparisons
- `CompareScanResults` - Compare two scan results side-by-side
- `CompareBenchmarks` - Compare two benchmark versions
- `TrendAnalysis` - Multi-scan trend analysis for an asset
- `BenchmarkVersionHistory` - View version history for a benchmark

### Views

1. **Index.cshtml** - Main comparison dashboard
   - Lists assets with multiple scans
   - Lists benchmarks with multiple versions
   - Quick access to comparisons

2. **CompareScanResults.cshtml** - Scan comparison view
   - Scan selector (dropdown for choosing scans)
   - Summary statistics cards
   - Severity breakdown of changes
   - Filterable comparison table
   - Status-based filtering

3. **CompareBenchmarks.cshtml** - Benchmark comparison view
   - Version selector
   - Summary statistics
   - Content change analysis
   - Rule-by-rule comparison
   - Detailed change tracking

4. **TrendAnalysis.cshtml** - Historical trends (to be implemented)
   - Charts showing compliance over time
   - Critical findings trends
   - Open findings trends

### Enhanced Benchmark Model

Added fields to support version tracking:
- `ImportDate` - When this version was imported
- `ImportedBy` - Who imported this version
- `SourceFileName` - Original filename

### Database Migration

Required migration to add new fields to `Benchmarks` table:

```bash
dotnet ef migrations add AddBenchmarkVersionTracking
dotnet ef database update
```

## Usage Guide

### For Security Analysts

#### Comparing Scan Results

1. Navigate to **STIG Analysis** from the main menu or click **Compare Scans** on an asset details page
2. Select an asset from the list
3. Choose two scans to compare (defaults to oldest vs newest)
4. Review the summary statistics:
   - Total findings compared
   - Improved/degraded counts
   - New/removed findings
   - Severity-based changes
5. Use filters to focus on specific changes:
   - Filter by status (improved, degraded, new, removed)
   - Filter by severity (CAT I, II, III)
   - Search by Vuln ID
6. Export or document findings for compliance reports

#### Comparing Benchmark Versions

1. Navigate to **STIG Analysis** ? **Benchmarks with Multiple Versions**
2. Select a benchmark to compare
3. Choose two versions (defaults to oldest vs newest)
4. Review summary statistics:
   - Total rules in each version
   - Rules added/removed
   - Rules modified
5. Use filters to focus on specific changes
6. Review detailed changes for planning:
   - Severity changes
   - Check content updates
   - Fix text modifications

### For Compliance Officers

1. Use scan comparisons to demonstrate security improvements over time
2. Generate trend reports showing compliance percentage increases
3. Document remediation effectiveness with before/after comparisons
4. Track critical findings resolution progress

### For System Administrators

1. Compare scans before and after system updates to identify regressions
2. Use trend analysis to schedule maintenance windows
3. Identify persistent issues that need architectural changes
4. Plan patch management based on STIG version changes

## Best Practices

### Scan Result Comparisons
- Compare scans after major remediation efforts to measure effectiveness
- Use quarterly comparisons for trend reporting
- Focus on degraded findings to prevent security regressions
- Document improved findings for compliance evidence

### Benchmark Version Comparisons
- Review new STIG versions when released by DISA
- Compare current compliance against new requirements
- Plan testing efforts based on added/modified rules
- Document changes for security documentation updates
- Prioritize testing for severity upgrades

### Version History Management
- Import new STIG benchmarks without overwriting existing versions
- Maintain at least 2-3 recent versions for comparison
- Archive very old versions after documenting changes
- Document significant changes in version notes

## Technical Notes

### Performance Considerations
- Scan comparisons are optimized for large datasets
- Benchmark comparisons cache rule lookups
- Filtering is client-side for responsive UX
- Consider pagination for very large rule sets (1000+)

### Data Integrity
- FindingComparison linking is based on VulnId (primary) or RuleId (fallback)
- Benchmark versions are linked by BenchmarkId
- Scan history is preserved indefinitely for trending
- Version metadata is captured at import time

### Future Enhancements
- Export comparison results to Excel/PDF
- Scheduled comparison reports
- Email notifications for significant changes
- API endpoints for programmatic access
- Chart visualizations for trend analysis
- Customizable comparison templates
- Compliance scoring algorithms
- AI-powered change impact analysis

## Troubleshooting

### "No scans found for comparison"
- Ensure at least 2 scans have been imported for the asset
- Check that scan imports completed successfully
- Verify asset association during import

### "No versions found for benchmark"
- Import the STIG benchmark multiple times (different versions)
- Ensure version information is included in STIG XML
- Check that imports didn't overwrite (use version history mode)

### Comparison shows all "New" or "Removed"
- Verify scans are for the same benchmark
- Check that VulnId mapping is consistent
- Ensure STIG Library is populated for both scan dates

## Related Features

- **Asset Results** - View current scan results
- **STIG Library** - Browse all STIG rules and benchmarks
- **Checklists** - Generate compliance checklists from findings
- **Security Test Plans** - Create test plans from findings
- **POAMs** - Track remediation for failed findings

## References

- DISA STIG Viewer: https://public.cyber.mil/stigs/
- SCAP Compliance Checker: https://www.niwcatlantic.navy.mil/scap/
- NIST SP 800-53: https://csrc.nist.gov/publications/detail/sp/800-53/rev-5/final

## Support

For issues or feature requests, contact the development team or create a GitHub issue.

---

**Last Updated**: January 2025  
**Version**: 1.0.0  
**Author**: BedrockAG Development Team
