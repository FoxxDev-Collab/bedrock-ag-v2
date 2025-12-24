using Compliance_Tracker.Models;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using System.Text.Json;

namespace Compliance_Tracker.Services;

/// <summary>
/// Service for parsing CKL and CKLB checklist files
/// Returns findings that can be upserted into the database
/// </summary>
public class ChecklistParserService
{
    public async Task<(ScanImportHistory importHistory, List<AssetFinding> findings, List<STIGLibrary> stigLibraryItems)> ParseChecklistAsync(
        Stream fileStream, string fileName, string importedBy, int assetId, bool isJson = false)
    {
        if (isJson)
        {
            return await ParseCKLBAsync(fileStream, fileName, importedBy, assetId);
        }
        else
        {
            return await ParseCKLAsync(fileStream, fileName, importedBy, assetId);
        }
    }

    private async Task<(ScanImportHistory importHistory, List<AssetFinding> findings, List<STIGLibrary> stigLibraryItems)> ParseCKLAsync(
        Stream xmlStream, string fileName, string importedBy, int assetId)
    {
        var doc = await XDocument.LoadAsync(xmlStream, LoadOptions.None, CancellationToken.None);

        var root = doc.Root;
        if (root == null || root.Name != "CHECKLIST")
        {
            throw new InvalidOperationException("Invalid CKL file: no CHECKLIST root element");
        }

        // Extract asset information (for reference only - we use the selected assetId)
        var assetElement = root.Element("ASSET");
        var hostname = assetElement?.Element("HOST_NAME")?.Value;
        var ipAddress = assetElement?.Element("HOST_IP")?.Value;
        var role = assetElement?.Element("ROLE")?.Value;

        // Extract STIG information
        var istig = root.Descendants("iSTIG").FirstOrDefault();
        if (istig == null)
        {
            throw new InvalidOperationException("Invalid CKL file: no iSTIG element found");
        }

        var stigInfo = istig.Element("STIG_INFO");
        var stigId = GetStigData(stigInfo, "stigid");
        var title = GetStigData(stigInfo, "title");
        var version = GetStigData(stigInfo, "version");
        var releaseInfo = GetStigData(stigInfo, "releaseinfo");
        var filename = GetStigData(stigInfo, "filename");

        // Create import history record
        var importHistory = new ScanImportHistory
        {
            AssetId = assetId,
            ImportDate = DateTime.UtcNow,
            ImportedBy = importedBy,
            SourceFileName = fileName,
            ScanStartTime = DateTime.UtcNow,
            Hostname = hostname,
            IPAddresses = ipAddress,
            BenchmarkId = stigId ?? "Unknown",
            BenchmarkTitle = title,
            BenchmarkVersion = version,
            STIGId = stigId,
            ReleaseInfo = releaseInfo,
            ToolName = "Manual Checklist",
            ToolVersion = null
        };

        // Parse all vulnerabilities
        var vulns = istig.Elements("VULN").ToList();
        importHistory.TotalRulesProcessed = vulns.Count;

        var findings = new List<AssetFinding>();
        var stigLibraryItems = new List<STIGLibrary>();
        var scanDate = DateTime.UtcNow;

        foreach (var vuln in vulns)
        {
            var finding = ParseVulnerability(vuln, assetId, stigId ?? "Unknown", scanDate, fileName);
            findings.Add(finding);

            // Extract STIG Library data from the vulnerability
            var stigLibraryItem = ExtractSTIGLibraryFromVuln(vuln, stigId ?? "Unknown", title, version, releaseInfo, fileName, importedBy);
            if (stigLibraryItem != null)
            {
                stigLibraryItems.Add(stigLibraryItem);
            }
        }

        return (importHistory, findings, stigLibraryItems);
    }

    private async Task<(ScanImportHistory importHistory, List<AssetFinding> findings, List<STIGLibrary> stigLibraryItems)> ParseCKLBAsync(
        Stream jsonStream, string fileName, string importedBy, int assetId)
    {
        using var reader = new StreamReader(jsonStream);
        var jsonContent = await reader.ReadToEndAsync();
        var doc = JsonDocument.Parse(jsonContent);
        var root = doc.RootElement;

        // Extract target data (for reference only - we use the selected assetId)
        var targetData = root.GetProperty("target_data");
        var hostname = targetData.TryGetProperty("host_name", out var hn) ? hn.GetString() : null;
        var ipAddress = targetData.TryGetProperty("ip_address", out var ip) ? ip.GetString() : null;

        // Extract first STIG information (CKLB can contain multiple STIGs)
        var stigs = root.GetProperty("stigs");
        if (stigs.GetArrayLength() == 0)
        {
            throw new InvalidOperationException("Invalid CKLB file: no STIGs found");
        }

        var findings = new List<AssetFinding>();
        var stigLibraryItems = new List<STIGLibrary>();
        var scanDate = DateTime.UtcNow;
        int totalRules = 0;

        // Process all STIGs in the CKLB file
        foreach (var stig in stigs.EnumerateArray())
        {
            var displayName = stig.TryGetProperty("display_name", out var dn) ? dn.GetString() : null;
            var stigUuid = stig.TryGetProperty("stig_uuid", out var su) ? su.GetString() : null;
            var version = stig.TryGetProperty("version", out var ver) ? ver.GetString() : null;
            var release = stig.TryGetProperty("release", out var rel) ? rel.GetString() : null;

            var rules = stig.GetProperty("rules");
            totalRules += rules.GetArrayLength();

            foreach (var rule in rules.EnumerateArray())
            {
                var finding = ParseCKLBRule(rule, assetId, displayName ?? "Unknown", scanDate, fileName);
                findings.Add(finding);

                // Extract STIG Library data from the rule
                var stigLibraryItem = ExtractSTIGLibraryFromCKLBRule(rule, displayName ?? "Unknown", version, release, fileName, importedBy);
                if (stigLibraryItem != null)
                {
                    stigLibraryItems.Add(stigLibraryItem);
                }
            }
        }

        // Use first STIG for import history
        var firstStig = stigs[0];
        var benchmarkId = firstStig.TryGetProperty("display_name", out var bid) ? bid.GetString() : "Unknown";

        var importHistory = new ScanImportHistory
        {
            AssetId = assetId,
            ImportDate = DateTime.UtcNow,
            ImportedBy = importedBy,
            SourceFileName = fileName,
            ScanStartTime = scanDate,
            Hostname = hostname,
            IPAddresses = ipAddress,
            BenchmarkId = benchmarkId ?? "Unknown",
            BenchmarkTitle = root.TryGetProperty("title", out var t) ? t.GetString() : null,
            STIGId = benchmarkId ?? "Unknown",
            ToolName = "Manual Checklist",
            ToolVersion = null,
            TotalRulesProcessed = totalRules
        };

        return (importHistory, findings, stigLibraryItems);
    }

    private AssetFinding ParseVulnerability(XElement vuln, int assetId, string benchmarkId, DateTime scanDate, string sourceFileName)
    {
        var finding = new AssetFinding
        {
            AssetId = assetId,
            BenchmarkId = benchmarkId,
            LastScanDate = scanDate,
            FirstDetectedDate = scanDate,
            LastScanFileName = sourceFileName
        };

        // Extract STIG_DATA attributes
        var vulnNum = GetVulnAttribute(vuln, "Vuln_Num");
        var severity = GetVulnAttribute(vuln, "Severity");
        var groupTitle = GetVulnAttribute(vuln, "Group_Title");
        var ruleId = GetVulnAttribute(vuln, "Rule_ID");
        var ruleVer = GetVulnAttribute(vuln, "Rule_Ver");
        var ruleTitle = GetVulnAttribute(vuln, "Rule_Title");
        var weight = GetVulnAttribute(vuln, "Weight");
        var cciRefs = vuln.Elements("STIG_DATA")
            .Where(sd => sd.Element("VULN_ATTRIBUTE")?.Value == "CCI_REF")
            .Select(sd => sd.Element("ATTRIBUTE_DATA")?.Value)
            .Where(v => !string.IsNullOrEmpty(v))
            .ToList();

        // Extract status and finding details
        var status = vuln.Element("STATUS")?.Value ?? "Not_Reviewed";
        var findingDetails = vuln.Element("FINDING_DETAILS")?.Value;
        var comments = vuln.Element("COMMENTS")?.Value;

        // Map CKL status to XCCDF result format
        finding.Result = MapStatusToResult(status);
        finding.VulnId = vulnNum ?? string.Empty;
        finding.RuleId = ruleId ?? string.Empty;
        finding.RuleVersion = ruleVer;
        finding.Severity = severity?.ToLower();
        finding.CCIReferences = cciRefs.Any() ? string.Join(", ", cciRefs) : null;
        finding.Message = CombineMessages(findingDetails, comments);

        if (decimal.TryParse(weight, out var parsedWeight))
        {
            finding.Weight = parsedWeight;
        }

        // Determine CAT based on severity
        finding.CAT = severity?.ToLower() switch
        {
            "high" => "CAT I",
            "medium" => "CAT II",
            "low" => "CAT III",
            _ => null
        };

        return finding;
    }

    private AssetFinding ParseCKLBRule(JsonElement rule, int assetId, string benchmarkId, DateTime scanDate, string sourceFileName)
    {
        var finding = new AssetFinding
        {
            AssetId = assetId,
            BenchmarkId = benchmarkId,
            LastScanDate = scanDate,
            FirstDetectedDate = scanDate,
            LastScanFileName = sourceFileName
        };

        // Extract rule data
        var groupId = rule.TryGetProperty("group_id", out var gid) ? gid.GetString() : null;
        var ruleId = rule.TryGetProperty("rule_id", out var rid) ? rid.GetString() : null;
        var ruleVersion = rule.TryGetProperty("rule_version", out var rv) ? rv.GetString() : null;
        var severity = rule.TryGetProperty("severity", out var sev) ? sev.GetString() : null;
        var status = rule.TryGetProperty("status", out var st) ? st.GetString() : "not_reviewed";
        var findingDetails = rule.TryGetProperty("finding_details", out var fd) ? fd.GetString() : null;
        var comments = rule.TryGetProperty("comments", out var c) ? c.GetString() : null;
        var weight = rule.TryGetProperty("weight", out var w) ? w.GetString() : null;

        // Extract CCI references
        var cciRefs = new List<string>();
        if (rule.TryGetProperty("ccis", out var ccis) && ccis.ValueKind == JsonValueKind.Array)
        {
            foreach (var cci in ccis.EnumerateArray())
            {
                var cciValue = cci.GetString();
                if (!string.IsNullOrEmpty(cciValue))
                {
                    cciRefs.Add(cciValue);
                }
            }
        }

        // Map CKLB status to XCCDF result format
        finding.Result = MapStatusToResult(status);
        finding.VulnId = groupId ?? string.Empty; // In CKLB, group_id is the Vuln ID (V-XXXXX)
        finding.RuleId = ruleId ?? string.Empty;
        finding.RuleVersion = ruleVersion;
        finding.Severity = severity?.ToLower();
        finding.CCIReferences = cciRefs.Any() ? string.Join(", ", cciRefs) : null;
        finding.Message = CombineMessages(findingDetails, comments);

        if (decimal.TryParse(weight, out var parsedWeight))
        {
            finding.Weight = parsedWeight;
        }

        // Determine CAT based on severity
        finding.CAT = severity?.ToLower() switch
        {
            "high" => "CAT I",
            "medium" => "CAT II",
            "low" => "CAT III",
            _ => null
        };

        return finding;
    }

    private string? GetStigData(XElement? stigInfo, string sidName)
    {
        if (stigInfo == null) return null;

        return stigInfo.Elements("SI_DATA")
            .FirstOrDefault(si => si.Element("SID_NAME")?.Value == sidName)?
            .Element("SID_DATA")?.Value;
    }

    private string? GetVulnAttribute(XElement vuln, string attributeName)
    {
        return vuln.Elements("STIG_DATA")
            .FirstOrDefault(sd => sd.Element("VULN_ATTRIBUTE")?.Value == attributeName)?
            .Element("ATTRIBUTE_DATA")?.Value;
    }

    private string MapStatusToResult(string? status)
    {
        if (string.IsNullOrEmpty(status))
            return "notchecked";

        return status.ToLower().Replace("_", "") switch
        {
            "open" => "fail",
            "notafinding" => "pass",
            "notreviewed" => "notchecked",
            "notapplicable" => "notapplicable",
            _ => "notchecked"
        };
    }

    private string? CombineMessages(string? findingDetails, string? comments)
    {
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(findingDetails))
            parts.Add(findingDetails.Trim());

        if (!string.IsNullOrWhiteSpace(comments))
            parts.Add(comments.Trim());

        return parts.Any() ? string.Join("\n\n", parts) : null;
    }

    /// <summary>
    /// Extracts STIG Library data from a CKL VULN element
    /// </summary>
    private STIGLibrary? ExtractSTIGLibraryFromVuln(XElement vuln, string benchmarkId, string? benchmarkTitle, string? version, string? release, string sourceFileName, string importedBy)
    {
        var vulnId = GetVulnAttribute(vuln, "Vuln_Num");
        if (string.IsNullOrEmpty(vulnId))
            return null;

        var ruleId = GetVulnAttribute(vuln, "Rule_ID");
        if (string.IsNullOrEmpty(ruleId))
            return null;

        var stigLibrary = new STIGLibrary
        {
            BenchmarkId = benchmarkId,
            Title = benchmarkTitle ?? "Unknown",
            Version = version,
            Release = release,
            VulnId = vulnId,
            RuleId = ruleId,
            GroupId = GetVulnAttribute(vuln, "Group_Title"),
            RuleVersion = GetVulnAttribute(vuln, "Rule_Ver"),
            RuleTitle = GetVulnAttribute(vuln, "Rule_Title") ?? "Unknown",
            Severity = GetVulnAttribute(vuln, "Severity")?.ToLower() ?? "medium",
            VulnDiscussion = GetVulnAttribute(vuln, "Vuln_Discuss"),
            IAControls = GetVulnAttribute(vuln, "IA_Controls"),
            CheckContent = GetVulnAttribute(vuln, "Check_Content"),
            FixText = GetVulnAttribute(vuln, "Fix_Text"),
            FalsePositives = GetVulnAttribute(vuln, "False_Positives"),
            FalseNegatives = GetVulnAttribute(vuln, "False_Negatives"),
            Documentable = GetVulnAttribute(vuln, "Documentable"),
            Mitigations = GetVulnAttribute(vuln, "Mitigations"),
            SeverityOverrideGuidance = GetVulnAttribute(vuln, "Security_Override_Guidance"),
            PotentialImpacts = GetVulnAttribute(vuln, "Potential_Impact"),
            ThirdPartyTools = GetVulnAttribute(vuln, "Third_Party_Tools"),
            MitigationControl = GetVulnAttribute(vuln, "Mitigation_Control"),
            Responsibility = GetVulnAttribute(vuln, "Responsibility"),
            CheckContentRef = GetVulnAttribute(vuln, "Check_Content_Ref"),
            SourceFileName = sourceFileName,
            ImportDate = DateTime.UtcNow,
            ImportedBy = importedBy,
            CreatedDate = DateTime.UtcNow,
            CreatedBy = importedBy
        };

        // Extract CCI references
        var cciRefs = vuln.Elements("STIG_DATA")
            .Where(sd => sd.Element("VULN_ATTRIBUTE")?.Value == "CCI_REF")
            .Select(sd => sd.Element("ATTRIBUTE_DATA")?.Value)
            .Where(v => !string.IsNullOrEmpty(v))
            .ToList();

        if (cciRefs.Any())
        {
            stigLibrary.CCIReferences = string.Join(", ", cciRefs);
        }

        // Parse weight
        var weight = GetVulnAttribute(vuln, "Weight");
        if (decimal.TryParse(weight, out var parsedWeight))
        {
            stigLibrary.Weight = parsedWeight;
        }

        // Determine CAT based on severity
        stigLibrary.CAT = stigLibrary.Severity switch
        {
            "high" => "CAT I",
            "medium" => "CAT II",
            "low" => "CAT III",
            _ => null
        };

        // Build searchable text
        stigLibrary.SearchableText = $"{vulnId} {ruleId} {stigLibrary.RuleTitle} {stigLibrary.VulnDiscussion}";

        return stigLibrary;
    }

    /// <summary>
    /// Extracts STIG Library data from a CKLB rule element
    /// </summary>
    private STIGLibrary? ExtractSTIGLibraryFromCKLBRule(JsonElement rule, string benchmarkId, string? version, string? release, string sourceFileName, string importedBy)
    {
        var groupId = rule.TryGetProperty("group_id", out var gid) ? gid.GetString() : null;
        if (string.IsNullOrEmpty(groupId))
            return null;

        var ruleId = rule.TryGetProperty("rule_id", out var rid) ? rid.GetString() : null;
        if (string.IsNullOrEmpty(ruleId))
            return null;

        // Extract check_content_ref if it's an object
        string? checkContentRef = null;
        if (rule.TryGetProperty("check_content_ref", out var ccrObj) && ccrObj.ValueKind == JsonValueKind.Object)
        {
            if (ccrObj.TryGetProperty("name", out var ccrName))
            {
                checkContentRef = ccrName.GetString();
            }
        }

        var stigLibrary = new STIGLibrary
        {
            BenchmarkId = benchmarkId,
            Title = benchmarkId,
            Version = version,
            Release = release,
            VulnId = groupId ?? string.Empty, // In CKLB, group_id is the Vuln ID (V-XXXXX)
            RuleId = ruleId ?? string.Empty,
            RuleVersion = rule.TryGetProperty("rule_version", out var rv) ? rv.GetString() : null,
            RuleTitle = rule.TryGetProperty("rule_title", out var rt) ? rt.GetString() ?? "Unknown" : "Unknown",
            Severity = (rule.TryGetProperty("severity", out var sev) ? sev.GetString() : "medium")?.ToLower() ?? "medium",
            VulnDiscussion = rule.TryGetProperty("discussion", out var vd) ? vd.GetString() : null, // "discussion" not "vuln_discussion"
            IAControls = rule.TryGetProperty("ia_controls", out var ia) ? ia.GetString() : null,
            CheckContent = rule.TryGetProperty("check_content", out var cc) ? cc.GetString() : null,
            FixText = rule.TryGetProperty("fix_text", out var ft) ? ft.GetString() : null,
            FalsePositives = rule.TryGetProperty("false_positives", out var fp) ? fp.GetString() : null,
            FalseNegatives = rule.TryGetProperty("false_negatives", out var fn) ? fn.GetString() : null,
            Documentable = rule.TryGetProperty("documentable", out var doc) ? doc.GetString() : null,
            Mitigations = rule.TryGetProperty("mitigations", out var mit) ? mit.GetString() : null,
            SeverityOverrideGuidance = rule.TryGetProperty("security_override_guidance", out var sog) ? sog.GetString() : null, // "security_override_guidance"
            PotentialImpacts = rule.TryGetProperty("potential_impacts", out var pi) ? pi.GetString() : null,
            ThirdPartyTools = rule.TryGetProperty("third_party_tools", out var tpt) ? tpt.GetString() : null,
            MitigationControl = rule.TryGetProperty("mitigation_control", out var mc) ? mc.GetString() : null,
            Responsibility = rule.TryGetProperty("responsibility", out var resp) ? resp.GetString() : null,
            CheckContentRef = checkContentRef, // Extracted from object above
            GroupId = rule.TryGetProperty("group_title", out var gt) ? gt.GetString() : null,
            SourceFileName = sourceFileName,
            ImportDate = DateTime.UtcNow,
            ImportedBy = importedBy,
            CreatedDate = DateTime.UtcNow,
            CreatedBy = importedBy
        };

        // Extract CCI references
        var cciRefs = new List<string>();
        if (rule.TryGetProperty("ccis", out var ccis) && ccis.ValueKind == JsonValueKind.Array)
        {
            foreach (var cci in ccis.EnumerateArray())
            {
                var cciValue = cci.GetString();
                if (!string.IsNullOrEmpty(cciValue))
                {
                    cciRefs.Add(cciValue);
                }
            }
        }

        if (cciRefs.Any())
        {
            stigLibrary.CCIReferences = string.Join(", ", cciRefs);
        }

        // Parse weight
        var weight = rule.TryGetProperty("weight", out var w) ? w.GetString() : null;
        if (decimal.TryParse(weight, out var parsedWeight))
        {
            stigLibrary.Weight = parsedWeight;
        }

        // Determine CAT based on severity
        stigLibrary.CAT = stigLibrary.Severity switch
        {
            "high" => "CAT I",
            "medium" => "CAT II",
            "low" => "CAT III",
            _ => null
        };

        // Build searchable text
        stigLibrary.SearchableText = $"{groupId} {ruleId} {stigLibrary.RuleTitle} {stigLibrary.VulnDiscussion}";

        return stigLibrary;
    }
}
