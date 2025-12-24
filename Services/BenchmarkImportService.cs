using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using BedrockAG.Models;
using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Services;

/// <summary>
/// Service for importing STIG benchmarks with version-aware handling
/// </summary>
public class BenchmarkImportService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<BenchmarkImportService> _logger;
    private readonly string _tempStoragePath;

    public BenchmarkImportService(ApplicationDbContext context, ILogger<BenchmarkImportService> logger, IWebHostEnvironment env)
    {
        _context = context;
        _logger = logger;
        _tempStoragePath = Path.Combine(env.ContentRootPath, "App_Data", "TempUploads");

        // Ensure temp directory exists
        if (!Directory.Exists(_tempStoragePath))
        {
            Directory.CreateDirectory(_tempStoragePath);
        }
    }

    /// <summary>
    /// Analyze an uploaded file and return preview information without importing
    /// </summary>
    public async Task<BenchmarkImportPreview> AnalyzeFileAsync(IFormFile file, string importedBy)
    {
        var preview = new BenchmarkImportPreview
        {
            OriginalFileName = file.FileName
        };

        try
        {
            // Save file temporarily
            var tempFileId = Guid.NewGuid().ToString("N");
            var tempFilePath = Path.Combine(_tempStoragePath, $"{tempFileId}{Path.GetExtension(file.FileName)}");

            using (var stream = new FileStream(tempFilePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            preview.TempFileId = tempFileId;

            // Parse the file to extract metadata
            BenchmarkMetadata? metadata = null;

            using (var stream = new FileStream(tempFilePath, FileMode.Open, FileAccess.Read))
            {
                if (file.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    metadata = await ParseZipMetadataAsync(stream, file.FileName);
                }
                else if (file.FileName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                {
                    metadata = await ParseXmlMetadataAsync(stream, file.FileName);
                }
            }

            if (metadata == null)
            {
                preview.ParseSuccess = false;
                preview.ErrorMessage = "Could not parse benchmark metadata from file.";
                return preview;
            }

            // Populate preview from metadata
            preview.BenchmarkId = metadata.BenchmarkId;
            preview.Title = metadata.Title;
            preview.Version = metadata.Version;
            preview.Release = metadata.Release;
            preview.Description = metadata.Description;
            preview.RuleCount = metadata.Rules.Count;
            preview.HighCount = metadata.Rules.Count(r => r.Severity?.ToLower() == "high");
            preview.MediumCount = metadata.Rules.Count(r => r.Severity?.ToLower() == "medium");
            preview.LowCount = metadata.Rules.Count(r => r.Severity?.ToLower() == "low");

            // Check for existing versions in Benchmarks table first
            var existingVersions = await _context.Benchmarks
                .Where(b => b.BenchmarkId == metadata.BenchmarkId)
                .OrderByDescending(b => b.Version)
                .Select(b => new ExistingBenchmarkVersion
                {
                    Id = b.Id,
                    BenchmarkId = b.BenchmarkId,
                    Version = b.Version ?? "",
                    Release = b.Release,
                    IsCurrentVersion = b.IsCurrentVersion,
                    ImportDate = b.ImportDate,
                    ImportedBy = b.ImportedBy,
                    RuleCount = b.TotalRules
                })
                .ToListAsync();

            // IMPORTANT: Also check STIGLibrary for legacy imports that didn't create Benchmark records
            if (!existingVersions.Any())
            {
                var stigLibraryVersions = await _context.STIGLibrary
                    .Where(s => s.BenchmarkId == metadata.BenchmarkId)
                    .GroupBy(s => new { s.BenchmarkId, s.Version, s.Release, s.Title })
                    .Select(g => new ExistingBenchmarkVersion
                    {
                        Id = 0, // No Benchmark record exists
                        BenchmarkId = g.Key.BenchmarkId,
                        Version = g.Key.Version ?? "",
                        Release = g.Key.Release,
                        IsCurrentVersion = true, // Assume legacy import is current
                        ImportDate = g.Max(s => s.ImportDate) ?? DateTime.MinValue,
                        ImportedBy = g.Max(s => s.ImportedBy),
                        RuleCount = g.Count()
                    })
                    .OrderByDescending(v => v.Version)
                    .ToListAsync();

                if (stigLibraryVersions.Any())
                {
                    existingVersions = stigLibraryVersions;
                    _logger.LogInformation(
                        "Found {Count} existing version(s) in STIGLibrary for {BenchmarkId} (legacy import without Benchmark record)",
                        stigLibraryVersions.Count, metadata.BenchmarkId);
                }
            }

            preview.ExistingVersions = existingVersions;
            preview.ExistsInDatabase = existingVersions.Any();

            if (preview.ExistsInDatabase)
            {
                var currentVersion = existingVersions.FirstOrDefault(v => v.IsCurrentVersion)
                    ?? existingVersions.FirstOrDefault(); // Fall back to first if no current marked
                preview.CurrentVersion = currentVersion != null
                    ? $"{currentVersion.Version}{(string.IsNullOrEmpty(currentVersion.Release) ? "" : "R" + currentVersion.Release)}"
                    : null;

                // Determine version comparison - include release number for accurate comparison
                var importingVersionStr = $"{metadata.Version}{(string.IsNullOrEmpty(metadata.Release) ? "" : "R" + metadata.Release)}";
                preview.Comparison = CompareVersions(importingVersionStr, preview.CurrentVersion);

                // Check if exact version already exists (same Version AND Release)
                var exactMatch = existingVersions.Any(v =>
                    v.Version == metadata.Version &&
                    (v.Release == metadata.Release || (string.IsNullOrEmpty(v.Release) && string.IsNullOrEmpty(metadata.Release))));

                if (exactMatch)
                {
                    preview.Comparison = VersionComparison.Same;
                    preview.SuggestedAction = ImportAction.SkipExisting;
                }
                else
                {
                    preview.SuggestedAction = ImportAction.AddNewVersion;
                }
            }
            else
            {
                preview.Comparison = VersionComparison.New;
                preview.SuggestedAction = ImportAction.CreateNew;
            }

            preview.ParseSuccess = true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing file {FileName}", file.FileName);
            preview.ParseSuccess = false;
            preview.ErrorMessage = $"Error analyzing file: {ex.Message}";
        }

        return preview;
    }

    /// <summary>
    /// Analyze multiple files and return previews for all
    /// </summary>
    public async Task<List<BenchmarkImportPreview>> AnalyzeMultipleFilesAsync(List<IFormFile> files, string importedBy)
    {
        var previews = new List<BenchmarkImportPreview>();

        foreach (var file in files)
        {
            var preview = await AnalyzeFileAsync(file, importedBy);
            previews.Add(preview);
        }

        return previews;
    }

    /// <summary>
    /// Execute import based on user's selected action
    /// Handles ZIP files with multiple XCCDF benchmarks (e.g., Instance + Database STIGs)
    /// </summary>
    public async Task<BenchmarkImportResult> ImportBenchmarkAsync(BenchmarkImportRequest request, string importedBy)
    {
        var result = new BenchmarkImportResult();

        try
        {
            // Find the temp file
            var tempFiles = Directory.GetFiles(_tempStoragePath, $"{request.TempFileId}.*");
            if (!tempFiles.Any())
            {
                result.Success = false;
                result.ErrorMessage = "Temporary file not found. Please re-upload the file.";
                return result;
            }

            var tempFilePath = tempFiles.First();

            // Parse ALL benchmarks from the file (ZIP may contain multiple)
            var allMetadata = new List<BenchmarkMetadata>();

            using (var stream = new FileStream(tempFilePath, FileMode.Open, FileAccess.Read))
            {
                if (tempFilePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    allMetadata = await ParseAllZipMetadataAsync(stream, request.OriginalFileName, parseRules: true);
                }
                else if (tempFilePath.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                {
                    var metadata = await ParseXmlMetadataAsync(stream, request.OriginalFileName, parseRules: true);
                    if (metadata != null) allMetadata.Add(metadata);
                }
            }

            if (!allMetadata.Any())
            {
                result.Success = false;
                result.ErrorMessage = "Could not parse benchmark data from file.";
                return result;
            }

            // Use first benchmark for result summary (for backwards compatibility)
            var primaryMetadata = allMetadata.First();
            result.BenchmarkId = primaryMetadata.BenchmarkId;
            result.Title = primaryMetadata.Title;
            result.Version = primaryMetadata.Version;
            result.ActionTaken = request.Action;

            if (request.Action == ImportAction.SkipExisting)
            {
                result.Success = true;
                result.RulesSkipped = allMetadata.Sum(m => m.Rules.Count);
                CleanupTempFile(request.TempFileId);
                return result;
            }

            // Import ALL benchmarks found in the file
            int totalAdded = 0, totalUpdated = 0, totalSkipped = 0;
            var importedBenchmarks = new List<string>();

            foreach (var metadata in allMetadata)
            {
                _logger.LogInformation("Importing benchmark {BenchmarkId} v{Version} from ZIP",
                    metadata.BenchmarkId, metadata.Version);

                // Create or update Benchmark record
                var benchmark = await CreateOrUpdateBenchmarkAsync(metadata, request, importedBy);
                if (result.BenchmarkRecordId == 0) result.BenchmarkRecordId = benchmark.Id;

                // Import rules to STIGLibrary
                var importStats = await ImportRulesToLibraryAsync(metadata, importedBy, request.Action == ImportAction.AddNewVersion);

                totalAdded += importStats.Added;
                totalUpdated += importStats.Updated;
                totalSkipped += importStats.Skipped;

                // Update benchmark statistics
                await UpdateBenchmarkStatisticsAsync(benchmark.Id, metadata.BenchmarkId);

                importedBenchmarks.Add($"{metadata.BenchmarkId} v{metadata.Version}");

                _logger.LogInformation(
                    "Imported benchmark {BenchmarkId} v{Version}: {Added} added, {Updated} updated, {Skipped} skipped",
                    metadata.BenchmarkId, metadata.Version, importStats.Added, importStats.Updated, importStats.Skipped);
            }

            result.RulesImported = totalAdded;
            result.RulesUpdated = totalUpdated;
            result.RulesSkipped = totalSkipped;
            result.Success = true;

            // Update title to show all imported benchmarks if multiple
            if (allMetadata.Count > 1)
            {
                result.Title = $"{allMetadata.Count} STIGs imported: {string.Join(", ", importedBenchmarks)}";
            }

            // Clean up temp file
            CleanupTempFile(request.TempFileId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing benchmark from {TempFileId}", request.TempFileId);
            result.Success = false;
            result.ErrorMessage = $"Error importing benchmark: {ex.Message}";
        }

        return result;
    }

    /// <summary>
    /// Execute bulk import for multiple benchmarks
    /// </summary>
    public async Task<BulkBenchmarkImportResult> ImportMultipleBenchmarksAsync(BulkBenchmarkImportRequest request, string importedBy)
    {
        var result = new BulkBenchmarkImportResult
        {
            TotalProcessed = request.Imports.Count
        };

        foreach (var import in request.Imports)
        {
            var importResult = await ImportBenchmarkAsync(import, importedBy);
            result.Results.Add(importResult);

            if (importResult.Success)
            {
                if (importResult.ActionTaken == ImportAction.SkipExisting)
                {
                    result.SkippedCount++;
                }
                else
                {
                    result.SuccessCount++;
                }
            }
            else
            {
                result.FailedCount++;
            }
        }

        result.OverallSuccess = result.FailedCount == 0;
        return result;
    }

    /// <summary>
    /// Create a new Benchmark record or update existing based on import action
    /// </summary>
    private async Task<Benchmark> CreateOrUpdateBenchmarkAsync(BenchmarkMetadata metadata, BenchmarkImportRequest request, string importedBy)
    {
        Benchmark benchmark;

        if (request.Action == ImportAction.CreateNew)
        {
            // Create new benchmark record
            benchmark = new Benchmark
            {
                BenchmarkId = metadata.BenchmarkId,
                Title = metadata.Title,
                Description = metadata.Description,
                Version = metadata.Version,
                Release = metadata.Release,
                BenchmarkDate = metadata.ReleaseDate,
                Publisher = metadata.Publisher,
                Source = metadata.Source,
                IsCurrentVersion = true,
                ImportDate = DateTime.UtcNow,
                ImportedBy = importedBy,
                SourceFileName = request.OriginalFileName,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = importedBy
            };

            _context.Benchmarks.Add(benchmark);
            await _context.SaveChangesAsync();
        }
        else // AddNewVersion
        {
            // Find current version to link as previous
            var currentVersion = await _context.Benchmarks
                .Where(b => b.BenchmarkId == metadata.BenchmarkId && b.IsCurrentVersion)
                .FirstOrDefaultAsync();

            // Create new version record
            benchmark = new Benchmark
            {
                BenchmarkId = metadata.BenchmarkId,
                Title = metadata.Title,
                Description = metadata.Description,
                Version = metadata.Version,
                Release = metadata.Release,
                BenchmarkDate = metadata.ReleaseDate,
                Publisher = metadata.Publisher,
                Source = metadata.Source,
                IsCurrentVersion = request.SetAsCurrentVersion,
                PreviousVersionId = currentVersion?.Id,
                ImportDate = DateTime.UtcNow,
                ImportedBy = importedBy,
                SourceFileName = request.OriginalFileName,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = importedBy,
                VersionNotes = $"Imported as new version. Previous version: {currentVersion?.Version}"
            };

            // If this is the new current version, unmark the old one
            if (request.SetAsCurrentVersion && currentVersion != null)
            {
                currentVersion.IsCurrentVersion = false;
                currentVersion.LastModifiedDate = DateTime.UtcNow;
                currentVersion.ModifiedBy = importedBy;
            }

            _context.Benchmarks.Add(benchmark);
            await _context.SaveChangesAsync();
        }

        return benchmark;
    }

    /// <summary>
    /// Import rules to STIGLibrary table
    /// IMPORTANT: This method is VERSION-AWARE - it will NOT overwrite rules from different versions
    /// </summary>
    private async Task<(int Added, int Updated, int Skipped)> ImportRulesToLibraryAsync(BenchmarkMetadata metadata, string importedBy, bool isNewVersion)
    {
        int added = 0, updated = 0, skipped = 0;

        foreach (var rule in metadata.Rules)
        {
            // ALWAYS check with version AND release to avoid overwriting different releases
            // This ensures that importing V2R5 doesn't overwrite V2R2 rules
            var existing = await _context.STIGLibrary
                .FirstOrDefaultAsync(s =>
                    s.VulnId == rule.VulnId &&
                    s.BenchmarkId == metadata.BenchmarkId &&
                    s.Version == metadata.Version &&
                    (s.Release == metadata.Release ||
                     (string.IsNullOrEmpty(s.Release) && string.IsNullOrEmpty(metadata.Release))));

            if (existing != null)
            {
                // Same version already exists - update in place (rare, but handle gracefully)
                existing.RuleId = rule.RuleId ?? existing.RuleId;
                existing.GroupId = rule.GroupId ?? existing.GroupId;
                existing.Severity = rule.Severity ?? existing.Severity;
                existing.CAT = rule.CAT ?? existing.CAT;
                existing.RuleTitle = rule.RuleTitle ?? existing.RuleTitle;
                existing.VulnDiscussion = rule.Description;
                existing.FixText = rule.FixText;
                existing.CheckContent = rule.CheckContent;
                existing.CCIReferences = rule.CCIs;
                existing.LegacyIds = rule.LegacyIds;
                existing.LastModifiedDate = DateTime.UtcNow;
                existing.ModifiedBy = importedBy;

                updated++;
            }
            else
            {
                // Add new rule
                var stigEntry = new STIGLibrary
                {
                    BenchmarkId = metadata.BenchmarkId,
                    Title = metadata.Title,
                    Description = metadata.Description,
                    Version = metadata.Version,
                    Release = metadata.Release,
                    BenchmarkDate = metadata.ReleaseDate,
                    VulnId = rule.VulnId,
                    RuleId = rule.RuleId ?? "Unknown",
                    GroupId = rule.GroupId,
                    Severity = rule.Severity ?? "medium",
                    CAT = rule.CAT ?? "CAT II",
                    RuleTitle = rule.RuleTitle ?? "Unknown Rule",
                    VulnDiscussion = rule.Description,
                    FixText = rule.FixText,
                    CheckContent = rule.CheckContent,
                    CCIReferences = rule.CCIs,
                    LegacyIds = rule.LegacyIds,
                    SourceFileName = metadata.Source,
                    ImportDate = DateTime.UtcNow,
                    ImportedBy = importedBy,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = importedBy,
                    DCPublisher = metadata.Publisher,
                    DCSource = metadata.Source,
                    IsApplicable = true
                };

                // Build searchable text
                stigEntry.SearchableText = BuildSearchableText(stigEntry);

                _context.STIGLibrary.Add(stigEntry);
                added++;
            }
        }

        await _context.SaveChangesAsync();
        return (added, updated, skipped);
    }

    /// <summary>
    /// Update benchmark statistics after import
    /// </summary>
    private async Task UpdateBenchmarkStatisticsAsync(int benchmarkId, string benchmarkIdStr)
    {
        var benchmark = await _context.Benchmarks.FindAsync(benchmarkId);
        if (benchmark == null) return;

        // Filter by version AND release to get accurate counts for this specific version
        var stats = await _context.STIGLibrary
            .Where(s => s.BenchmarkId == benchmarkIdStr
                && s.Version == benchmark.Version
                && (s.Release == benchmark.Release || (string.IsNullOrEmpty(s.Release) && string.IsNullOrEmpty(benchmark.Release))))
            .GroupBy(s => 1)
            .Select(g => new
            {
                TotalRules = g.Count(),
                HighSeverity = g.Count(s => s.Severity == "high"),
                MediumSeverity = g.Count(s => s.Severity == "medium"),
                LowSeverity = g.Count(s => s.Severity == "low"),
                Implemented = g.Count(s => s.IsImplemented),
                NotImplemented = g.Count(s => !s.IsImplemented && s.IsApplicable)
            })
            .FirstOrDefaultAsync();

        if (stats != null)
        {
            benchmark.TotalRules = stats.TotalRules;
            benchmark.HighSeverityCount = stats.HighSeverity;
            benchmark.MediumSeverityCount = stats.MediumSeverity;
            benchmark.LowSeverityCount = stats.LowSeverity;
            benchmark.ImplementedCount = stats.Implemented;
            benchmark.NotImplementedCount = stats.NotImplemented;
            benchmark.LastModifiedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Parse benchmark metadata from a ZIP file (returns first XCCDF for backwards compatibility)
    /// </summary>
    private async Task<BenchmarkMetadata?> ParseZipMetadataAsync(Stream zipStream, string fileName, bool parseRules = false)
    {
        var allMetadata = await ParseAllZipMetadataAsync(zipStream, fileName, parseRules);
        return allMetadata.FirstOrDefault();
    }

    /// <summary>
    /// Parse ALL benchmark metadata from a ZIP file
    /// Handles ZIP packages containing multiple STIGs (e.g., Instance + Database)
    /// </summary>
    private async Task<List<BenchmarkMetadata>> ParseAllZipMetadataAsync(Stream zipStream, string fileName, bool parseRules = false)
    {
        var results = new List<BenchmarkMetadata>();

        try
        {
            using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: true);

            // Get all XML entries, excluding Mac OS hidden files
            var xmlEntries = archive.Entries
                .Where(e => e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                .Where(e => !e.FullName.Contains("__MACOSX") && !e.Name.StartsWith("._"))
                .ToList();

            _logger.LogInformation("Benchmark Import: Found {Count} XML files in ZIP: {Files}",
                xmlEntries.Count, string.Join(", ", xmlEntries.Select(e => e.Name)));

            // Filter to only XCCDF benchmark files
            var xccdfEntries = xmlEntries
                .Where(e => e.Name.Contains("xccdf", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(e => e.Length)
                .ToList();

            if (!xccdfEntries.Any())
            {
                // Fall back to largest XML files if no xccdf in name
                xccdfEntries = xmlEntries
                    .OrderByDescending(e => e.Length)
                    .Take(3)
                    .ToList();
            }

            if (!xccdfEntries.Any())
            {
                _logger.LogWarning("Benchmark Import: No XML files found in ZIP {FileName}", fileName);
                return results;
            }

            _logger.LogInformation("Benchmark Import: Processing {Count} XCCDF files: {Files}",
                xccdfEntries.Count, string.Join(", ", xccdfEntries.Select(e => e.Name)));

            // Parse each XCCDF file
            foreach (var entry in xccdfEntries)
            {
                try
                {
                    _logger.LogInformation("Benchmark Import: Parsing {Entry} ({Size} bytes)",
                        entry.FullName, entry.Length);

                    using var entryStream = entry.Open();
                    using var memoryStream = new MemoryStream();
                    await entryStream.CopyToAsync(memoryStream);
                    memoryStream.Position = 0;

                    var metadata = await ParseXmlMetadataAsync(memoryStream, entry.Name, parseRules);
                    if (metadata != null)
                    {
                        results.Add(metadata);
                        _logger.LogInformation("Benchmark Import: Successfully parsed {BenchmarkId} v{Version} from {Entry}",
                            metadata.BenchmarkId, metadata.Version, entry.Name);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Benchmark Import: Failed to parse {Entry}, skipping", entry.Name);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing ZIP file {FileName}", fileName);
        }

        return results;
    }

    /// <summary>
    /// Parse benchmark metadata and optionally rules from an XML stream
    /// </summary>
    private async Task<BenchmarkMetadata?> ParseXmlMetadataAsync(Stream xmlStream, string fileName, bool parseRules = false)
    {
        try
        {
            // Secure XML parsing settings
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersFromEntities = 1024,
                MaxCharactersInDocument = 52428800,
                Async = true
            };

            XDocument doc;
            using (var reader = XmlReader.Create(xmlStream, settings))
            {
                doc = await XDocument.LoadAsync(reader, LoadOptions.None, CancellationToken.None);
            }

            var benchmark = doc.Root;
            if (benchmark == null) return null;

            // Detect XCCDF namespace version
            XNamespace ns = DetectXccdfNamespace(benchmark);
            XNamespace dc = "http://purl.org/dc/elements/1.1/";

            _logger.LogInformation("Benchmark Import: Detected namespace {Namespace} for file {FileName}",
                ns.NamespaceName, fileName);

            var metadata = new BenchmarkMetadata
            {
                BenchmarkId = benchmark.Attribute("id")?.Value ?? "Unknown",
                Title = benchmark.Element(ns + "title")?.Value ?? "Unknown STIG",
                Description = benchmark.Element(ns + "description")?.Value,
                Version = benchmark.Element(ns + "version")?.Value ?? "",
                Source = fileName
            };

            // Parse release info from plain-text element
            var releaseInfo = benchmark.Element(ns + "plain-text")?.Value;
            if (!string.IsNullOrEmpty(releaseInfo))
            {
                var parts = releaseInfo.Split(new[] { "Benchmark Date:" }, StringSplitOptions.None);
                if (parts.Length > 0)
                {
                    metadata.Release = parts[0].Replace("Release:", "").Trim();
                }
                if (parts.Length > 1 && DateTime.TryParse(parts[1].Trim(), out DateTime parsedDate))
                {
                    metadata.ReleaseDate = parsedDate;
                }
            }

            // Fallback: Try to extract date from status element
            if (!metadata.ReleaseDate.HasValue)
            {
                var status = benchmark.Element(ns + "status");
                if (status != null)
                {
                    var statusDate = status.Attribute("date")?.Value;
                    if (!string.IsNullOrEmpty(statusDate) && DateTime.TryParse(statusDate, out DateTime statusParsedDate))
                    {
                        metadata.ReleaseDate = statusParsedDate;
                    }
                }
            }

            // Fallback: Try to extract date from title (e.g., "Red Hat Enterprise Linux 9 STIG - Ver 2, Rel 1 - 25 Oct 2024")
            if (!metadata.ReleaseDate.HasValue && !string.IsNullOrEmpty(metadata.Title))
            {
                // Look for date patterns in title: "DD Mon YYYY" or "Mon DD, YYYY"
                var datePatterns = new[]
                {
                    @"(\d{1,2}\s+(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)\w*\s+\d{4})",
                    @"((?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)\w*\s+\d{1,2},?\s+\d{4})",
                    @"(\d{4}-\d{2}-\d{2})"
                };

                foreach (var pattern in datePatterns)
                {
                    var titleMatch = System.Text.RegularExpressions.Regex.Match(metadata.Title, pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (titleMatch.Success && DateTime.TryParse(titleMatch.Groups[1].Value, out DateTime titleDate))
                    {
                        metadata.ReleaseDate = titleDate;
                        break;
                    }
                }
            }

            // Extract reference info
            var reference = benchmark.Element(ns + "reference");
            metadata.Publisher = reference?.Element(dc + "publisher")?.Value;

            // Parse rules if requested
            if (parseRules)
            {
                var groups = benchmark.Elements(ns + "Group").ToList();
                _logger.LogInformation("Benchmark Import: Found {GroupCount} Group elements in {FileName}",
                    groups.Count, fileName);

                // Debug: if no groups found, check what elements exist
                if (groups.Count == 0)
                {
                    var childElements = benchmark.Elements().Select(e => e.Name.LocalName).Distinct().ToList();
                    _logger.LogWarning("Benchmark Import: No Groups found. Root child elements: {Elements}",
                        string.Join(", ", childElements));

                    // Also try without namespace in case file has no namespace
                    var noNsGroups = benchmark.Elements("Group").ToList();
                    if (noNsGroups.Any())
                    {
                        _logger.LogWarning("Benchmark Import: Found {Count} Group elements without namespace prefix",
                            noNsGroups.Count);
                    }
                }

                foreach (var group in groups)
                {
                    var groupId = group.Attribute("id")?.Value;
                    var rule = group.Element(ns + "Rule");
                    if (rule == null) continue;

                    // Extract VulnId (V-XXXXX) from group id
                    // e.g., "xccdf_mil.disa.stig_group_V-79061" -> "V-79061"
                    var vulnIdMatch = Regex.Match(groupId ?? "", @"(V-\d+)");
                    var vulnId = vulnIdMatch.Success ? vulnIdMatch.Groups[1].Value : groupId ?? "Unknown";

                    var ruleData = new STIGRuleData
                    {
                        VulnId = vulnId,
                        GroupId = groupId,
                        RuleId = rule.Attribute("id")?.Value,
                        Severity = rule.Attribute("severity")?.Value ?? "medium",
                        RuleTitle = rule.Element(ns + "title")?.Value
                    };

                    // Determine CAT
                    ruleData.CAT = ruleData.Severity.ToLower() switch
                    {
                        "high" => "CAT I",
                        "medium" => "CAT II",
                        "low" => "CAT III",
                        _ => "CAT II"
                    };

                    // Parse description
                    var descElement = rule.Element(ns + "description");
                    if (descElement != null)
                    {
                        ruleData.Description = ExtractXmlSection(descElement.Value, "VulnDiscussion");
                    }

                    // Parse fix text
                    var fixtext = rule.Element(ns + "fixtext");
                    ruleData.FixText = fixtext?.Value;

                    // Parse check content
                    var check = rule.Element(ns + "check");
                    var checkContent = check?.Element(ns + "check-content");
                    ruleData.CheckContent = checkContent?.Value;

                    // Parse CCIs and legacy IDs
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

                    ruleData.CCIs = cciList.Any() ? string.Join(", ", cciList) : null;
                    ruleData.LegacyIds = legacyList.Any() ? string.Join(", ", legacyList) : null;

                    metadata.Rules.Add(ruleData);
                }
            }
            else
            {
                // Just count rules for preview
                metadata.Rules = benchmark.Elements(ns + "Group")
                    .Select(g =>
                    {
                        var rule = g.Element(ns + "Rule");
                        var gid = g.Attribute("id")?.Value ?? "";
                        // Extract VulnId (V-XXXXX) from group id
                        var vMatch = Regex.Match(gid, @"(V-\d+)");
                        return new STIGRuleData
                        {
                            VulnId = vMatch.Success ? vMatch.Groups[1].Value : gid,
                            Severity = rule?.Attribute("severity")?.Value ?? "medium"
                        };
                    })
                    .ToList();
            }

            return metadata;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing XML file {FileName}", fileName);
            return null;
        }
    }

    /// <summary>
    /// Compare two version strings
    /// </summary>
    private VersionComparison CompareVersions(string? newVersion, string? currentVersion)
    {
        if (string.IsNullOrEmpty(currentVersion))
            return VersionComparison.New;

        if (string.IsNullOrEmpty(newVersion))
            return VersionComparison.Older;

        // Try to parse as version numbers (V1R2 format)
        var newParsed = ParseVersionRelease(newVersion);
        var currentParsed = ParseVersionRelease(currentVersion);

        if (newParsed.Version > currentParsed.Version)
            return VersionComparison.Newer;
        if (newParsed.Version < currentParsed.Version)
            return VersionComparison.Older;
        if (newParsed.Release > currentParsed.Release)
            return VersionComparison.Newer;
        if (newParsed.Release < currentParsed.Release)
            return VersionComparison.Older;

        return VersionComparison.Same;
    }

    /// <summary>
    /// Parse version string like "V2R10" into version and release numbers
    /// </summary>
    private (int Version, int Release) ParseVersionRelease(string versionStr)
    {
        int version = 0, release = 0;

        // Try to parse V#R# format
        var match = System.Text.RegularExpressions.Regex.Match(versionStr, @"[Vv]?(\d+)[Rr]?(\d+)?");
        if (match.Success)
        {
            int.TryParse(match.Groups[1].Value, out version);
            if (match.Groups.Count > 2)
            {
                int.TryParse(match.Groups[2].Value, out release);
            }
        }
        else if (int.TryParse(versionStr, out int simpleVersion))
        {
            version = simpleVersion;
        }

        return (version, release);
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

    private void CleanupTempFile(string tempFileId)
    {
        try
        {
            var tempFiles = Directory.GetFiles(_tempStoragePath, $"{tempFileId}.*");
            foreach (var file in tempFiles)
            {
                File.Delete(file);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cleanup temp file {TempFileId}", tempFileId);
        }
    }

    /// <summary>
    /// Clean up old temp files (older than 1 hour)
    /// </summary>
    public void CleanupOldTempFiles()
    {
        try
        {
            var cutoff = DateTime.UtcNow.AddHours(-1);
            var files = Directory.GetFiles(_tempStoragePath);

            foreach (var file in files)
            {
                var info = new FileInfo(file);
                if (info.CreationTimeUtc < cutoff)
                {
                    File.Delete(file);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error cleaning up old temp files");
        }
    }

    // XCCDF namespace constants
    private static readonly XNamespace Xccdf12 = "http://checklists.nist.gov/xccdf/1.2";
    private static readonly XNamespace Xccdf11 = "http://checklists.nist.gov/xccdf/1.1";

    /// <summary>
    /// Detects the XCCDF namespace version from the document root.
    /// Supports XCCDF 1.1 and XCCDF 1.2.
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

        // Check xmlns declarations
        var xccdfNs = root.Attributes()
            .Where(a => a.IsNamespaceDeclaration && a.Value.Contains("xccdf"))
            .Select(a => a.Value)
            .FirstOrDefault();

        if (xccdfNs?.Contains("1.1") == true)
        {
            return Xccdf11;
        }

        if (xccdfNs?.Contains("1.2") == true)
        {
            return Xccdf12;
        }

        // Check if any child element uses XCCDF 1.2
        var hasXccdf12Elements = root.Descendants().Any(e => e.Name.Namespace == Xccdf12);
        if (hasXccdf12Elements)
        {
            return Xccdf12;
        }

        // Check if any child element uses XCCDF 1.1
        var hasXccdf11Elements = root.Descendants().Any(e => e.Name.Namespace == Xccdf11);
        if (hasXccdf11Elements)
        {
            return Xccdf11;
        }

        // Log what we found for debugging
        _logger.LogWarning("Could not detect XCCDF namespace. Root namespace: {RootNs}, defaulting to 1.1",
            rootNs.NamespaceName);

        // Default to XCCDF 1.1
        return Xccdf11;
    }
}
