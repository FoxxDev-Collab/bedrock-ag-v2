using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using Compliance_Tracker.Models;

namespace Compliance_Tracker.Services;

public class STIGXmlParserService
{
    public async Task<List<STIGLibrary>> ParseSTIGZipAsync(Stream zipStream, string fileName, string importedBy)
    {
        var allEntries = new List<STIGLibrary>();

        try
        {
            using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: true);

            foreach (var entry in archive.Entries)
            {
                // Only process XML files
                if (!entry.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                    continue;

                // Skip macOS metadata files
                if (entry.FullName.Contains("__MACOSX") || entry.Name.StartsWith("._"))
                    continue;

                using var entryStream = entry.Open();
                using var memoryStream = new MemoryStream();
                await entryStream.CopyToAsync(memoryStream);
                memoryStream.Position = 0;

                var entries = await ParseSTIGXmlAsync(memoryStream, entry.Name, importedBy);
                allEntries.AddRange(entries);
            }
        }
        catch (Exception ex)
        {
            throw new Exception($"Error parsing STIG ZIP file: {ex.Message}", ex);
        }

        return allEntries;
    }

    public async Task<List<STIGLibrary>> ParseMultipleSTIGZipsAsync(IEnumerable<Stream> zipStreams, IEnumerable<string> fileNames, string importedBy)
    {
        var allEntries = new List<STIGLibrary>();
        var streamList = zipStreams.ToList();
        var nameList = fileNames.ToList();

        for (int i = 0; i < streamList.Count; i++)
        {
            var stream = streamList[i];
            var fileName = nameList[i];

            try
            {
                // Check if it's a ZIP file
                if (fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    var entries = await ParseSTIGZipAsync(stream, fileName, importedBy);
                    allEntries.AddRange(entries);
                }
                else if (fileName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                {
                    var entries = await ParseSTIGXmlAsync(stream, fileName, importedBy);
                    allEntries.AddRange(entries);
                }
            }
            catch (Exception ex)
            {
                // Log error but continue with other files
                throw new Exception($"Error processing {fileName}: {ex.Message}", ex);
            }
        }

        return allEntries;
    }

    public async Task<List<STIGLibrary>> ParseSTIGXmlAsync(Stream xmlStream, string fileName, string importedBy)
    {
        var stigEntries = new List<STIGLibrary>();

        try
        {
            // Secure XML parsing settings to prevent XXE attacks (STIG SI-10 compliance)
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,        // Disable DTD processing
                XmlResolver = null,                             // Disable external entity resolution
                MaxCharactersFromEntities = 1024,              // Limit entity expansion
                MaxCharactersInDocument = 52428800,            // 50MB document limit
                Async = true
            };

            XDocument doc;
            using (var reader = XmlReader.Create(xmlStream, settings))
            {
                doc = await XDocument.LoadAsync(reader, LoadOptions.None, CancellationToken.None);
            }

            // Define namespaces
            XNamespace ns = "http://checklists.nist.gov/xccdf/1.1";
            XNamespace dc = "http://purl.org/dc/elements/1.1/";

            var benchmark = doc.Root;
            if (benchmark == null) return stigEntries;

            // Extract benchmark-level metadata
            string benchmarkId = benchmark.Attribute("id")?.Value ?? "Unknown";
            string title = benchmark.Element(ns + "title")?.Value ?? "Unknown STIG";
            string? description = benchmark.Element(ns + "description")?.Value;
            string? version = benchmark.Element(ns + "version")?.Value;

            // Parse release info
            var releaseInfo = benchmark.Element(ns + "plain-text")?.Value;
            string? release = null;
            DateTime? benchmarkDate = null;

            if (!string.IsNullOrEmpty(releaseInfo))
            {
                // Parse "Release: 11 Benchmark Date: 02 Jul 2025"
                var parts = releaseInfo.Split(new[] { "Benchmark Date:" }, StringSplitOptions.None);
                if (parts.Length > 0)
                {
                    release = parts[0].Replace("Release:", "").Trim();
                }
                if (parts.Length > 1 && DateTime.TryParse(parts[1].Trim(), out DateTime parsedDate))
                {
                    benchmarkDate = parsedDate;
                }
            }

            // Parse status date
            var statusElement = benchmark.Element(ns + "status");
            DateTime? statusDate = null;
            if (statusElement?.Attribute("date") != null)
            {
                if (DateTime.TryParse(statusElement.Attribute("date")?.Value, out DateTime parsedStatusDate))
                {
                    statusDate = parsedStatusDate;
                }
            }
            string? status = statusElement?.Value;

            // Extract reference information
            var reference = benchmark.Element(ns + "reference");
            string? dcPublisher = reference?.Element(dc + "publisher")?.Value;
            string? dcSource = reference?.Element(dc + "source")?.Value;

            // Parse all Group elements (which contain rules)
            var groups = benchmark.Elements(ns + "Group");

            foreach (var group in groups)
            {
                var groupId = group.Attribute("id")?.Value;
                var srgTitle = group.Element(ns + "title")?.Value;

                // Each group contains one Rule
                var rule = group.Element(ns + "Rule");
                if (rule == null) continue;

                var stigEntry = new STIGLibrary
                {
                    // Benchmark info
                    BenchmarkId = benchmarkId,
                    Title = title,
                    Description = description,
                    Version = version,
                    Release = release,
                    BenchmarkDate = benchmarkDate,
                    StatusDate = statusDate,
                    Status = status,

                    // Group info
                    GroupId = groupId,
                    VulnId = groupId ?? "Unknown", // V-221558
                    SRGTitle = srgTitle,

                    // Rule info
                    RuleId = rule.Attribute("id")?.Value ?? "Unknown",
                    Severity = rule.Attribute("severity")?.Value ?? "medium",
                    Weight = decimal.TryParse(rule.Attribute("weight")?.Value, out decimal weight) ? weight : 10.0m,

                    RuleVersion = rule.Element(ns + "version")?.Value,
                    RuleTitle = rule.Element(ns + "title")?.Value ?? "Unknown Rule",

                    // Reference info
                    DCPublisher = dcPublisher,
                    DCSource = dcSource,

                    // File metadata
                    SourceFileName = fileName,
                    ImportDate = DateTime.UtcNow,
                    ImportedBy = importedBy,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = importedBy
                };

                // Determine CAT based on severity
                stigEntry.CAT = stigEntry.Severity.ToLower() switch
                {
                    "high" => "CAT I",
                    "medium" => "CAT II",
                    "low" => "CAT III",
                    _ => "CAT II"
                };

                // Parse description (contains VulnDiscussion and other fields)
                var descElement = rule.Element(ns + "description");
                if (descElement != null)
                {
                    string descText = descElement.Value;

                    // Extract VulnDiscussion
                    stigEntry.VulnDiscussion = ExtractXmlSection(descText, "VulnDiscussion");
                    stigEntry.FalsePositives = ExtractXmlSection(descText, "FalsePositives");
                    stigEntry.FalseNegatives = ExtractXmlSection(descText, "FalseNegatives");
                    stigEntry.Documentable = ExtractXmlSection(descText, "Documentable");
                    stigEntry.Mitigations = ExtractXmlSection(descText, "Mitigations");
                    stigEntry.SeverityOverrideGuidance = ExtractXmlSection(descText, "SeverityOverrideGuidance");
                    stigEntry.PotentialImpacts = ExtractXmlSection(descText, "PotentialImpacts");
                    stigEntry.ThirdPartyTools = ExtractXmlSection(descText, "ThirdPartyTools");
                    stigEntry.MitigationControl = ExtractXmlSection(descText, "MitigationControl");
                    stigEntry.Responsibility = ExtractXmlSection(descText, "Responsibility");
                    stigEntry.IAControls = ExtractXmlSection(descText, "IAControls");
                }

                // Extract reference metadata from rule
                var ruleRef = rule.Element(ns + "reference");
                if (ruleRef != null)
                {
                    stigEntry.DCType = ruleRef.Element(dc + "type")?.Value;
                    stigEntry.DCSubject = ruleRef.Element(dc + "subject")?.Value;
                    stigEntry.DCIdentifier = ruleRef.Element(dc + "identifier")?.Value;
                }

                // Extract ident elements (CCI and Legacy IDs)
                var idents = rule.Elements(ns + "ident");
                var cciList = new List<string>();
                var legacyList = new List<string>();

                foreach (var ident in idents)
                {
                    var system = ident.Attribute("system")?.Value;
                    var value = ident.Value;

                    if (!string.IsNullOrEmpty(value))
                    {
                        if (system?.Contains("cci") == true)
                        {
                            cciList.Add(value);
                        }
                        else if (system?.Contains("legacy") == true)
                        {
                            legacyList.Add(value);
                        }
                    }
                }

                stigEntry.CCIReferences = cciList.Any() ? string.Join(", ", cciList) : null;
                stigEntry.LegacyIds = legacyList.Any() ? string.Join(", ", legacyList) : null;

                // Extract fix text
                var fixtext = rule.Element(ns + "fixtext");
                if (fixtext != null)
                {
                    stigEntry.FixId = fixtext.Attribute("fixref")?.Value;
                    stigEntry.FixText = fixtext.Value;
                }

                // Extract check content
                var check = rule.Element(ns + "check");
                if (check != null)
                {
                    stigEntry.CheckId = check.Attribute("system")?.Value;

                    var checkContentRef = check.Element(ns + "check-content-ref");
                    stigEntry.CheckContentRef = checkContentRef?.Attribute("href")?.Value;

                    var checkContent = check.Element(ns + "check-content");
                    stigEntry.CheckContent = checkContent?.Value;
                }

                // Build searchable text for full-text search
                stigEntry.SearchableText = BuildSearchableText(stigEntry);

                stigEntries.Add(stigEntry);
            }
        }
        catch (Exception ex)
        {
            throw new Exception($"Error parsing STIG XML file: {ex.Message}", ex);
        }

        return stigEntries;
    }

    private static string? ExtractXmlSection(string text, string sectionName)
    {
        if (string.IsNullOrEmpty(text)) return null;

        var startTag = $"<{sectionName}>";
        var endTag = $"</{sectionName}>";

        var startIndex = text.IndexOf(startTag);
        if (startIndex < 0) return null;

        var contentStart = startIndex + startTag.Length;
        var endIndex = text.IndexOf(endTag, contentStart);
        if (endIndex < 0) return null;

        var content = text.Substring(contentStart, endIndex - contentStart).Trim();
        return string.IsNullOrEmpty(content) ? null : content;
    }

    private static string BuildSearchableText(STIGLibrary stig)
    {
        var parts = new List<string?>
        {
            stig.VulnId,
            stig.RuleId,
            stig.RuleVersion,
            stig.GroupId,
            stig.SRGTitle,
            stig.RuleTitle,
            stig.VulnDiscussion,
            stig.FixText,
            stig.CheckContent,
            stig.CCIReferences,
            stig.Severity,
            stig.CAT
        };

        return string.Join(" ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    }
}
