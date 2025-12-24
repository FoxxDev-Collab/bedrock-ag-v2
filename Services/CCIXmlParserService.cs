using System.Text.RegularExpressions;
using System.Xml.Linq;
using Compliance_Tracker.Models;

namespace Compliance_Tracker.Services;

public class CCIXmlParserService
{
    public async Task<(List<CCIControl> controls, string version, DateTime? publishDate)> ParseCCIListXmlAsync(Stream xmlStream, string fileName, string importedBy)
    {
        var controls = new List<CCIControl>();
        string version = "Unknown";
        DateTime? publishDate = null;

        try
        {
            var doc = await XDocument.LoadAsync(xmlStream, LoadOptions.None, CancellationToken.None);

            // Define namespace
            XNamespace ns = "http://iase.disa.mil/cci";

            var root = doc.Root;
            if (root == null) return (controls, version, publishDate);

            // Extract metadata
            var metadata = root.Element(ns + "metadata");
            if (metadata != null)
            {
                version = metadata.Element(ns + "version")?.Value ?? "Unknown";
                var publishDateStr = metadata.Element(ns + "publishdate")?.Value;
                if (!string.IsNullOrEmpty(publishDateStr) && DateTime.TryParse(publishDateStr, out DateTime parsed))
                {
                    publishDate = parsed;
                }
            }

            // Parse all CCI items
            var cciItems = root.Element(ns + "cci_items")?.Elements(ns + "cci_item");
            if (cciItems == null) return (controls, version, publishDate);

            foreach (var item in cciItems)
            {
                var cciNumber = item.Attribute("id")?.Value;
                if (string.IsNullOrEmpty(cciNumber)) continue;

                var control = new CCIControl
                {
                    CCINumber = cciNumber,
                    Status = item.Element(ns + "status")?.Value,
                    Contributor = item.Element(ns + "contributor")?.Value,
                    Definition = item.Element(ns + "definition")?.Value ?? string.Empty,
                    CCIListVersion = version,
                    CCIListPublishDate = publishDate,
                    SourceFileName = fileName,
                    ImportDate = DateTime.UtcNow,
                    ImportedBy = importedBy,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = importedBy
                };

                // Parse publish date
                var pubDateStr = item.Element(ns + "publishdate")?.Value;
                if (!string.IsNullOrEmpty(pubDateStr) && DateTime.TryParse(pubDateStr, out DateTime cciPubDate))
                {
                    control.PublishDate = cciPubDate;
                }

                // Parse type(s) - can have multiple <type> elements
                var types = item.Elements(ns + "type").Select(t => t.Value).ToList();
                if (types.Any())
                {
                    control.Type = string.Join(", ", types);
                }

                // Parse references
                var references = item.Element(ns + "references")?.Elements(ns + "reference");
                if (references != null)
                {
                    foreach (var reference in references)
                    {
                        var creator = reference.Attribute("creator")?.Value;
                        var title = reference.Attribute("title")?.Value;
                        var refVersion = reference.Attribute("version")?.Value;
                        var location = reference.Attribute("location")?.Value;
                        var index = reference.Attribute("index")?.Value;

                        if (string.IsNullOrEmpty(creator) || string.IsNullOrEmpty(title) || string.IsNullOrEmpty(index))
                            continue;

                        var cciRef = new CCIReference
                        {
                            Creator = creator,
                            Title = title,
                            Version = refVersion,
                            Location = location,
                            Index = index,
                            CreatedDate = DateTime.UtcNow
                        };

                        // Parse the index to extract control components
                        ParseControlIndex(index, cciRef);

                        control.References.Add(cciRef);
                    }
                }

                // Build searchable text
                control.SearchableText = BuildSearchableText(control);

                controls.Add(control);
            }
        }
        catch (Exception ex)
        {
            throw new Exception($"Error parsing CCI List XML file: {ex.Message}", ex);
        }

        return (controls, version, publishDate);
    }

    private static void ParseControlIndex(string index, CCIReference reference)
    {
        // Examples: "AC-1 a", "AC-2 (1)", "AC-1 a 1 (a)", "PM-1.1 (i)"

        // Extract control family (2-3 letters at start)
        var familyMatch = Regex.Match(index, @"^([A-Z]{2,3})");
        if (familyMatch.Success)
        {
            reference.ControlFamily = familyMatch.Value;
        }

        // Extract control number (family + hyphen + number, including decimals)
        var controlMatch = Regex.Match(index, @"^([A-Z]{2,3}-\d+(?:\.\d+)?)");
        if (controlMatch.Success)
        {
            reference.ControlNumber = controlMatch.Value;
        }

        // Extract enhancement (parenthesized number)
        var enhancementMatch = Regex.Match(index, @"\((\d+)\)");
        if (enhancementMatch.Success)
        {
            reference.ControlEnhancement = $"({enhancementMatch.Groups[1].Value})";
        }

        // Extract control part (everything after control number and enhancement)
        var partPattern = @"^[A-Z]{2,3}-\d+(?:\.\d+)?\s*(?:\(\d+\))?\s*(.+)$";
        var partMatch = Regex.Match(index, partPattern);
        if (partMatch.Success && partMatch.Groups.Count > 1)
        {
            reference.ControlPart = partMatch.Groups[1].Value.Trim();
        }
    }

    private static string BuildSearchableText(CCIControl control)
    {
        var parts = new List<string?>
        {
            control.CCINumber,
            control.Definition,
            control.Type,
            control.Status,
            string.Join(" ", control.References.Select(r => $"{r.Title} {r.Index}"))
        };

        return string.Join(" ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    }
}
