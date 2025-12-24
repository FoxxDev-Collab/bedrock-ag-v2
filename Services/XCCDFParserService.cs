using Compliance_Tracker.Models;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace Compliance_Tracker.Services;

/// <summary>
/// Service for parsing XCCDF result files from SCAP scans
/// Supports both XCCDF 1.1 (ConfigOS) and XCCDF 1.2 (SCC) formats
/// Returns findings that can be upserted into the database
/// </summary>
public class XCCDFParserService
{
    private readonly ILogger<XCCDFParserService> _logger;

    // Supported XCCDF namespaces
    private static readonly XNamespace Xccdf12 = "http://checklists.nist.gov/xccdf/1.2";
    private static readonly XNamespace Xccdf11 = "http://checklists.nist.gov/xccdf/1.1";

    public XCCDFParserService(ILogger<XCCDFParserService> logger)
    {
        _logger = logger;
    }

    // Helper class to hold benchmark rule metadata
    private class BenchmarkRuleInfo
    {
        public string VulnId { get; set; } = string.Empty;
        public string RuleId { get; set; } = string.Empty;
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? Severity { get; set; }
        public string? FixText { get; set; }
        public string? CheckContent { get; set; }
        public List<string> CCIs { get; set; } = new();
        public List<string> LegacyIds { get; set; } = new();
        public decimal? Weight { get; set; }
    }

    public async Task<(ScanImportHistory importHistory, List<AssetFinding> findings)> ParseXCCDFAsync(
        Stream xmlStream, string fileName, string importedBy, int assetId)
    {
        var doc = await XDocument.LoadAsync(xmlStream, LoadOptions.None, CancellationToken.None);

        var root = doc.Root;
        if (root == null)
        {
            throw new InvalidOperationException("Invalid XCCDF file: no root element");
        }

        // Detect XCCDF version from namespace
        XNamespace cdf = DetectXccdfNamespace(root);

        // Build lookup dictionary from benchmark Group/Rule elements
        // This contains the full metadata (CCIs, title, description, etc.)
        var benchmarkRules = BuildBenchmarkRuleLookup(root, cdf);

        // Extract benchmark information
        var benchmarkId = root.Attribute("id")?.Value ?? "Unknown";
        var title = root.Element(cdf + "title")?.Value;
        var version = root.Element(cdf + "version")?.Value;

        // Extract rear-matter metadata (XCCDF 1.2 style)
        var rearMatter = root.Element(cdf + "rear-matter")?.Value ?? string.Empty;
        var stigId = ExtractRearMatterValue(rearMatter, "stigid");
        var releaseInfo = ExtractRearMatterValue(rearMatter, "releaseinfo");
        var classification = ExtractRearMatterValue(rearMatter, "classification");

        // Find the TestResult element
        var testResult = root.Descendants(cdf + "TestResult").FirstOrDefault();
        if (testResult == null)
        {
            throw new InvalidOperationException("Invalid XCCDF file: no TestResult element found. This may be a benchmark definition file rather than scan results.");
        }

        // Extract test result attributes
        var startTime = testResult.Attribute("start-time")?.Value;
        var endTime = testResult.Attribute("end-time")?.Value;
        var testSystem = testResult.Attribute("test-system")?.Value;

        DateTime scanStartTime = DateTime.UtcNow;
        if (DateTime.TryParse(startTime, out var parsedStartTime))
        {
            scanStartTime = parsedStartTime.ToUniversalTime();
        }

        DateTime? scanEndTime = null;
        if (DateTime.TryParse(endTime, out var parsedEndTime))
        {
            scanEndTime = parsedEndTime.ToUniversalTime();
        }

        // Extract target information
        var target = testResult.Element(cdf + "target")?.Value;
        var targetAddresses = testResult.Elements(cdf + "target-address").Select(e => e.Value).ToList();
        var ipAddresses = targetAddresses.Any() ? string.Join(", ", targetAddresses) : null;

        // Extract target-facts (XCCDF 1.1 ConfigOS style)
        var targetFacts = testResult.Element(cdf + "target-facts");
        string? fqdn = null;
        string? osName = null;
        string? osVersion = null;
        string? macAddress = null;

        if (targetFacts != null)
        {
            foreach (var fact in targetFacts.Elements(cdf + "fact"))
            {
                var factName = fact.Attribute("name")?.Value ?? "";
                var factValue = fact.Value;

                if (factName.Contains("host_name") && string.IsNullOrEmpty(target))
                {
                    target = factValue;
                }
                else if (factName.Contains("fqdn"))
                {
                    fqdn = factValue;
                }
                else if (factName.Contains("os_name"))
                {
                    osName = factValue;
                }
                else if (factName.Contains("os_version"))
                {
                    osVersion = factValue;
                }
                else if (factName.Contains("ipv4") && string.IsNullOrEmpty(ipAddresses))
                {
                    ipAddresses = factValue;
                }
                else if (factName.Contains("mac"))
                {
                    macAddress = factValue;
                }
            }
        }

        // Extract profile information
        var profile = testResult.Element(cdf + "profile");
        var profileId = profile?.Attribute("idref")?.Value;

        // Create import history record
        var importHistory = new ScanImportHistory
        {
            AssetId = assetId,
            ImportDate = DateTime.UtcNow,
            ImportedBy = importedBy,
            SourceFileName = fileName,
            ScanStartTime = scanStartTime,
            ScanEndTime = scanEndTime,
            Hostname = target,
            IPAddresses = ipAddresses,
            BenchmarkId = CleanBenchmarkId(benchmarkId),
            BenchmarkTitle = title,
            BenchmarkVersion = version,
            STIGId = stigId,
            ReleaseInfo = releaseInfo,
            ProfileId = profileId,
            TestSystem = testSystem
        };

        ParseTestSystem(testSystem, importHistory);

        // Parse all rule results
        var ruleResults = testResult.Elements(cdf + "rule-result").ToList();
        importHistory.TotalRulesProcessed = ruleResults.Count;

        var findings = new List<AssetFinding>();
        var cleanedBenchmarkId = CleanBenchmarkId(benchmarkId);

        foreach (var ruleResult in ruleResults)
        {
            var finding = ParseRuleResult(ruleResult, cdf, assetId, cleanedBenchmarkId, scanStartTime, fileName, benchmarkRules);
            findings.Add(finding);
        }

        return (importHistory, findings);
    }

    /// <summary>
    /// Build a lookup dictionary from benchmark Group/Rule elements.
    /// ConfigOS XCCDF 1.1 files have minimal data in rule-result elements,
    /// so we need to get CCIs, title, description, etc. from the benchmark definitions.
    /// </summary>
    private Dictionary<string, BenchmarkRuleInfo> BuildBenchmarkRuleLookup(XElement root, XNamespace cdf)
    {
        var lookup = new Dictionary<string, BenchmarkRuleInfo>(StringComparer.OrdinalIgnoreCase);

        // Find all Group elements (each Group contains a Rule)
        var groups = root.Descendants(cdf + "Group").ToList();
        _logger.LogInformation("XCCDF Debug: Found {GroupCount} Group elements with namespace {Namespace}",
            groups.Count, cdf.NamespaceName);

        // Debug: Check what elements exist at all
        var allElementNames = root.Descendants()
            .Select(e => e.Name.LocalName)
            .Distinct()
            .Take(30)
            .ToList();
        _logger.LogInformation("XCCDF Debug: Sample element names in document: {Elements}",
            string.Join(", ", allElementNames));

        foreach (var group in groups)
        {
            var groupId = group.Attribute("id")?.Value ?? "";
            var groupTitle = group.Element(cdf + "title")?.Value;

            // Extract VulnId from group id (e.g., "V-220769" or "V-220801 Part 1 of 4")
            var vulnIdMatch = Regex.Match(groupId, @"(V-\d+)");
            var vulnId = vulnIdMatch.Success ? vulnIdMatch.Groups[1].Value : groupId;

            // Find the Rule element within this Group
            var rule = group.Element(cdf + "Rule");
            if (rule == null)
            {
                _logger.LogWarning("XCCDF Debug: Group {GroupId} has no Rule element", groupId);
                continue;
            }

            var ruleId = rule.Attribute("id")?.Value ?? "";
            var severity = rule.Attribute("severity")?.Value;
            var weightAttr = rule.Attribute("weight")?.Value;

            // Debug: Log what child elements the Rule has
            var ruleChildElements = rule.Elements().Select(e => e.Name.LocalName).ToList();
            if (groups.IndexOf(group) < 3) // Only log first 3 for debugging
            {
                _logger.LogInformation("XCCDF Debug: Rule {RuleId} child elements: {Children}",
                    ruleId, ruleChildElements.Any() ? string.Join(", ", ruleChildElements) : "(none - self-closing tag)");
            }

            var ruleInfo = new BenchmarkRuleInfo
            {
                VulnId = vulnId,
                RuleId = ruleId,
                Title = rule.Element(cdf + "title")?.Value ?? groupTitle,
                Description = rule.Element(cdf + "description")?.Value,
                Severity = severity,
                FixText = rule.Element(cdf + "fixtext")?.Value,
                CheckContent = rule.Descendants(cdf + "check-content").FirstOrDefault()?.Value
            };

            if (decimal.TryParse(weightAttr, out var weight))
            {
                ruleInfo.Weight = weight;
            }

            // Extract ident elements (CCIs and legacy IDs) from Rule
            var idents = rule.Elements(cdf + "ident").ToList();
            if (groups.IndexOf(group) < 3)
            {
                _logger.LogInformation("XCCDF Debug: Rule {RuleId} has {IdentCount} ident elements",
                    ruleId, idents.Count);
            }

            foreach (var ident in idents)
            {
                var system = ident.Attribute("system")?.Value ?? "";
                var value = ident.Value;

                if (system.Contains("cci", StringComparison.OrdinalIgnoreCase))
                {
                    ruleInfo.CCIs.Add(value);
                }
                else if (system.Contains("legacy", StringComparison.OrdinalIgnoreCase))
                {
                    ruleInfo.LegacyIds.Add(value);
                    // Also capture V- legacy IDs
                    if (value.StartsWith("V-") && string.IsNullOrEmpty(ruleInfo.VulnId))
                    {
                        ruleInfo.VulnId = value;
                    }
                }
            }

            // Store by Rule ID for lookup during result parsing
            // The rule-result idref will match the Rule id
            if (!string.IsNullOrEmpty(ruleId))
            {
                lookup[ruleId] = ruleInfo;

                // Also store by the cleaned version (without _rule suffix) for flexibility
                var cleanedRuleId = ruleId.Replace("_rule", "");
                if (!lookup.ContainsKey(cleanedRuleId))
                {
                    lookup[cleanedRuleId] = ruleInfo;
                }
            }
        }

        // Log summary of what was found
        var rulesWithCCIs = lookup.Values.Count(r => r.CCIs.Any());
        var rulesWithDescription = lookup.Values.Count(r => !string.IsNullOrEmpty(r.Description));
        _logger.LogInformation("XCCDF Debug: Built lookup with {Total} rules, {WithCCI} have CCIs, {WithDesc} have descriptions",
            lookup.Count, rulesWithCCIs, rulesWithDescription);

        // Log a sample rule if we have any with CCIs
        var sampleWithCCI = lookup.Values.FirstOrDefault(r => r.CCIs.Any());
        if (sampleWithCCI != null)
        {
            _logger.LogInformation("XCCDF Debug: Sample rule with CCIs - RuleId={RuleId}, CCIs={CCIs}",
                sampleWithCCI.RuleId, string.Join(", ", sampleWithCCI.CCIs));
        }

        return lookup;
    }

    private AssetFinding ParseRuleResult(
        XElement ruleResult,
        XNamespace cdf,
        int assetId,
        string benchmarkId,
        DateTime scanDate,
        string sourceFileName,
        Dictionary<string, BenchmarkRuleInfo> benchmarkRules)
    {
        var finding = new AssetFinding
        {
            AssetId = assetId,
            BenchmarkId = benchmarkId,
            LastScanDate = scanDate,
            FirstDetectedDate = scanDate, // Will be preserved if finding already exists
            LastScanFileName = sourceFileName
        };

        // Rule identification
        var idref = ruleResult.Attribute("idref")?.Value;
        finding.RuleId = idref ?? "Unknown";

        // Try to find matching benchmark rule for additional metadata
        BenchmarkRuleInfo? benchmarkRule = null;
        if (!string.IsNullOrEmpty(idref))
        {
            // Try exact match first, then without _rule suffix
            if (!benchmarkRules.TryGetValue(idref, out benchmarkRule))
            {
                var cleanedIdref = idref.Replace("_rule", "");
                if (!benchmarkRules.TryGetValue(cleanedIdref, out benchmarkRule))
                {
                    // Log first few misses for debugging
                    _logger.LogDebug("XCCDF Debug: No benchmark match for idref={IdRef}", idref);
                }
            }

            if (benchmarkRule != null)
            {
                _logger.LogDebug("XCCDF Debug: Matched {IdRef} to benchmark rule with {CCICount} CCIs",
                    idref, benchmarkRule.CCIs.Count);
            }
        }

        // Extract STIG ID (full SV-XXXXrYYYY format) from idref
        // e.g., xccdf_mil.disa.stig_rule_SV-221593r960879_rule -> SV-221593r960879
        var stigIdMatch = Regex.Match(idref ?? "", @"(SV-\d+r?\d*)");
        if (stigIdMatch.Success)
        {
            finding.StigId = stigIdMatch.Value;
        }

        // Extract VulnID (V-XXXXX format) from idref as fallback
        // This will be overridden by the legacy ident or benchmark lookup if available
        var vulnIdFromRuleMatch = Regex.Match(idref ?? "", @"SV-(\d+)");
        if (vulnIdFromRuleMatch.Success)
        {
            finding.VulnId = "V-" + vulnIdFromRuleMatch.Groups[1].Value;
        }

        // Use benchmark rule VulnId if available (more reliable)
        if (benchmarkRule != null && !string.IsNullOrEmpty(benchmarkRule.VulnId))
        {
            finding.VulnId = benchmarkRule.VulnId;
        }

        // Extract attributes from rule-result (may be sparse in ConfigOS 1.1)
        var severityAttr = ruleResult.Attribute("severity")?.Value;
        finding.Severity = severityAttr ?? benchmarkRule?.Severity;

        var weight = ruleResult.Attribute("weight")?.Value;
        if (decimal.TryParse(weight, out var parsedWeight))
        {
            finding.Weight = parsedWeight;
        }
        else if (benchmarkRule?.Weight.HasValue == true)
        {
            finding.Weight = benchmarkRule.Weight.Value;
        }

        var timeAttr = ruleResult.Attribute("time")?.Value;
        if (DateTime.TryParse(timeAttr, out var parsedTime))
        {
            finding.CheckTime = parsedTime.ToUniversalTime();
        }

        finding.RuleVersion = ruleResult.Attribute("version")?.Value;

        // Result
        var result = ruleResult.Element(cdf + "result")?.Value;
        finding.Result = result ?? "unknown";

        // Extract identifiers from rule-result (XCCDF 1.2 style)
        var idents = ruleResult.Elements(cdf + "ident").ToList();
        var legacyIds = new List<string>();
        var cciRefs = new List<string>();

        foreach (var ident in idents)
        {
            var system = ident.Attribute("system")?.Value;
            var value = ident.Value;

            if (system?.Contains("legacy") == true)
            {
                legacyIds.Add(value);
                // The V- number is the VulnID we want
                if (value.StartsWith("V-"))
                {
                    finding.VulnId = value;
                }
            }
            else if (system?.Contains("cci") == true)
            {
                cciRefs.Add(value);
            }
        }

        // If no CCIs in rule-result, get from benchmark rule (ConfigOS 1.1 style)
        if (!cciRefs.Any() && benchmarkRule?.CCIs.Any() == true)
        {
            cciRefs.AddRange(benchmarkRule.CCIs);
        }

        // If no legacy IDs in rule-result, get from benchmark rule
        if (!legacyIds.Any() && benchmarkRule?.LegacyIds.Any() == true)
        {
            legacyIds.AddRange(benchmarkRule.LegacyIds);
            // Check for V- legacy IDs
            var vLegacy = benchmarkRule.LegacyIds.FirstOrDefault(l => l.StartsWith("V-"));
            if (!string.IsNullOrEmpty(vLegacy))
            {
                finding.VulnId = vLegacy;
            }
        }

        finding.LegacyIds = legacyIds.Any() ? string.Join(", ", legacyIds) : null;
        finding.CCIReferences = cciRefs.Any() ? string.Join(", ", cciRefs) : null;

        // Message/finding details - use benchmark description if no message in result
        var message = ruleResult.Element(cdf + "message")?.Value;
        finding.Message = message ?? benchmarkRule?.Description;

        // Check information
        var check = ruleResult.Element(cdf + "check");
        if (check != null)
        {
            finding.CheckSystem = check.Attribute("system")?.Value;
            var checkContentRef = check.Element(cdf + "check-content-ref");
            if (checkContentRef != null)
            {
                finding.CheckContentRef = checkContentRef.Attribute("name")?.Value;
            }
        }

        // Fix ID
        var fix = ruleResult.Element(cdf + "fix");
        finding.FixId = fix?.Attribute("id")?.Value;

        // Determine CAT based on severity - handle both formats
        // XCCDF 1.2 uses: high, medium, low
        // ConfigOS 1.1 uses: CAT I, CAT II, CAT III
        finding.CAT = NormalizeSeverityToCAT(finding.Severity);

        return finding;
    }

    /// <summary>
    /// Normalize severity to CAT format.
    /// Handles both XCCDF 1.2 (high/medium/low) and ConfigOS 1.1 (CAT I/II/III) formats.
    /// </summary>
    private string? NormalizeSeverityToCAT(string? severity)
    {
        if (string.IsNullOrEmpty(severity))
            return null;

        var normalized = severity.Trim().ToLower();

        // XCCDF 1.2 format
        if (normalized == "high") return "CAT I";
        if (normalized == "medium") return "CAT II";
        if (normalized == "low") return "CAT III";

        // ConfigOS 1.1 format - already CAT format, just normalize casing
        if (normalized.Contains("cat"))
        {
            if (normalized.Contains("i") && !normalized.Contains("ii") && !normalized.Contains("iii"))
                return "CAT I";
            if (normalized.Contains("iii"))
                return "CAT III";
            if (normalized.Contains("ii"))
                return "CAT II";
        }

        // Return original if unrecognized
        return severity;
    }

    private string CleanBenchmarkId(string benchmarkId)
    {
        // Remove XCCDF prefix: xccdf_mil.disa.stig_benchmark_Google_Chrome_Current_Windows -> Google_Chrome_Current_Windows
        var match = Regex.Match(benchmarkId, @"benchmark_(.+)$");
        return match.Success ? match.Groups[1].Value : benchmarkId;
    }

    private string? ExtractRearMatterValue(string rearMatter, string key)
    {
        // Format: key:--:value
        var pattern = $@"{key}:--:(.+?)(?:\n|$)";
        var match = Regex.Match(rearMatter, pattern);
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }

    private void ParseTestSystem(string? testSystem, ScanImportHistory importHistory)
    {
        if (string.IsNullOrEmpty(testSystem)) return;

        // Parse CPE format: cpe:/a:niwc:scc:5.11
        var parts = testSystem.Split(':');
        if (parts.Length >= 4)
        {
            importHistory.ToolName = parts[2].ToUpper(); // "scc"
            importHistory.ToolVersion = parts.Length > 3 ? parts[3] : null; // "5.11"
        }
    }

    /// <summary>
    /// Detects the XCCDF namespace version from the document root.
    /// Supports XCCDF 1.1 (ConfigOS) and XCCDF 1.2 (SCC).
    /// </summary>
    private XNamespace DetectXccdfNamespace(XElement root)
    {
        // Check root element's namespace
        var rootNs = root.Name.Namespace;

        if (rootNs == Xccdf12)
        {
            return Xccdf12;
        }

        if (rootNs == Xccdf11)
        {
            return Xccdf11;
        }

        // Check xmlns:cdf declaration
        var cdfNs = root.Attributes()
            .Where(a => a.IsNamespaceDeclaration && (a.Name.LocalName == "cdf" || a.Value.Contains("xccdf")))
            .Select(a => a.Value)
            .FirstOrDefault();

        if (cdfNs?.Contains("1.1") == true)
        {
            return Xccdf11;
        }

        if (cdfNs?.Contains("1.2") == true)
        {
            return Xccdf12;
        }

        // Check if any child element uses XCCDF 1.1
        var hasXccdf11Elements = root.Descendants().Any(e => e.Name.Namespace == Xccdf11);
        if (hasXccdf11Elements)
        {
            return Xccdf11;
        }

        // Default to XCCDF 1.2
        return Xccdf12;
    }
}
