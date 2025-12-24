using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class NISTComplianceController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly IMemoryCache _cache;
    private const string CATALOG_CACHE_KEY = "NISTCatalog";
    private static readonly TimeSpan CATALOG_CACHE_DURATION = TimeSpan.FromHours(24);

    public NISTComplianceController(ApplicationDbContext context, IWebHostEnvironment environment, IMemoryCache cache)
    {
        _context = context;
        _environment = environment;
        _cache = cache;
    }

    /// <summary>
    /// Gets the NIST catalog from cache or loads it from disk
    /// </summary>
    private async Task<List<NISTCatalogControl>> GetCachedCatalogAsync()
    {
        if (_cache.TryGetValue(CATALOG_CACHE_KEY, out List<NISTCatalogControl>? cachedCatalog) && cachedCatalog != null)
        {
            return cachedCatalog;
        }

        var catalogPath = Path.Combine(_environment.ContentRootPath, "Data", "catalog.json");
        var catalogJson = await System.IO.File.ReadAllTextAsync(catalogPath);
        var catalogDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(catalogJson);

        var catalogControls = new List<NISTCatalogControl>();
        if (catalogDict != null)
        {
            foreach (var kvp in catalogDict)
            {
                var controlId = kvp.Key;
                var controlData = kvp.Value;

                var control = new NISTCatalogControl
                {
                    ControlId = controlId,
                    Name = controlData.TryGetProperty("name", out var name) ? name.GetString() ?? "" : "",
                    ControlText = controlData.TryGetProperty("controlText", out var text) ? text.GetString() ?? "" : "",
                    Discussion = controlData.TryGetProperty("discussion", out var disc) ? disc.GetString() ?? "" : "",
                    RelatedControls = controlData.TryGetProperty("relatedControls", out var related)
                        ? related.EnumerateArray().Select(r => r.GetString() ?? "").ToList()
                        : new List<string>(),
                    CCIs = controlData.TryGetProperty("ccis", out var ccis)
                        ? ccis.EnumerateArray().Select(c => new NISTCatalogCCI
                        {
                            CCI = c.TryGetProperty("cci", out var cci) ? cci.GetString() ?? "" : "",
                            Definition = c.TryGetProperty("definition", out var def) ? def.GetString() ?? "" : ""
                        }).ToList()
                        : new List<NISTCatalogCCI>()
                };

                catalogControls.Add(control);
            }
        }

        _cache.Set(CATALOG_CACHE_KEY, catalogControls, CATALOG_CACHE_DURATION);
        return catalogControls;
    }

    /// <summary>
    /// Gets the catalog as a dictionary for lookups
    /// </summary>
    private async Task<Dictionary<string, NISTCatalogControl>> GetCachedCatalogDictAsync()
    {
        var catalog = await GetCachedCatalogAsync();
        return catalog.ToDictionary(c => c.ControlId, c => c);
    }

    // GET: NISTCompliance/Controls - Full NIST 800-53 Rev 5 Catalog with site-based compliance
    public async Task<IActionResult> Controls(string? searchTerm, string? controlFamily, int? siteId, int page = 1, int pageSize = 50)
    {
        // Load NIST catalog from cache
        var catalogControls = await GetCachedCatalogAsync();

        if (!catalogControls.Any())
        {
            return View(new List<NISTCatalogViewModel>());
        }

        // Get all sites (small table, OK to load all)
        var sites = await _context.Sites.OrderBy(s => s.Name).ToListAsync();

        // OPTIMIZED: Get aggregated finding statistics at database level
        var findingsStatsQuery = _context.AssetFindings
            .Where(f => !string.IsNullOrEmpty(f.CCIReferences));

        if (siteId.HasValue)
        {
            findingsStatsQuery = findingsStatsQuery.Where(f => f.Asset!.SiteId == siteId.Value);
        }

        // Get aggregated stats grouped by Asset.SiteId and Result
        var findingsStats = await findingsStatsQuery
            .GroupBy(f => new { f.Asset!.SiteId, f.Result })
            .Select(g => new
            {
                SiteId = g.Key.SiteId,
                Result = g.Key.Result,
                Count = g.Count()
            })
            .ToListAsync();

        // Get all distinct CCIs from findings for filtering
        var findingsWithCCIs = await findingsStatsQuery
            .Select(f => new { f.CCIReferences, f.Asset!.SiteId, f.Result })
            .ToListAsync();

        // Get control statuses efficiently
        var controlStatusesQuery = _context.ControlStatuses.AsNoTracking();
        if (siteId.HasValue)
        {
            controlStatusesQuery = controlStatusesQuery.Where(cs => cs.SiteId == siteId.Value);
        }

        var controlStatuses = await controlStatusesQuery
            .Select(cs => new { cs.ControlId, cs.SiteId, cs.Status, cs.IsManualOverride, SiteName = cs.Site!.Name })
            .ToListAsync();

        var controlStatusDict = controlStatuses
            .GroupBy(cs => cs.ControlId)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Build a CCI to Site findings lookup for efficient processing
        var cciToSiteFindings = new Dictionary<string, Dictionary<int, List<string>>>();
        foreach (var finding in findingsWithCCIs)
        {
            if (string.IsNullOrEmpty(finding.CCIReferences)) continue;
            var ccis = finding.CCIReferences.Split(',', StringSplitOptions.RemoveEmptyEntries);
            foreach (var cci in ccis)
            {
                var trimmedCci = cci.Trim();
                if (!cciToSiteFindings.ContainsKey(trimmedCci))
                {
                    cciToSiteFindings[trimmedCci] = new Dictionary<int, List<string>>();
                }
                if (!cciToSiteFindings[trimmedCci].ContainsKey(finding.SiteId))
                {
                    cciToSiteFindings[trimmedCci][finding.SiteId] = new List<string>();
                }
                cciToSiteFindings[trimmedCci][finding.SiteId].Add(finding.Result ?? "unknown");
            }
        }

        // Build site name lookup
        var siteNameLookup = sites.ToDictionary(s => s.Id, s => s.Name);

        // Build view models with compliance scores per site
        var viewModels = new List<NISTCatalogViewModel>();

        foreach (var control in catalogControls)
        {
            var viewModel = new NISTCatalogViewModel
            {
                Control = control,
                SiteScores = new Dictionary<int, SiteComplianceScore>()
            };

            // Get CCIs for this control
            var controlCCIs = control.CCIs.Select(c => c.CCI).ToList();

            if (controlCCIs.Any())
            {
                // Aggregate findings from all CCIs for this control
                var siteFindingCounts = new Dictionary<int, (int Total, int Pass, int Fail, int NA, int NotChecked)>();

                foreach (var cci in controlCCIs)
                {
                    if (cciToSiteFindings.TryGetValue(cci, out var sitesWithCci))
                    {
                        foreach (var kvp in sitesWithCci)
                        {
                            if (!siteFindingCounts.ContainsKey(kvp.Key))
                            {
                                siteFindingCounts[kvp.Key] = (0, 0, 0, 0, 0);
                            }

                            var current = siteFindingCounts[kvp.Key];
                            var results = kvp.Value;
                            siteFindingCounts[kvp.Key] = (
                                current.Total + results.Count,
                                current.Pass + results.Count(r => r == "pass"),
                                current.Fail + results.Count(r => r == "fail"),
                                current.NA + results.Count(r => r == "notapplicable"),
                                current.NotChecked + results.Count(r => r == "notchecked")
                            );
                        }
                    }
                }

                // Build site scores from aggregated data
                foreach (var kvp in siteFindingCounts)
                {
                    var siteScore = new SiteComplianceScore
                    {
                        SiteId = kvp.Key,
                        SiteName = siteNameLookup.GetValueOrDefault(kvp.Key, "Unknown"),
                        TotalFindings = kvp.Value.Total,
                        PassedFindings = kvp.Value.Pass,
                        FailedFindings = kvp.Value.Fail,
                        NotApplicable = kvp.Value.NA,
                        NotChecked = kvp.Value.NotChecked
                    };

                    // Add control status if it exists for this site
                    if (controlStatusDict.TryGetValue(control.ControlId, out var statuses))
                    {
                        var siteStatus = statuses.FirstOrDefault(s => s.SiteId == kvp.Key);
                        if (siteStatus != null)
                        {
                            siteScore.ControlStatus = siteStatus.Status;
                            siteScore.IsManualOverride = siteStatus.IsManualOverride;
                        }
                    }

                    viewModel.SiteScores[kvp.Key] = siteScore;
                }

                viewModel.TotalFindings = siteFindingCounts.Values.Sum(v => v.Total);
                var controlPassed = siteFindingCounts.Values.Sum(v => v.Pass);
                var controlNA = siteFindingCounts.Values.Sum(v => v.NA);
                var controlApplicable = viewModel.TotalFindings - controlNA;
                viewModel.OverallCompliance = controlApplicable > 0
                    ? Math.Round((double)controlPassed / controlApplicable * 100, 1)
                    : 0;
            }

            // Also check for control statuses on sites that don't have findings
            if (controlStatusDict.TryGetValue(control.ControlId, out var controlStatusList))
            {
                foreach (var status in controlStatusList)
                {
                    // Add site score if not already present
                    if (!viewModel.SiteScores.ContainsKey(status.SiteId))
                    {
                        viewModel.SiteScores[status.SiteId] = new SiteComplianceScore
                        {
                            SiteId = status.SiteId,
                            SiteName = status.SiteName ?? "",
                            ControlStatus = status.Status,
                            IsManualOverride = status.IsManualOverride
                        };
                    }
                }
            }

            viewModels.Add(viewModel);
        }

        // Apply filters BEFORE sorting/pagination
        if (!string.IsNullOrEmpty(controlFamily))
        {
            viewModels = viewModels.Where(vm => vm.Control.ControlId.StartsWith(controlFamily + "-")).ToList();
        }

        if (!string.IsNullOrEmpty(searchTerm))
        {
            viewModels = viewModels.Where(vm =>
                vm.Control.ControlId.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                vm.Control.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                vm.Control.ControlText.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                vm.Control.CCIs.Any(cci => cci.CCI.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))).ToList();
        }

        // Calculate summary statistics BEFORE pagination
        var totalControlsBeforePaging = viewModels.Count;
        var controlsWithCCIs = viewModels.Count(vm => vm.Control.CCIs.Any());
        var controlsWithFindings = viewModels.Count(vm => vm.TotalFindings > 0);
        var totalFindings = viewModels.Sum(vm => vm.TotalFindings);
        var totalPassed = viewModels.SelectMany(vm => vm.SiteScores.Values).Sum(s => s.PassedFindings);
        var totalApplicable = totalFindings - viewModels.SelectMany(vm => vm.SiteScores.Values).Sum(s => s.NotApplicable);
        var overallCompliance = totalApplicable > 0 ? Math.Round((double)totalPassed / totalApplicable * 100, 1) : 0;

        // Sort by control ID (natural sort: AC-1, AC-2, AC-11)
        viewModels = OrderByControlId(viewModels, vm => vm.Control.ControlId).ToList();

        // Apply pagination
        var totalPages = (int)Math.Ceiling(viewModels.Count / (double)pageSize);
        page = Math.Max(1, Math.Min(page, totalPages > 0 ? totalPages : 1));
        var pagedViewModels = viewModels.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        // Get unique control families for filter (from cached catalog)
        var controlFamilies = catalogControls
            .Select(c => c.ControlId.Split('-')[0])
            .Distinct()
            .OrderBy(f => f)
            .ToList();

        // Get assessment counts per control efficiently
        var assessmentCounts = await _context.CCIAssessments
            .GroupBy(a => a.ControlId)
            .Select(g => new { ControlId = g.Key, Count = g.Count() })
            .ToListAsync();

        foreach (var count in assessmentCounts)
        {
            ViewData[$"AssessmentCount_{count.ControlId}"] = count.Count;
        }

        ViewData["ControlFamilies"] = controlFamilies;
        ViewData["Sites"] = sites;
        ViewData["SearchTerm"] = searchTerm;
        ViewData["SelectedControlFamily"] = controlFamily;
        ViewData["SelectedSiteId"] = siteId;
        ViewData["TotalControls"] = totalControlsBeforePaging;
        ViewData["ControlsWithFindings"] = controlsWithFindings;
        ViewData["ControlsWithCCIs"] = controlsWithCCIs;
        ViewData["OverallCompliance"] = overallCompliance;

        // Pagination data
        ViewData["CurrentPage"] = page;
        ViewData["PageSize"] = pageSize;
        ViewData["TotalPages"] = totalPages;

        return View(pagedViewModels);
    }

    // GET: NISTCompliance/ComplianceScores
    public async Task<IActionResult> ComplianceScores(string? searchTerm, string? controlFamily, int? siteId)
    {
        // Get all asset findings with CCIs
        var findingsQuery = _context.AssetFindings
            .Include(f => f.Asset)
            .ThenInclude(a => a!.Site)
            .Where(f => !string.IsNullOrEmpty(f.CCIReferences))
            .AsQueryable();

        // Apply site filter
        if (siteId.HasValue)
        {
            findingsQuery = findingsQuery.Where(f => f.Asset!.SiteId == siteId.Value);
        }

        var findings = await findingsQuery.ToListAsync();

        // Extract all CCIs from findings
        var allCCIs = findings
            .SelectMany(f => f.CCIReferences!.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(cci => cci.Trim()))
            .Distinct()
            .ToList();

        // Get CCI controls with their NIST references
        var cciControls = await _context.CCIControls
            .Include(c => c.References)
            .Where(c => allCCIs.Contains(c.CCINumber))
            .ToListAsync();

        // Map findings to NIST controls and calculate compliance scores
        var controlScores = new List<NISTControlScore>();

        foreach (var cciControl in cciControls)
        {
            var nistReferences = cciControl.References?.Where(r => r.Creator == "NIST").ToList() ?? new List<Models.CCIReference>();

            foreach (var nistRef in nistReferences)
            {
                // Build control ID - avoid redundancy if ControlNumber already includes family prefix
                var controlId = nistRef.ControlNumber?.StartsWith(nistRef.ControlFamily + "-") == true
                    ? nistRef.ControlNumber
                    : $"{nistRef.ControlFamily}-{nistRef.ControlNumber}";

                if (!string.IsNullOrEmpty(nistRef.ControlEnhancement))
                {
                    controlId += $"({nistRef.ControlEnhancement})";
                }

                // Find all findings that map to this CCI
                var relatedFindings = findings
                    .Where(f => f.CCIReferences!.Contains(cciControl.CCINumber))
                    .ToList();

                if (relatedFindings.Any())
                {
                    var existingScore = controlScores.FirstOrDefault(s => s.ControlIdentifier == controlId);
                    if (existingScore == null)
                    {
                        existingScore = new NISTControlScore
                        {
                            ControlIdentifier = controlId,
                            ControlFamily = nistRef.ControlFamily ?? "",
                            ControlNumber = nistRef.ControlNumber ?? "",
                            ControlEnhancement = nistRef.ControlEnhancement,
                            Version = nistRef.Version ?? "",
                            CCIs = new List<string>(),
                            TotalFindings = 0,
                            PassedFindings = 0,
                            FailedFindings = 0,
                            NotApplicable = 0,
                            NotChecked = 0,
                            AffectedAssets = new List<string>()
                        };
                        controlScores.Add(existingScore);
                    }

                    if (!existingScore.CCIs.Contains(cciControl.CCINumber))
                    {
                        existingScore.CCIs.Add(cciControl.CCINumber);
                    }

                    existingScore.TotalFindings += relatedFindings.Count;
                    existingScore.PassedFindings += relatedFindings.Count(f => f.Result == "pass");
                    existingScore.FailedFindings += relatedFindings.Count(f => f.Result == "fail");
                    existingScore.NotApplicable += relatedFindings.Count(f => f.Result == "notapplicable");
                    existingScore.NotChecked += relatedFindings.Count(f => f.Result == "notchecked");

                    foreach (var finding in relatedFindings)
                    {
                        if (finding.Asset != null && !existingScore.AffectedAssets.Contains(finding.Asset.Name))
                        {
                            existingScore.AffectedAssets.Add(finding.Asset.Name);
                        }
                    }
                }
            }
        }

        // Apply filters
        if (!string.IsNullOrEmpty(controlFamily))
        {
            controlScores = controlScores.Where(s => s.ControlFamily == controlFamily).ToList();
        }

        if (!string.IsNullOrEmpty(searchTerm))
        {
            controlScores = controlScores.Where(s =>
                s.ControlIdentifier.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                s.ControlFamily.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                s.CCIs.Any(cci => cci.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))).ToList();
        }

        // Sort by control identifier (natural sort: AC-1, AC-2, AC-11)
        controlScores = OrderByControlId(controlScores, s => s.ControlIdentifier).ToList();

        // Get unique control families for filter
        var controlFamilies = controlScores.Select(s => s.ControlFamily).Distinct().OrderBy(f => f).ToList();

        // Get sites for filter
        var sites = await _context.Sites.OrderBy(s => s.Name).ToListAsync();

        ViewData["ControlFamilies"] = controlFamilies;
        ViewData["Sites"] = sites;
        ViewData["SearchTerm"] = searchTerm;
        ViewData["SelectedControlFamily"] = controlFamily;
        ViewData["SelectedSiteId"] = siteId;
        ViewData["TotalControls"] = controlScores.Count;
        ViewData["TotalFindings"] = controlScores.Sum(s => s.TotalFindings);

        return View(controlScores);
    }

    // GET: NISTCompliance/ControlVulnerabilities - View STIG vulnerabilities for a specific NIST control
    public async Task<IActionResult> ControlVulnerabilities(string controlId, int? siteId)
    {
        // Load NIST catalog from cache
        var catalogDict = await GetCachedCatalogDictAsync();

        if (!catalogDict.Any())
        {
            TempData["ErrorMessage"] = "NIST catalog could not be loaded.";
            return RedirectToAction("ComplianceScores");
        }

        // Try to find the exact control ID first, then fall back to base control
        string lookupControlId = controlId;
        if (!catalogDict.ContainsKey(controlId))
        {
            // Extract base control if this is an enhancement
            var parenIndex = controlId.IndexOf('(');
            var dotIndex = controlId.LastIndexOf('.');

            if (parenIndex > 0)
            {
                lookupControlId = controlId.Substring(0, parenIndex);
            }
            else if (dotIndex > 0)
            {
                var afterDot = controlId.Substring(dotIndex + 1);
                if (int.TryParse(afterDot, out _))
                {
                    lookupControlId = controlId.Substring(0, dotIndex);
                }
            }

            if (!catalogDict.ContainsKey(lookupControlId))
            {
                TempData["ErrorMessage"] = $"Control {controlId} not found (tried base control {lookupControlId}).";
                return RedirectToAction("ComplianceScores");
            }
        }

        // Get control from cache
        var cachedControl = catalogDict[lookupControlId];
        var control = new NISTCatalogControl
        {
            ControlId = controlId,
            Name = cachedControl.Name,
            ControlText = cachedControl.ControlText,
            CCIs = cachedControl.CCIs
        };

        var controlCCIs = control.CCIs.Select(c => c.CCI).ToList();

        // Get STIG findings that map to this control's CCIs
        var findingsQuery = _context.AssetFindings
            .Include(f => f.Asset)
            .ThenInclude(a => a!.Site)
            .Where(f => !string.IsNullOrEmpty(f.CCIReferences))
            .AsQueryable();

        if (siteId.HasValue)
        {
            findingsQuery = findingsQuery.Where(f => f.Asset!.SiteId == siteId.Value);
        }

        var allFindings = await findingsQuery.ToListAsync();
        var matchingFindings = controlCCIs.Any()
            ? allFindings.Where(f => controlCCIs.Any(cci => f.CCIReferences!.Contains(cci))).ToList()
            : new List<AssetFinding>();

        // Get STIG Library entries for title information
        var vulnIds = matchingFindings.Where(f => !string.IsNullOrEmpty(f.VulnId)).Select(f => f.VulnId!).Distinct().ToList();
        var stigLibrary = await _context.STIGLibrary
            .Where(s => vulnIds.Contains(s.VulnId))
            .ToDictionaryAsync(s => s.VulnId, s => s);

        // Group findings by asset for display
        var findingsByAsset = matchingFindings
            .GroupBy(f => new { f.Asset!.Id, f.Asset.Name, f.Asset.SiteId, SiteName = f.Asset.Site!.Name })
            .Select(g => new
            {
                AssetId = g.Key.Id,
                AssetName = g.Key.Name,
                SiteId = g.Key.SiteId,
                SiteName = g.Key.SiteName,
                Findings = g.OrderBy(f => f.CAT).ThenBy(f => f.VulnId).Select(f => new
                {
                    f.VulnId,
                    VulnTitle = !string.IsNullOrEmpty(f.VulnId) && stigLibrary.ContainsKey(f.VulnId) ? stigLibrary[f.VulnId].RuleTitle : "Unknown",
                    GroupTitle = !string.IsNullOrEmpty(f.VulnId) && stigLibrary.ContainsKey(f.VulnId) ? stigLibrary[f.VulnId].GroupId : null,
                    f.Result,
                    f.Severity,
                    f.CAT,
                    f.CCIReferences
                }).ToList(),
                TotalFindings = g.Count(),
                FailedFindings = g.Count(f => f.Result == "fail"),
                PassedFindings = g.Count(f => f.Result == "pass"),
                NotCheckedFindings = g.Count(f => f.Result == "notchecked")
            })
            .OrderBy(a => a.SiteName)
            .ThenBy(a => a.AssetName)
            .ToList();

        // Calculate summary statistics
        var totalFindings = matchingFindings.Count;
        var failedFindings = matchingFindings.Count(f => f.Result == "fail");
        var passedFindings = matchingFindings.Count(f => f.Result == "pass");
        var notCheckedFindings = matchingFindings.Count(f => f.Result == "notchecked");
        var notApplicable = matchingFindings.Count(f => f.Result == "notapplicable");
        var applicable = totalFindings - notApplicable;
        var compliancePercentage = applicable > 0 ? Math.Round((double)passedFindings / applicable * 100, 1) : 0;

        // Get sites for filter
        var sites = await _context.Sites.OrderBy(s => s.Name).ToListAsync();

        ViewData["Control"] = control;
        ViewData["ControlCCIs"] = controlCCIs;
        ViewData["FindingsByAsset"] = findingsByAsset;
        ViewData["TotalFindings"] = totalFindings;
        ViewData["FailedFindings"] = failedFindings;
        ViewData["PassedFindings"] = passedFindings;
        ViewData["NotCheckedFindings"] = notCheckedFindings;
        ViewData["NotApplicable"] = notApplicable;
        ViewData["CompliancePercentage"] = compliancePercentage;
        ViewData["Sites"] = sites;
        ViewData["SelectedSiteId"] = siteId;

        return View();
    }

    // GET: NISTCompliance/ControlDetails/{controlId}
    public async Task<IActionResult> ControlDetails(string controlId, int? siteId)
    {
        // Load NIST catalog from cache
        var catalogDict = await GetCachedCatalogDictAsync();

        if (!catalogDict.Any())
        {
            return NotFound();
        }

        // Try to find the exact control ID first, then fall back to base control
        string lookupControlId = controlId;
        if (!catalogDict.ContainsKey(controlId))
        {
            // Extract base control if this is an enhancement
            var parenIndex = controlId.IndexOf('(');
            var dotIndex = controlId.LastIndexOf('.');

            if (parenIndex > 0)
            {
                lookupControlId = controlId.Substring(0, parenIndex);
            }
            else if (dotIndex > 0)
            {
                var afterDot = controlId.Substring(dotIndex + 1);
                if (int.TryParse(afterDot, out _))
                {
                    lookupControlId = controlId.Substring(0, dotIndex);
                }
            }

            if (!catalogDict.ContainsKey(lookupControlId))
            {
                return NotFound();
            }
        }

        // Get control from cache
        var cachedControl = catalogDict[lookupControlId];
        var control = new NISTCatalogControl
        {
            ControlId = controlId,
            Name = cachedControl.Name,
            ControlText = cachedControl.ControlText,
            Discussion = cachedControl.Discussion,
            RelatedControls = cachedControl.RelatedControls,
            CCIs = cachedControl.CCIs
        };

        // Get all sites
        var sites = await _context.Sites.OrderBy(s => s.Name).ToListAsync();

        // Get CCIs for this control
        var controlCCIs = control.CCIs.Select(c => c.CCI).ToList();

        // Get STIG findings that map to this control
        var findingsQuery = _context.AssetFindings
            .Include(f => f.Asset)
            .ThenInclude(a => a!.Site)
            .Where(f => !string.IsNullOrEmpty(f.CCIReferences))
            .AsQueryable();

        if (siteId.HasValue)
        {
            findingsQuery = findingsQuery.Where(f => f.Asset!.SiteId == siteId.Value);
        }

        var allFindings = await findingsQuery.ToListAsync();
        var matchingFindings = controlCCIs.Any()
            ? allFindings.Where(f => controlCCIs.Any(cci => f.CCIReferences!.Contains(cci))).ToList()
            : new List<AssetFinding>();

        // Build site scores from STIGs
        var siteScores = new Dictionary<int, SiteComplianceScore>();
        foreach (var site in sites)
        {
            if (siteId.HasValue && site.Id != siteId.Value) continue;

            var siteFindings = matchingFindings.Where(f => f.Asset!.SiteId == site.Id).ToList();
            if (siteFindings.Any())
            {
                siteScores[site.Id] = new SiteComplianceScore
                {
                    SiteId = site.Id,
                    SiteName = site.Name,
                    TotalFindings = siteFindings.Count,
                    PassedFindings = siteFindings.Count(f => f.Result == "pass"),
                    FailedFindings = siteFindings.Count(f => f.Result == "fail"),
                    NotApplicable = siteFindings.Count(f => f.Result == "notapplicable"),
                    NotChecked = siteFindings.Count(f => f.Result == "notchecked"),
                    AffectedAssets = siteFindings.Select(f => f.Asset!.Name).Distinct().ToList()
                };
            }
        }

        // Get CCI assessments for this control
        var cciAssessments = await _context.CCIAssessments
            .Include(ca => ca.Site)
            .Where(ca => ca.ControlId == controlId)
            .ToListAsync();

        if (siteId.HasValue)
        {
            cciAssessments = cciAssessments.Where(ca => ca.SiteId == siteId.Value).ToList();
        }

        // Get control statuses
        var controlStatuses = await _context.ControlStatuses
            .Include(cs => cs.Site)
            .Where(cs => cs.ControlId == controlId)
            .ToListAsync();

        if (siteId.HasValue)
        {
            controlStatuses = controlStatuses.Where(cs => cs.SiteId == siteId.Value).ToList();
        }

        ViewData["Control"] = control;
        ViewData["Sites"] = sites;
        ViewData["SelectedSiteId"] = siteId;
        ViewData["SiteScores"] = siteScores;
        ViewData["MatchingFindings"] = matchingFindings;
        ViewData["CCIAssessments"] = cciAssessments;
        ViewData["ControlStatuses"] = controlStatuses;

        return View();
    }

    // POST: NISTCompliance/UpdateCCIAssessment
    [HttpPost]
    public async Task<IActionResult> UpdateCCIAssessment(
        string controlId,
        string cciNumber,
        int siteId,
        string status,
        bool affectsConfidentiality,
        bool affectsIntegrity,
        bool affectsAvailability,
        string? riskAssessmentNotes)
    {
        var username = User.Identity?.Name ?? "Unknown";
        var assessment = await _context.CCIAssessments
            .FirstOrDefaultAsync(ca => ca.CCINumber == cciNumber && ca.SiteId == siteId);

        if (assessment == null)
        {
            assessment = new CCIAssessment
            {
                CCINumber = cciNumber,
                ControlId = controlId,
                SiteId = siteId,
                CreatedBy = username,
                CreatedDate = DateTime.UtcNow
            };
            _context.CCIAssessments.Add(assessment);
        }

        assessment.Status = status;
        assessment.AffectsConfidentiality = affectsConfidentiality;
        assessment.AffectsIntegrity = affectsIntegrity;
        assessment.AffectsAvailability = affectsAvailability;
        assessment.RiskAssessmentNotes = riskAssessmentNotes;
        assessment.ModifiedBy = username;
        assessment.ModifiedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Recalculate overall control status
        await RecalculateControlStatus(controlId, siteId);

        TempData["SuccessMessage"] = "CCI assessment updated successfully.";
        return RedirectToAction("ControlDetails", new { controlId, siteId });
    }

    // POST: NISTCompliance/UpdateControlStatus
    [HttpPost]
    public async Task<IActionResult> UpdateControlStatus(
        string controlId,
        int siteId,
        string status,
        string? overrideReason)
    {
        var username = User.Identity?.Name ?? "Unknown";

        // Update the overall control status
        var controlStatus = await _context.ControlStatuses
            .FirstOrDefaultAsync(cs => cs.ControlId == controlId && cs.SiteId == siteId);

        if (controlStatus == null)
        {
            controlStatus = new ControlStatus
            {
                ControlId = controlId,
                SiteId = siteId
            };
            _context.ControlStatuses.Add(controlStatus);
        }

        controlStatus.Status = status;
        controlStatus.IsManualOverride = true;
        controlStatus.OverrideReason = overrideReason;
        controlStatus.ModifiedBy = username;
        controlStatus.ModifiedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // CASCADE: Update all CCIs for this control to match the overall status
        var cciAssessments = await _context.CCIAssessments
            .Where(ca => ca.ControlId == controlId && ca.SiteId == siteId)
            .ToListAsync();

        foreach (var assessment in cciAssessments)
        {
            assessment.Status = status;
            assessment.ModifiedBy = $"{username} (via Control Status)";
            assessment.ModifiedDate = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Control status updated to '{status}' and cascaded to {cciAssessments.Count} CCI(s).";
        return RedirectToAction("ControlDetails", new { controlId, siteId });
    }

    // Helper: Recalculate control status from CCIs (worst-case status wins)
    // This is called when a CCI status is updated to recalculate the overall control status
    private async Task RecalculateControlStatus(string controlId, int siteId)
    {
        var cciAssessments = await _context.CCIAssessments
            .Where(ca => ca.ControlId == controlId && ca.SiteId == siteId)
            .ToListAsync();

        if (!cciAssessments.Any()) return;

        // Status priority: Non-Compliant > Not Assessed > Compliant > Inherited > Not-Applicable
        // Lower number = worse status (higher priority)
        var statusPriority = new Dictionary<string, int>
        {
            { "Non-Compliant", 1 },
            { "Not Assessed", 2 },
            { "Compliant", 3 },
            { "Inherited", 4 },
            { "Not-Applicable", 5 }
        };

        // Get the worst status among all CCIs
        var worstStatus = cciAssessments
            .OrderBy(ca => statusPriority.ContainsKey(ca.Status) ? statusPriority[ca.Status] : 2)
            .First();

        var controlStatus = await _context.ControlStatuses
            .FirstOrDefaultAsync(cs => cs.ControlId == controlId && cs.SiteId == siteId);

        if (controlStatus == null)
        {
            controlStatus = new ControlStatus
            {
                ControlId = controlId,
                SiteId = siteId
            };
            _context.ControlStatuses.Add(controlStatus);
        }

        // ALWAYS update based on CCI statuses (bidirectional sync)
        // If any CCI is Non-Compliant, the whole control becomes Non-Compliant
        var previousStatus = controlStatus.Status;
        controlStatus.Status = worstStatus.Status;
        controlStatus.IsManualOverride = false; // Clear manual override flag when recalculated from CCIs
        controlStatus.ModifiedBy = "System (Calculated from CCIs)";
        controlStatus.ModifiedDate = DateTime.UtcNow;

        if (previousStatus != controlStatus.Status)
        {
            controlStatus.OverrideReason = $"Status changed from '{previousStatus}' to '{worstStatus.Status}' based on CCI assessments";
        }

        await _context.SaveChangesAsync();
    }

    // Helper: Natural sort for control IDs (AC-1, AC-2, AC-11 instead of AC-1, AC-11, AC-2)
    private static IEnumerable<T> OrderByControlId<T>(IEnumerable<T> items, Func<T, string> controlIdSelector)
    {
        return items.OrderBy(item =>
        {
            var controlId = controlIdSelector(item);
            var parts = controlId.Split('-');
            if (parts.Length < 2) return (parts[0], 0, "", 0);

            var family = parts[0];
            var rest = parts[1];

            // Extract base number and enhancement
            var parenIndex = rest.IndexOf('(');
            string numberPart, enhancementPart;
            if (parenIndex > 0)
            {
                numberPart = rest.Substring(0, parenIndex);
                enhancementPart = rest.Substring(parenIndex);
            }
            else
            {
                numberPart = rest;
                enhancementPart = "";
            }

            // Parse number
            int.TryParse(numberPart, out int number);

            // Parse enhancement number if exists
            int enhancement = 0;
            if (!string.IsNullOrEmpty(enhancementPart))
            {
                var enhMatch = System.Text.RegularExpressions.Regex.Match(enhancementPart, @"\((\d+)\)");
                if (enhMatch.Success)
                {
                    int.TryParse(enhMatch.Groups[1].Value, out enhancement);
                }
            }

            return (family, number, enhancementPart, enhancement);
        });
    }

}

// ViewModel for NIST Control Compliance Scores
public class NISTControlScore
{
    public string ControlIdentifier { get; set; } = string.Empty;
    public string ControlFamily { get; set; } = string.Empty;
    public string ControlNumber { get; set; } = string.Empty;
    public string? ControlEnhancement { get; set; }
    public string Version { get; set; } = string.Empty;
    public List<string> CCIs { get; set; } = new();
    public int TotalFindings { get; set; }
    public int PassedFindings { get; set; }
    public int FailedFindings { get; set; }
    public int NotApplicable { get; set; }
    public int NotChecked { get; set; }
    public List<string> AffectedAssets { get; set; } = new();

    public double CompliancePercentage
    {
        get
        {
            var applicable = TotalFindings - NotApplicable;
            if (applicable == 0) return 0;
            return Math.Round((double)PassedFindings / applicable * 100, 1);
        }
    }
}