using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class STIGComparisonController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<STIGComparisonController> _logger;

    public STIGComparisonController(ApplicationDbContext context, ILogger<STIGComparisonController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: STIGComparison/Index
    public async Task<IActionResult> Index()
    {
        // Get assets with multiple scans for comparison
        var assetsWithScans = await _context.Assets
            .Where(a => _context.AssetFindings.Count(f => f.AssetId == a.Id) > 0)
            .Include(a => a.Site)
            .Select(a => new
            {
                Asset = a,
                ScanCount = _context.ScanImportHistory.Count(s => s.AssetId == a.Id),
                LatestScan = _context.ScanImportHistory
                    .Where(s => s.AssetId == a.Id)
                    .OrderByDescending(s => s.ScanStartTime)
                    .FirstOrDefault(),
                OldestScan = _context.ScanImportHistory
                    .Where(s => s.AssetId == a.Id)
                    .OrderBy(s => s.ScanStartTime)
                    .FirstOrDefault()
            })
            .ToListAsync();

        // Get benchmarks with multiple versions for comparison
        var benchmarksWithVersions = await _context.Benchmarks
            .GroupBy(b => b.BenchmarkId)
            .Where(g => g.Count() > 1)
            .Select(g => new BenchmarkVersionHistory
            {
                BenchmarkId = g.Key,
                Title = g.First().Title,
                Versions = g.OrderByDescending(b => b.BenchmarkDate ?? b.ImportDate).Select(b => new BenchmarkVersionInfo
                {
                    Id = b.Id,
                    Version = b.Version ?? "Unknown",
                    Release = b.Release,
                    BenchmarkDate = b.BenchmarkDate,
                    ImportDate = b.ImportDate,
                    ImportedBy = b.ImportedBy,
                    IsCurrent = b.IsCurrentVersion,
                    TotalRules = b.TotalRules
                }).ToList(),
                CurrentVersion = g.Where(b => b.IsCurrentVersion).Select(b => new BenchmarkVersionInfo
                {
                    Id = b.Id,
                    Version = b.Version ?? "Unknown",
                    TotalRules = b.TotalRules
                }).FirstOrDefault()
            })
            .ToListAsync();

        ViewData["AssetsWithScans"] = assetsWithScans;
        ViewData["BenchmarksWithVersions"] = benchmarksWithVersions;

        return View();
    }

    // GET: STIGComparison/CompareScanResults
    public async Task<IActionResult> CompareScanResults(int assetId, int? olderScanId = null, int? newerScanId = null)
    {
        var asset = await _context.Assets
            .Include(a => a.Site)
            .FirstOrDefaultAsync(a => a.Id == assetId);

        if (asset == null)
        {
            return NotFound();
        }

        // Get all scans for this asset
        var scans = await _context.ScanImportHistory
            .Where(s => s.AssetId == assetId)
            .OrderBy(s => s.ScanStartTime)
            .ToListAsync();

        if (!scans.Any())
        {
            TempData["ErrorMessage"] = "No scan history found for this asset.";
            return RedirectToAction(nameof(Index));
        }

        // If no specific scans selected, compare oldest vs newest
        if (!olderScanId.HasValue || !newerScanId.HasValue)
        {
            olderScanId = scans.First().Id;
            newerScanId = scans.Last().Id;
        }

        if (olderScanId == newerScanId)
        {
            TempData["ErrorMessage"] = "Please select two different scans to compare.";
            ViewData["Asset"] = asset;
            ViewData["Scans"] = scans;
            return View("SelectScans");
        }

        var olderScan = await _context.ScanImportHistory.FindAsync(olderScanId);
        var newerScan = await _context.ScanImportHistory.FindAsync(newerScanId);

        if (olderScan == null || newerScan == null)
        {
            return NotFound();
        }

        // Get findings from both scans
        var olderFindings = await GetFindingsForScan(assetId, olderScan.ScanStartTime);
        var newerFindings = await GetFindingsForScan(assetId, newerScan.ScanStartTime);

        // Build comparison model
        var comparison = BuildScanComparison(olderScan, newerScan, asset, olderFindings, newerFindings);

        ViewData["Asset"] = asset;
        ViewData["Scans"] = scans;

        return View(comparison);
    }

    // GET: STIGComparison/CompareBenchmarks
    public async Task<IActionResult> CompareBenchmarks(string benchmarkId, int? olderVersionId = null, int? newerVersionId = null)
    {
        if (string.IsNullOrEmpty(benchmarkId))
        {
            return NotFound();
        }

        // Get all versions of this benchmark, sorted by BenchmarkDate (fallback to ImportDate)
        var versions = await _context.Benchmarks
            .Where(b => b.BenchmarkId == benchmarkId)
            .OrderBy(b => b.BenchmarkDate ?? b.ImportDate)
            .ToListAsync();

        if (!versions.Any())
        {
            return NotFound();
        }

        // If no specific versions selected, compare oldest vs newest
        if (!olderVersionId.HasValue || !newerVersionId.HasValue)
        {
            olderVersionId = versions.First().Id;
            newerVersionId = versions.Last().Id;
        }

        if (olderVersionId == newerVersionId)
        {
            TempData["ErrorMessage"] = "Please select two different versions to compare.";
            ViewData["BenchmarkId"] = benchmarkId;
            ViewData["Versions"] = versions;
            return View("SelectVersions");
        }

        var olderBenchmark = versions.FirstOrDefault(v => v.Id == olderVersionId);
        var newerBenchmark = versions.FirstOrDefault(v => v.Id == newerVersionId);

        if (olderBenchmark == null || newerBenchmark == null)
        {
            return NotFound();
        }

        // Get STIG Library rules for both versions
        var olderRules = await GetRulesForBenchmark(benchmarkId, olderBenchmark.Id);
        var newerRules = await GetRulesForBenchmark(benchmarkId, newerBenchmark.Id);

        // Build comparison model
        var comparison = BuildBenchmarkComparison(olderBenchmark, newerBenchmark, olderRules, newerRules);

        ViewData["Versions"] = versions;

        return View(comparison);
    }

    // GET: STIGComparison/TrendAnalysis
    public async Task<IActionResult> TrendAnalysis(int assetId)
    {
        var asset = await _context.Assets
            .Include(a => a.Site)
            .FirstOrDefaultAsync(a => a.Id == assetId);

        if (asset == null)
        {
            return NotFound();
        }

        // Get all scan history for this asset
        var scanHistory = await _context.ScanImportHistory
            .Where(s => s.AssetId == assetId)
            .OrderBy(s => s.ScanStartTime)
            .ToListAsync();

        if (!scanHistory.Any())
        {
            TempData["ErrorMessage"] = "No scan history found for this asset.";
            return RedirectToAction("Details", "AssetResults", new { id = assetId });
        }

        // Build trend analysis
        var trendAnalysis = await BuildTrendAnalysis(asset, scanHistory);

        return View(trendAnalysis);
    }

    // GET: STIGComparison/SelectChecklists
    public async Task<IActionResult> SelectChecklists(string? benchmarkId = null)
    {
        // Get all assets that have findings, grouped by benchmark
        var checklistsQuery = from af in _context.AssetFindings
                              join a in _context.Assets on af.AssetId equals a.Id
                              join s in _context.Sites on a.SiteId equals s.Id into sites
                              from site in sites.DefaultIfEmpty()
                              group new { af, a, site } by new { af.AssetId, a.Name, SiteName = site.Name, af.BenchmarkId } into g
                              select new AssetChecklistInfo
                              {
                                  AssetId = g.Key.AssetId,
                                  AssetName = g.Key.Name,
                                  SiteName = g.Key.SiteName,
                                  BenchmarkId = g.Key.BenchmarkId,
                                  TotalFindings = g.Count(),
                                  PassCount = g.Count(x => x.af.Result.ToLower() == "pass"),
                                  FailCount = g.Count(x => x.af.Result.ToLower() == "fail"),
                                  NotCheckedCount = g.Count(x => x.af.Result.ToLower() == "notchecked" || x.af.Result.ToLower() == "not_checked"),
                                  LastScanDate = g.Max(x => x.af.LastScanDate)
                              };

        var checklists = await checklistsQuery.ToListAsync();

        // Get benchmark titles from the Benchmarks table
        var benchmarkIds = checklists.Select(c => c.BenchmarkId).Where(b => !string.IsNullOrEmpty(b)).Distinct().ToList();
        var benchmarkTitles = await _context.Benchmarks
            .Where(b => benchmarkIds.Contains(b.BenchmarkId))
            .GroupBy(b => b.BenchmarkId)
            .Select(g => new { BenchmarkId = g.Key, Title = g.First().Title })
            .ToDictionaryAsync(b => b.BenchmarkId, b => b.Title);

        // Apply benchmark titles to checklists
        foreach (var checklist in checklists)
        {
            if (!string.IsNullOrEmpty(checklist.BenchmarkId) && benchmarkTitles.TryGetValue(checklist.BenchmarkId, out var title))
            {
                checklist.BenchmarkTitle = title;
            }
            else
            {
                checklist.BenchmarkTitle = checklist.BenchmarkId;
            }
        }

        // Calculate compliance percentage
        foreach (var checklist in checklists)
        {
            if (checklist.TotalFindings > 0)
            {
                checklist.CompliancePercentage = Math.Round((double)checklist.PassCount / checklist.TotalFindings * 100, 1);
            }
        }

        // Get unique benchmarks for the filter dropdown
        var benchmarks = checklists
            .Where(c => !string.IsNullOrEmpty(c.BenchmarkId))
            .GroupBy(c => c.BenchmarkId)
            .Select(g => new { BenchmarkId = g.Key, Title = g.First().BenchmarkTitle })
            .OrderBy(b => b.Title)
            .ToList();

        // Filter by benchmark if specified
        if (!string.IsNullOrEmpty(benchmarkId))
        {
            checklists = checklists.Where(c => c.BenchmarkId == benchmarkId).ToList();
        }

        var model = new ChecklistSelectionModel
        {
            AvailableChecklists = checklists.OrderBy(c => c.SiteName).ThenBy(c => c.AssetName).ToList(),
            BenchmarkId = benchmarkId
        };

        ViewData["Benchmarks"] = benchmarks;

        return View(model);
    }

    // GET: STIGComparison/CompareChecklists
    public async Task<IActionResult> CompareChecklists(int leftAssetId, int rightAssetId, string? benchmarkId = null)
    {
        var leftAsset = await _context.Assets
            .Include(a => a.Site)
            .FirstOrDefaultAsync(a => a.Id == leftAssetId);

        var rightAsset = await _context.Assets
            .Include(a => a.Site)
            .FirstOrDefaultAsync(a => a.Id == rightAssetId);

        if (leftAsset == null || rightAsset == null)
        {
            TempData["ErrorMessage"] = "One or both assets not found.";
            return RedirectToAction(nameof(SelectChecklists));
        }

        // Get findings for both assets
        var leftFindingsQuery = _context.AssetFindings.Where(f => f.AssetId == leftAssetId);
        var rightFindingsQuery = _context.AssetFindings.Where(f => f.AssetId == rightAssetId);

        // Filter by benchmark if specified
        if (!string.IsNullOrEmpty(benchmarkId))
        {
            leftFindingsQuery = leftFindingsQuery.Where(f => f.BenchmarkId == benchmarkId);
            rightFindingsQuery = rightFindingsQuery.Where(f => f.BenchmarkId == benchmarkId);
        }

        var leftFindings = await leftFindingsQuery.ToListAsync();
        var rightFindings = await rightFindingsQuery.ToListAsync();

        if (!leftFindings.Any() && !rightFindings.Any())
        {
            TempData["ErrorMessage"] = "No findings found for the selected assets and benchmark.";
            return RedirectToAction(nameof(SelectChecklists));
        }

        // Build comparison model
        var comparison = BuildChecklistComparison(leftAsset, rightAsset, leftFindings, rightFindings, benchmarkId);

        // Get STIG library data for rule details
        var vulnIds = comparison.FindingComparisons.Select(f => f.VulnId).Where(v => v != null).ToList();
        var stigData = await _context.STIGLibrary
            .Where(s => vulnIds.Contains(s.VulnId))
            .GroupBy(s => s.VulnId)
            .Select(g => g.First())
            .ToDictionaryAsync(s => s.VulnId);

        foreach (var fc in comparison.FindingComparisons)
        {
            if (fc.VulnId != null && stigData.TryGetValue(fc.VulnId, out var stig))
            {
                fc.STIGData = stig;
                fc.RuleTitle = stig.RuleTitle;
            }
        }

        // Get benchmark title from Benchmarks table
        if (!string.IsNullOrEmpty(comparison.BenchmarkId))
        {
            var benchmark = await _context.Benchmarks
                .Where(b => b.BenchmarkId == comparison.BenchmarkId)
                .Select(b => new { b.Title })
                .FirstOrDefaultAsync();

            if (benchmark != null)
            {
                comparison.BenchmarkTitle = benchmark.Title;
            }
        }

        return View(comparison);
    }

    private ChecklistComparisonModel BuildChecklistComparison(
        Asset leftAsset,
        Asset rightAsset,
        List<AssetFinding> leftFindings,
        List<AssetFinding> rightFindings,
        string? benchmarkId)
    {
        // Get benchmark ID from findings if not provided
        var effectiveBenchmarkId = benchmarkId ??
                                   leftFindings.FirstOrDefault()?.BenchmarkId ??
                                   rightFindings.FirstOrDefault()?.BenchmarkId;

        var comparison = new ChecklistComparisonModel
        {
            LeftAsset = leftAsset,
            RightAsset = rightAsset,
            BenchmarkId = effectiveBenchmarkId,
            BenchmarkTitle = effectiveBenchmarkId, // Will be populated from Benchmarks table in controller
            LeftScanDate = leftFindings.Any() ? leftFindings.Max(f => f.LastScanDate) : null,
            RightScanDate = rightFindings.Any() ? rightFindings.Max(f => f.LastScanDate) : null,
            LeftLabel = $"{leftAsset.Name} ({leftAsset.Site?.Name ?? "No Site"})",
            RightLabel = $"{rightAsset.Name} ({rightAsset.Site?.Name ?? "No Site"})"
        };

        // Create dictionaries keyed by VulnId
        var leftDict = leftFindings
            .Where(f => !string.IsNullOrEmpty(f.VulnId))
            .GroupBy(f => f.VulnId!)
            .ToDictionary(g => g.Key, g => g.First());

        var rightDict = rightFindings
            .Where(f => !string.IsNullOrEmpty(f.VulnId))
            .GroupBy(f => f.VulnId!)
            .ToDictionary(g => g.Key, g => g.First());

        var allVulnIds = leftDict.Keys.Union(rightDict.Keys).ToList();

        foreach (var vulnId in allVulnIds)
        {
            var hasLeft = leftDict.TryGetValue(vulnId, out var leftFinding);
            var hasRight = rightDict.TryGetValue(vulnId, out var rightFinding);

            var findingComparison = new ChecklistFindingComparison
            {
                VulnId = vulnId,
                RuleId = leftFinding?.RuleId ?? rightFinding?.RuleId,
                Severity = leftFinding?.Severity ?? rightFinding?.Severity,
                CAT = leftFinding?.CAT ?? rightFinding?.CAT,
                LeftFinding = leftFinding,
                RightFinding = rightFinding
            };

            // Determine comparison status
            if (!hasLeft && hasRight)
            {
                findingComparison.Status = ChecklistComparisonStatus.OnlyRight;
                findingComparison.DifferenceDescription = "Only in right checklist";
                comparison.OnlyInRight++;
            }
            else if (hasLeft && !hasRight)
            {
                findingComparison.Status = ChecklistComparisonStatus.OnlyLeft;
                findingComparison.DifferenceDescription = "Only in left checklist";
                comparison.OnlyInLeft++;
            }
            else if (hasLeft && hasRight)
            {
                var leftResult = leftFinding!.Result.ToLower();
                var rightResult = rightFinding!.Result.ToLower();

                if (leftResult == rightResult)
                {
                    comparison.MatchingResults++;
                    if (leftResult == "pass")
                    {
                        findingComparison.Status = ChecklistComparisonStatus.BothPass;
                    }
                    else if (leftResult == "fail")
                    {
                        findingComparison.Status = ChecklistComparisonStatus.BothFail;
                    }
                    else
                    {
                        findingComparison.Status = ChecklistComparisonStatus.BothNotChecked;
                    }
                }
                else
                {
                    findingComparison.Status = ChecklistComparisonStatus.Different;
                    findingComparison.DifferenceDescription = $"{leftResult} vs {rightResult}";
                    comparison.DifferentResults++;

                    // Track severity of differences
                    if (findingComparison.CAT == "CAT I") comparison.CATIDifferences++;
                    else if (findingComparison.CAT == "CAT II") comparison.CATIIDifferences++;
                    else comparison.CATIIIDifferences++;
                }
            }

            comparison.FindingComparisons.Add(findingComparison);
        }

        comparison.TotalFindings = allVulnIds.Count;

        // Calculate status counts
        comparison.LeftPassCount = leftFindings.Count(f => f.Result.ToLower() == "pass");
        comparison.LeftFailCount = leftFindings.Count(f => f.Result.ToLower() == "fail");
        comparison.LeftNotCheckedCount = leftFindings.Count(f => f.Result.ToLower() == "notchecked" || f.Result.ToLower() == "not_checked");
        comparison.RightPassCount = rightFindings.Count(f => f.Result.ToLower() == "pass");
        comparison.RightFailCount = rightFindings.Count(f => f.Result.ToLower() == "fail");
        comparison.RightNotCheckedCount = rightFindings.Count(f => f.Result.ToLower() == "notchecked" || f.Result.ToLower() == "not_checked");

        return comparison;
    }

    // GET: STIGComparison/BenchmarkVersionHistory
    public async Task<IActionResult> BenchmarkVersionHistory(string benchmarkId)
    {
        if (string.IsNullOrEmpty(benchmarkId))
        {
            return NotFound();
        }

        var versions = await _context.Benchmarks
            .Where(b => b.BenchmarkId == benchmarkId)
            .OrderByDescending(b => b.BenchmarkDate ?? b.ImportDate)
            .ToListAsync();

        if (!versions.Any())
        {
            return NotFound();
        }

        // Build version history with change summaries
        var versionHistory = new BenchmarkVersionHistory
        {
            BenchmarkId = benchmarkId,
            Title = versions.First().Title,
            CurrentVersion = versions.Where(v => v.IsCurrentVersion).Select(v => new BenchmarkVersionInfo
            {
                Id = v.Id,
                Version = v.Version ?? "Unknown",
                Release = v.Release,
                BenchmarkDate = v.BenchmarkDate,
                ImportDate = v.ImportDate,
                ImportedBy = v.ImportedBy,
                IsCurrent = true,
                TotalRules = v.TotalRules
            }).FirstOrDefault()
        };

        // Calculate changes between versions
        for (int i = 0; i < versions.Count; i++)
        {
            var current = versions[i];
            var versionInfo = new BenchmarkVersionInfo
            {
                Id = current.Id,
                Version = current.Version ?? "Unknown",
                Release = current.Release,
                BenchmarkDate = current.BenchmarkDate,
                ImportDate = current.ImportDate,
                ImportedBy = current.ImportedBy,
                IsCurrent = current.IsCurrentVersion,
                TotalRules = current.TotalRules
            };

            // Calculate changes from previous version
            if (i < versions.Count - 1)
            {
                var previous = versions[i + 1];
                var currentRules = await GetRulesForBenchmark(benchmarkId, current.Id);
                var previousRules = await GetRulesForBenchmark(benchmarkId, previous.Id);

                var currentVulnIds = currentRules.Select(r => r.VulnId).ToHashSet();
                var previousVulnIds = previousRules.Select(r => r.VulnId).ToHashSet();

                versionInfo.RulesAddedSincePrevious = currentVulnIds.Except(previousVulnIds).Count();
                versionInfo.RulesRemovedSincePrevious = previousVulnIds.Except(currentVulnIds).Count();

                // Count modified rules
                var commonVulnIds = currentVulnIds.Intersect(previousVulnIds);
                var currentDict = currentRules.ToDictionary(r => r.VulnId);
                var previousDict = previousRules.ToDictionary(r => r.VulnId);

                versionInfo.RulesModifiedSincePrevious = commonVulnIds.Count(vulnId =>
                    HasRuleChanged(previousDict[vulnId], currentDict[vulnId]));
            }

            versionHistory.Versions.Add(versionInfo);
        }

        return View(versionHistory);
    }

    #region Helper Methods

    private async Task<List<AssetFinding>> GetFindingsForScan(int assetId, DateTime scanDate)
    {
        // Get findings that were last updated during or before this scan
        // This is a simplification - you might want to implement proper scan versioning
        return await _context.AssetFindings
            .Where(f => f.AssetId == assetId && f.LastScanDate <= scanDate)
            .ToListAsync();
    }

    private async Task<List<STIGLibrary>> GetRulesForBenchmark(string benchmarkId, int benchmarkDbId)
    {
        // Get the benchmark to find its version and release info
        var benchmark = await _context.Benchmarks.FindAsync(benchmarkDbId);
        if (benchmark == null)
        {
            _logger.LogWarning("Benchmark with ID {BenchmarkDbId} not found", benchmarkDbId);
            return new List<STIGLibrary>();
        }

        _logger.LogInformation(
            "Looking for rules for Benchmark: {BenchmarkId}, Version: '{Version}', Release: '{Release}', DbId: {DbId}",
            benchmarkId, benchmark.Version ?? "(null)", benchmark.Release ?? "(null)", benchmarkDbId);

        // Match rules by BenchmarkId + Version + Release for accurate version matching
        var query = _context.STIGLibrary.Where(s => s.BenchmarkId == benchmarkId);

        // Match by version if available
        if (!string.IsNullOrEmpty(benchmark.Version))
        {
            query = query.Where(s => s.Version == benchmark.Version);
        }

        // Also match by release if available (contains date info that distinguishes versions)
        if (!string.IsNullOrEmpty(benchmark.Release))
        {
            query = query.Where(s => s.Release == benchmark.Release);
        }

        // Execute query
        var rules = await query.ToListAsync();

        _logger.LogInformation(
            "Found {Count} rules for Benchmark {BenchmarkId} v{Version}",
            rules.Count, benchmarkId, benchmark.Version ?? "(null)");

        // If no rules found, log diagnostic info
        if (!rules.Any())
        {
            _logger.LogWarning(
                "No rules found with version/release match. Checking what exists for {BenchmarkId}...",
                benchmarkId);

            // Log what version/release combinations exist in STIGLibrary for this benchmark
            var existingVersions = await _context.STIGLibrary
                .Where(s => s.BenchmarkId == benchmarkId)
                .GroupBy(s => new { s.Version, s.Release })
                .Select(g => new { g.Key.Version, g.Key.Release, Count = g.Count() })
                .ToListAsync();

            foreach (var v in existingVersions)
            {
                _logger.LogWarning(
                    "  STIGLibrary has: Version='{Version}', Release='{Release}', RuleCount={Count}",
                    v.Version ?? "(null)", v.Release ?? "(null)", v.Count);
            }

            _logger.LogWarning(
                "  Looking for: Version='{Version}', Release='{Release}'",
                benchmark.Version ?? "(null)", benchmark.Release ?? "(null)");
        }

        return rules;
    }

    private ScanComparisonModel BuildScanComparison(
        ScanImportHistory olderScan,
        ScanImportHistory newerScan,
        Asset asset,
        List<AssetFinding> olderFindings,
        List<AssetFinding> newerFindings)
    {
        var comparison = new ScanComparisonModel
        {
            OlderScan = ConvertToAssetScan(olderScan),
            NewerScan = ConvertToAssetScan(newerScan),
            Asset = asset
        };

        // Create dictionaries for quick lookup
        var olderDict = olderFindings.ToDictionary(f => f.VulnId ?? f.RuleId);
        var newerDict = newerFindings.ToDictionary(f => f.VulnId ?? f.RuleId);

        var allKeys = olderDict.Keys.Union(newerDict.Keys).ToList();

        foreach (var key in allKeys)
        {
            var hasOlder = olderDict.TryGetValue(key, out var olderFinding);
            var hasNewer = newerDict.TryGetValue(key, out var newerFinding);

            var findingComparison = new FindingComparison
            {
                VulnId = newerFinding?.VulnId ?? olderFinding?.VulnId,
                RuleId = newerFinding?.RuleId ?? olderFinding?.RuleId,
                Severity = newerFinding?.Severity ?? olderFinding?.Severity,
                CAT = newerFinding?.CAT ?? olderFinding?.CAT,
                OlderFinding = olderFinding,
                NewerFinding = newerFinding
            };

            // Determine status
            if (!hasOlder && hasNewer)
            {
                findingComparison.Status = ComparisonStatus.New;
                findingComparison.ChangeDescription = "New finding in latest scan";
                comparison.New++;
            }
            else if (hasOlder && !hasNewer)
            {
                findingComparison.Status = ComparisonStatus.Removed;
                findingComparison.ChangeDescription = "Finding no longer appears in latest scan";
                comparison.Removed++;
            }
            else if (hasOlder && hasNewer)
            {
                var oldResult = olderFinding!.Result.ToLower();
                var newResult = newerFinding!.Result.ToLower();

                if (oldResult == newResult)
                {
                    findingComparison.Status = ComparisonStatus.Unchanged;
                    comparison.Unchanged++;
                }
                else if (oldResult == "fail" && newResult == "pass")
                {
                    findingComparison.Status = ComparisonStatus.Improved;
                    findingComparison.ChangeDescription = "Improved: fail ? pass";
                    comparison.Improved++;
                    
                    // Track severity
                    if (findingComparison.CAT == "CAT I") comparison.CriticalChanged++;
                    else if (findingComparison.Severity == "high") comparison.HighChanged++;
                    else if (findingComparison.Severity == "medium") comparison.MediumChanged++;
                    else comparison.LowChanged++;
                }
                else if (oldResult == "pass" && newResult == "fail")
                {
                    findingComparison.Status = ComparisonStatus.Degraded;
                    findingComparison.ChangeDescription = "Degraded: pass ? fail";
                    comparison.Degraded++;
                    
                    // Track severity
                    if (findingComparison.CAT == "CAT I") comparison.CriticalChanged++;
                    else if (findingComparison.Severity == "high") comparison.HighChanged++;
                    else if (findingComparison.Severity == "medium") comparison.MediumChanged++;
                    else comparison.LowChanged++;
                }
                else
                {
                    findingComparison.Status = ComparisonStatus.Modified;
                    findingComparison.ChangeDescription = $"Changed: {oldResult} ? {newResult}";
                    comparison.Unchanged++; // Count as unchanged for summary
                }
            }

            comparison.FindingComparisons.Add(findingComparison);
        }

        comparison.TotalFindings = allKeys.Count;

        return comparison;
    }

    private BenchmarkComparisonModel BuildBenchmarkComparison(
        Benchmark olderBenchmark,
        Benchmark newerBenchmark,
        List<STIGLibrary> olderRules,
        List<STIGLibrary> newerRules)
    {
        var comparison = new BenchmarkComparisonModel
        {
            OlderBenchmark = olderBenchmark,
            NewerBenchmark = newerBenchmark,
            TotalRulesOlder = olderRules.Count,
            TotalRulesNewer = newerRules.Count
        };

        // Create dictionaries for quick lookup
        var olderDict = olderRules.ToDictionary(r => r.VulnId);
        var newerDict = newerRules.ToDictionary(r => r.VulnId);

        var allVulnIds = olderDict.Keys.Union(newerDict.Keys).ToList();

        foreach (var vulnId in allVulnIds)
        {
            var hasOlder = olderDict.TryGetValue(vulnId, out var olderRule);
            var hasNewer = newerDict.TryGetValue(vulnId, out var newerRule);

            var ruleComparison = new RuleComparison
            {
                VulnId = vulnId,
                RuleId = newerRule?.RuleId ?? olderRule?.RuleId ?? "",
                RuleTitle = newerRule?.RuleTitle ?? olderRule?.RuleTitle ?? "",
                OlderRule = olderRule,
                NewerRule = newerRule
            };

            // Determine status
            if (!hasOlder && hasNewer)
            {
                ruleComparison.Status = RuleComparisonStatus.Added;
                comparison.AddedRules++;
            }
            else if (hasOlder && !hasNewer)
            {
                ruleComparison.Status = RuleComparisonStatus.Removed;
                comparison.RemovedRules++;
            }
            else if (hasOlder && hasNewer)
            {
                if (HasRuleChanged(olderRule!, newerRule!))
                {
                    ruleComparison.Status = RuleComparisonStatus.Modified;
                    comparison.ModifiedRules++;
                    
                    // Detailed changes
                    var changes = GetRuleChanges(olderRule!, newerRule!, ruleComparison);
                    ruleComparison.Changes = changes;
                }
                else
                {
                    ruleComparison.Status = RuleComparisonStatus.Unchanged;
                    comparison.UnchangedRules++;
                }
            }

            comparison.RuleComparisons.Add(ruleComparison);
        }

        return comparison;
    }

    private bool HasRuleChanged(STIGLibrary older, STIGLibrary newer)
    {
        return older.Severity != newer.Severity ||
               older.CAT != newer.CAT ||
               older.CheckContent != newer.CheckContent ||
               older.FixText != newer.FixText ||
               older.VulnDiscussion != newer.VulnDiscussion ||
               older.CCIReferences != newer.CCIReferences ||
               older.RuleVersion != newer.RuleVersion;
    }

    private List<string> GetRuleChanges(STIGLibrary older, STIGLibrary newer, RuleComparison comparison)
    {
        var changes = new List<string>();

        if (older.Severity != newer.Severity)
        {
            changes.Add($"Severity: {older.Severity} ? {newer.Severity}");
            comparison.SeverityChanged = true;
            
            if ((older.Severity == "low" || older.Severity == "medium") && newer.Severity == "high")
                comparison.SeverityChanged = true;
        }

        if (older.CAT != newer.CAT)
        {
            changes.Add($"CAT: {older.CAT} ? {newer.CAT}");
            comparison.CATChanged = true;
        }

        if (older.RuleVersion != newer.RuleVersion)
        {
            changes.Add($"Rule Version: {older.RuleVersion} ? {newer.RuleVersion}");
        }

        if (older.CheckContent != newer.CheckContent)
        {
            changes.Add("Check Content updated");
            comparison.CheckContentChanged = true;
        }

        if (older.FixText != newer.FixText)
        {
            changes.Add("Fix Text updated");
            comparison.FixTextChanged = true;
        }

        if (older.VulnDiscussion != newer.VulnDiscussion)
        {
            changes.Add("Vulnerability Discussion updated");
            comparison.VulnDiscussionChanged = true;
        }

        if (older.CCIReferences != newer.CCIReferences)
        {
            changes.Add($"CCI References updated");
            comparison.CCIChanged = true;
        }

        return changes;
    }

    private async Task<ScanTrendAnalysis> BuildTrendAnalysis(Asset asset, List<ScanImportHistory> scanHistory)
    {
        var analysis = new ScanTrendAnalysis
        {
            Asset = asset
        };

        foreach (var scan in scanHistory)
        {
            var findings = await GetFindingsForScan(asset.Id, scan.ScanStartTime);

            var snapshot = new ScanSnapshot
            {
                ScanDate = scan.ScanStartTime,
                TotalFindings = findings.Count,
                PassCount = findings.Count(f => f.Result == "pass"),
                FailCount = findings.Count(f => f.Result == "fail"),
                NotCheckedCount = findings.Count(f => f.Result == "notchecked"),
                CATICount = findings.Count(f => f.CAT == "CAT I" && f.Result == "fail"),
                CATIICount = findings.Count(f => f.CAT == "CAT II" && f.Result == "fail"),
                CATIIICount = findings.Count(f => f.CAT == "CAT III" && f.Result == "fail")
            };

            if (snapshot.TotalFindings > 0)
            {
                snapshot.CompliancePercentage = Math.Round((double)snapshot.PassCount / snapshot.TotalFindings * 100, 2);
            }

            analysis.Snapshots.Add(snapshot);
        }

        // Determine trends
        if (analysis.Snapshots.Count >= 3)
        {
            var recentCompliance = analysis.Snapshots.TakeLast(3).Select(s => s.CompliancePercentage).ToList();
            analysis.ComplianceTrend = DetermineTrend(recentCompliance);

            var recentCritical = analysis.Snapshots.TakeLast(3).Select(s => (double)s.CATICount).ToList();
            analysis.CriticalFindingsTrend = DetermineTrend(recentCritical, inverse: true);

            var recentOpen = analysis.Snapshots.TakeLast(3).Select(s => (double)s.FailCount).ToList();
            analysis.OpenFindingsTrend = DetermineTrend(recentOpen, inverse: true);
        }
        else
        {
            analysis.ComplianceTrend = TrendDirection.Insufficient;
            analysis.CriticalFindingsTrend = TrendDirection.Insufficient;
            analysis.OpenFindingsTrend = TrendDirection.Insufficient;
        }

        return analysis;
    }

    private TrendDirection DetermineTrend(List<double> values, bool inverse = false)
    {
        if (values.Count < 2) return TrendDirection.Insufficient;

        var first = values.First();
        var last = values.Last();
        var diff = last - first;

        // Consider stable if change is less than 5%
        if (Math.Abs(diff) < 5) return TrendDirection.Stable;

        if (inverse)
        {
            return diff < 0 ? TrendDirection.Improving : TrendDirection.Declining;
        }
        else
        {
            return diff > 0 ? TrendDirection.Improving : TrendDirection.Declining;
        }
    }

    private AssetScan ConvertToAssetScan(ScanImportHistory history)
    {
        return new AssetScan
        {
            Id = history.Id,
            AssetId = history.AssetId,
            ScanStartTime = history.ScanStartTime,
            ScanEndTime = history.ScanEndTime,
            BenchmarkId = history.BenchmarkId,
            BenchmarkTitle = history.BenchmarkTitle,
            BenchmarkVersion = history.BenchmarkVersion,
            STIGId = history.STIGId,
            ReleaseInfo = history.ReleaseInfo,
            ToolName = history.ToolName,
            ToolVersion = history.ToolVersion,
            TotalRules = history.TotalRulesProcessed,
            ImportDate = history.ImportDate
        };
    }

    #endregion

    /// <summary>
    /// Admin action to backfill missing BenchmarkDate values from STIGLibrary or title parsing
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> BackfillBenchmarkDates()
    {
        int updated = 0;
        var benchmarksToUpdate = await _context.Benchmarks
            .Where(b => !b.BenchmarkDate.HasValue)
            .ToListAsync();

        foreach (var benchmark in benchmarksToUpdate)
        {
            DateTime? extractedDate = null;

            // Try to get date from STIGLibrary entries with matching version
            var stigEntry = await _context.STIGLibrary
                .Where(s => s.BenchmarkId == benchmark.BenchmarkId
                    && s.Version == benchmark.Version
                    && s.BenchmarkDate.HasValue)
                .Select(s => s.BenchmarkDate)
                .FirstOrDefaultAsync();

            if (stigEntry.HasValue)
            {
                extractedDate = stigEntry;
            }

            // Fallback: Try to extract from title
            if (!extractedDate.HasValue && !string.IsNullOrEmpty(benchmark.Title))
            {
                var datePatterns = new[]
                {
                    @"(\d{1,2}\s+(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)\w*\s+\d{4})",
                    @"((?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)\w*\s+\d{1,2},?\s+\d{4})",
                    @"(\d{4}-\d{2}-\d{2})"
                };

                foreach (var pattern in datePatterns)
                {
                    var match = System.Text.RegularExpressions.Regex.Match(benchmark.Title, pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (match.Success && DateTime.TryParse(match.Groups[1].Value, out DateTime titleDate))
                    {
                        extractedDate = titleDate;
                        break;
                    }
                }
            }

            // Update if we found a date
            if (extractedDate.HasValue)
            {
                benchmark.BenchmarkDate = extractedDate.Value;
                benchmark.LastModifiedDate = DateTime.UtcNow;
                benchmark.ModifiedBy = User.Identity?.Name ?? "System";
                updated++;

                _logger.LogInformation(
                    "Backfilled BenchmarkDate for {BenchmarkId} v{Version}: {Date}",
                    benchmark.BenchmarkId, benchmark.Version, extractedDate.Value);
            }
        }

        await _context.SaveChangesAsync();

        TempData["ToastMessage"] = $"Updated {updated} benchmark records with missing dates.";
        TempData["ToastVariant"] = "success";

        return RedirectToAction(nameof(Index));
    }
}
