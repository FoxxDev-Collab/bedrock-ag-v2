using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using System.Text.Json;

namespace Compliance_Tracker.Controllers;

public class STPController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _environment;
    private readonly FileStorageService _storageService;
    private readonly FileValidationService _validationService;

    public STPController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment environment,
        FileStorageService storageService,
        FileValidationService validationService)
    {
        _context = context;
        _userManager = userManager;
        _environment = environment;
        _storageService = storageService;
        _validationService = validationService;
    }

    // GET: STP
    public async Task<IActionResult> Index(string? searchTerm, string? status, int? siteId)
    {
        var stpsQuery = _context.SecurityTestPlans
            .Include(s => s.Site)
            .Include(s => s.Asset)
            .Include(s => s.ControlScopes)
            .Include(s => s.TestCases)
            .AsQueryable();

        // Apply filters
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            stpsQuery = stpsQuery.Where(s =>
                s.STPNumber.Contains(searchTerm) ||
                s.Title.Contains(searchTerm) ||
                s.TestObjective.Contains(searchTerm));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            stpsQuery = stpsQuery.Where(s => s.Status == status);
        }

        if (siteId.HasValue)
        {
            stpsQuery = stpsQuery.Where(s => s.SiteId == siteId.Value);
        }

        var stps = await stpsQuery
            .OrderByDescending(s => s.CreatedDate)
            .ToListAsync();

        // Calculate KPIs
        ViewData["TotalSTPs"] = stps.Count;
        ViewData["InProgressSTPs"] = stps.Count(s => s.Status == "In Progress" || s.Status == "Testing");
        ViewData["CompletedSTPs"] = stps.Count(s => s.Status == "Complete");
        ViewData["AverageCompletion"] = stps.Any() ? (int)stps.Average(s => s.PercentComplete) : 0;
        ViewData["TotalTestCases"] = stps.Sum(s => s.TestCases.Count);

        // Load sites for filter dropdown
        ViewData["Sites"] = await _context.Sites
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem { Value = s.Id.ToString(), Text = s.Name })
            .ToListAsync();

        // Pass current filter values
        ViewData["CurrentSearchTerm"] = searchTerm;
        ViewData["CurrentStatus"] = status;
        ViewData["CurrentSiteId"] = siteId;

        return View(stps);
    }

    // GET: STP/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var stp = await _context.SecurityTestPlans
            .Include(s => s.Site)
            .Include(s => s.Asset)
            .Include(s => s.ControlScopes)
            .Include(s => s.TestCases)
                .ThenInclude(tc => tc.AssignedToUser)
            .Include(s => s.TestCases)
                .ThenInclude(tc => tc.AssignedToTeam)
            .Include(s => s.TestCases)
                .ThenInclude(tc => tc.Evidence)
            .Include(s => s.TestCases)
                .ThenInclude(tc => tc.EvidenceLinks)
                    .ThenInclude(e => e.EvidenceFile)
            .Include(s => s.ActivityLogs)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (stp == null)
        {
            return NotFound();
        }

        // Populate users and teams for test case assignment dropdowns
        var users = await _userManager.Users
            .OrderBy(u => u.Email)
            .Select(u => new UserDto {
                Id = u.Id,
                Email = u.Email ?? string.Empty,
                FullName = (u.FirstName != null && u.LastName != null) ? u.FirstName + " " + u.LastName : u.Email ?? string.Empty
            })
            .ToListAsync();

        var teams = await _context.Teams
            .Where(t => t.IsActive)
            .OrderBy(t => t.Name)
            .ToListAsync();

        ViewBag.Users = users;
        ViewBag.Teams = teams;

        return View(stp);
    }

    // GET: STP/Create - Step 1: Select Site and Asset
    public async Task<IActionResult> Create(int? siteId)
    {
        // Load sites
        var sites = await _context.Sites
            .OrderBy(s => s.Name)
            .ToListAsync();
        ViewData["Sites"] = new SelectList(sites, "Id", "Name", siteId);

        // If site is selected, load assets for that site
        if (siteId.HasValue)
        {
            var assets = await _context.Assets
                .Where(a => a.SiteId == siteId.Value)
                .OrderBy(a => a.Name)
                .ToListAsync();
            ViewData["Assets"] = new SelectList(assets, "Id", "Name");
        }
        else
        {
            ViewData["Assets"] = new SelectList(Enumerable.Empty<Asset>(), "Id", "Name");
        }

        return View();
    }

    // GET: STP/CreateFromControl - Create STP from NIST Control findings
    public async Task<IActionResult> CreateFromControl(string controlId, int? siteId)
    {
        // Load NIST catalog to get CCIs for this control
        var catalogPath = Path.Combine(_environment.ContentRootPath, "Data", "catalog.json");
        var catalogJson = await System.IO.File.ReadAllTextAsync(catalogPath);
        var catalogDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(catalogJson);

        if (catalogDict == null || !catalogDict.ContainsKey(controlId))
        {
            TempData["ErrorMessage"] = $"Control {controlId} not found in NIST catalog.";
            return RedirectToAction("Create", new { siteId });
        }

        // Parse control and extract CCIs
        var controlData = catalogDict[controlId];
        var cciList = new List<string>();
        if (controlData.TryGetProperty("ccis", out var ccis))
        {
            cciList = ccis.EnumerateArray()
                .Select(c => c.TryGetProperty("cci", out var cci) ? cci.GetString() ?? "" : "")
                .Where(c => !string.IsNullOrEmpty(c))
                .ToList();
        }

        if (!cciList.Any())
        {
            TempData["ErrorMessage"] = $"Control {controlId} has no CCIs mapped. Cannot create STP.";
            return RedirectToAction("Create", new { siteId });
        }

        // Get all STIG findings that map to these CCIs
        var findingsQuery = _context.AssetFindings
            .Include(f => f.Asset)
            .ThenInclude(a => a!.Site)
            .Where(f => !string.IsNullOrEmpty(f.CCIReferences) &&
                       (f.Result == "notchecked" || f.Result == "fail"))
            .AsQueryable();

        if (siteId.HasValue)
        {
            findingsQuery = findingsQuery.Where(f => f.Asset!.SiteId == siteId.Value);
        }

        var allFindings = await findingsQuery.ToListAsync();
        var matchingFindings = allFindings
            .Where(f => cciList.Any(cci => f.CCIReferences!.Contains(cci)))
            .ToList();

        if (!matchingFindings.Any())
        {
            TempData["WarningMessage"] = $"No failed or unchecked findings found for control {controlId}.";
            return RedirectToAction("Create", new { siteId });
        }

        // Group findings by asset
        var affectedAssets = matchingFindings
            .GroupBy(f => new { f.Asset!.Id, f.Asset.Name, f.Asset.SiteId, SiteName = f.Asset.Site!.Name })
            .Select(g => new
            {
                g.Key.Id,
                g.Key.Name,
                g.Key.SiteId,
                g.Key.SiteName,
                FindingsCount = g.Count()
            })
            .ToList();

        // If only one asset is affected, go directly to SelectFindings
        if (affectedAssets.Count == 1)
        {
            var asset = affectedAssets.First();
            return RedirectToAction("SelectFindings", new
            {
                siteId = asset.SiteId,
                assetId = asset.Id,
                title = $"Security Test Plan for {controlId}",
                objective = $"Test STIG findings affecting NIST {controlId}",
                environment = "Production"
            });
        }

        // Multiple assets - show selection page
        ViewData["ControlId"] = controlId;
        ViewData["AffectedAssets"] = affectedAssets;
        ViewData["MatchingFindingsCount"] = matchingFindings.Count;
        ViewData["SelectedSiteId"] = siteId;

        return View(affectedAssets);
    }

    // GET: STP/SelectFindings - Step 2: Review STIG findings by CAT level
    public async Task<IActionResult> SelectFindings(int siteId, int assetId, string title, string objective, string environment)
    {
        var site = await _context.Sites.FindAsync(siteId);
        var asset = await _context.Assets.FindAsync(assetId);

        if (site == null || asset == null)
        {
            return NotFound();
        }

        // Get all STIG findings for this asset that are Open or Not Reviewed
        var findings = await _context.AssetFindings
            .Where(f => f.AssetId == assetId &&
                       (f.Result == "notchecked" || f.Result == "fail"))
            .OrderBy(f => f.CAT)
            .ThenBy(f => f.VulnId)
            .ToListAsync();

        if (!findings.Any())
        {
            // Pass empty data to view
            ViewData["SiteId"] = siteId;
            ViewData["SiteName"] = site.Name;
            ViewData["AssetId"] = assetId;
            ViewData["AssetName"] = asset.Name;
            ViewData["Title"] = title;
            ViewData["Objective"] = objective;
            ViewData["Environment"] = environment;

            return View(new List<AssetFinding>());
        }

        // Group findings by CAT level for summary
        var catSummary = findings
            .GroupBy(f => f.CAT ?? "Unknown")
            .Select(g => new
            {
                CAT = g.Key,
                Count = g.Count()
            })
            .OrderBy(s => s.CAT)
            .ToList();

        // Pass data to view
        ViewData["SiteId"] = siteId;
        ViewData["SiteName"] = site.Name;
        ViewData["AssetId"] = assetId;
        ViewData["AssetName"] = asset.Name;
        ViewData["Title"] = title;
        ViewData["Objective"] = objective;
        ViewData["Environment"] = environment;
        ViewData["CATSummary"] = catSummary;
        ViewData["TotalFindings"] = findings.Count;
        ViewData["CATICount"] = findings.Count(f => f.CAT == "CAT I");
        ViewData["CATIICount"] = findings.Count(f => f.CAT == "CAT II");
        ViewData["CATIIICount"] = findings.Count(f => f.CAT == "CAT III");

        return View(findings);
    }

    // POST: STP/GenerateTestPlan - Step 3: Auto-generate STP with test cases for STIG findings
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateTestPlan(
        int siteId,
        int assetId,
        string title,
        string objective,
        string environment,
        int[] selectedFindings, // Individual finding IDs selected by user
        DateTime? testingPeriodStart,
        DateTime? testingPeriodEnd)
    {
        if (selectedFindings == null || selectedFindings.Length == 0)
        {
            TempData["Error"] = "Please select at least one finding to test.";
            return RedirectToAction(nameof(SelectFindings), new { siteId, assetId, title, objective, environment });
        }

        var site = await _context.Sites.FindAsync(siteId);
        var asset = await _context.Assets.FindAsync(assetId);

        if (site == null || asset == null)
        {
            return NotFound();
        }

        // Generate STP Number
        var year = DateTime.Now.Year;
        var lastSTP = await _context.SecurityTestPlans
            .Where(s => s.STPNumber.StartsWith($"STP-{year}-"))
            .OrderByDescending(s => s.STPNumber)
            .FirstOrDefaultAsync();

        int nextNumber = 1;
        if (lastSTP != null)
        {
            var lastNumberStr = lastSTP.STPNumber.Split('-').Last();
            if (int.TryParse(lastNumberStr, out int lastNumber))
            {
                nextNumber = lastNumber + 1;
            }
        }
        string stpNumber = $"STP-{year}-{nextNumber:D3}";

        // Create the Security Test Plan
        var stp = new SecurityTestPlan
        {
            STPNumber = stpNumber,
            Title = title,
            SiteId = siteId,
            AssetId = assetId,
            TestObjective = objective,
            TestEnvironment = environment,
            TestingPeriodStart = testingPeriodStart,
            TestingPeriodEnd = testingPeriodEnd,
            Status = "Planning",
            PercentComplete = 0,
            CreatedBy = User.Identity?.Name ?? "Unknown",
            CreatedDate = DateTime.UtcNow,
            ModifiedDate = DateTime.UtcNow,
            ModifiedBy = User.Identity?.Name ?? "Unknown"
        };

        _context.SecurityTestPlans.Add(stp);
        await _context.SaveChangesAsync(); // Save to get STP ID

        // Get findings by IDs (user's cherry-picked selection)
        var findings = await _context.AssetFindings
            .Where(f => selectedFindings.Contains(f.Id))
            .ToListAsync();

        // Group findings by CAT for activity log
        var catGroups = findings.GroupBy(f => f.CAT ?? "Unknown").Select(g => $"{g.Key} ({g.Count()})").ToList();

        // Create activity log
        var activityLog = new STPActivityLog
        {
            STPId = stp.Id,
            ActivityType = "Created",
            Description = $"Security Test Plan created for {asset.Name} at {site.Name} - Testing {findings.Count} findings: {string.Join(", ", catGroups)}",
            PerformedBy = User.Identity?.Name ?? "Unknown",
            Timestamp = DateTime.UtcNow
        };
        _context.STPActivityLogs.Add(activityLog);

        // Create ONE test case per vulnerability
        int totalTestCasesCreated = 0;
        foreach (var finding in findings)
        {
            // Get first CCI if available for grouping
            var primaryCCI = string.Empty;
            var cciDefinition = string.Empty;
            if (!string.IsNullOrEmpty(finding.CCIReferences))
            {
                primaryCCI = finding.CCIReferences.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? "";

                // Get CCI definition
                if (!string.IsNullOrEmpty(primaryCCI))
                {
                    var cciControl = await _context.CCIControls.FirstOrDefaultAsync(c => c.CCINumber == primaryCCI);
                    if (cciControl != null)
                    {
                        cciDefinition = cciControl.Definition;
                    }
                }
            }

            var testCase = new STPTestCase
            {
                STPId = stp.Id,
                ControlId = "", // No control grouping for STIG-focused approach
                CCINumber = primaryCCI,
                CCIDefinition = cciDefinition,

                // STIG/Vulnerability info (PRIMARY FOCUS)
                VulnId = finding.VulnId ?? "",
                RuleId = finding.RuleId,
                VulnTitle = null, // Can be populated from STIGLibrary if needed
                Severity = finding.Severity,

                // Link to finding for real-time compliance updates
                FindingId = finding.Id,

                TestMethod = "Examine", // Default - can be updated later
                TestStatus = "Not Started",
                AssignedTo = null, // Open assignment
                CreatedDate = DateTime.UtcNow,
                ModifiedDate = DateTime.UtcNow,
                ModifiedBy = User.Identity?.Name ?? "Unknown"
            };
            _context.STPTestCases.Add(testCase);
            totalTestCasesCreated++;
        }

        await _context.SaveChangesAsync();

        // Create calendar event for STP testing period
        await CreateOrUpdateCalendarEventForSTP(stp);

        TempData["Success"] = $"Security Test Plan {stpNumber} created successfully with {totalTestCasesCreated} STIG test cases.";
        return RedirectToAction(nameof(Details), new { id = stp.Id });
    }

    // GET: STP/TestCaseDetails/5 - Dedicated page for test case execution
    public async Task<IActionResult> TestCaseDetails(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var testCase = await _context.STPTestCases
            .Include(tc => tc.STP)
                .ThenInclude(s => s!.Site)
            .Include(tc => tc.STP)
                .ThenInclude(s => s!.Asset)
            .Include(tc => tc.AssignedToUser)
            .Include(tc => tc.AssignedToTeam)
            .Include(tc => tc.Finding)
            .Include(tc => tc.EvidenceLinks)
                .ThenInclude(e => e.EvidenceFile)
            .Include(tc => tc.POAM)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (testCase == null)
        {
            return NotFound();
        }

        // Load STIG data for Check Text and Fix Text display
        if (!string.IsNullOrEmpty(testCase.VulnId))
        {
            var stigData = await _context.STIGLibrary
                .FirstOrDefaultAsync(s => s.VulnId == testCase.VulnId);
            ViewBag.STIGLibrary = stigData;
        }

        // Load users and teams for assignment dropdowns
        var users = await _userManager.Users
            .OrderBy(u => u.Email)
            .Select(u => new UserDto
            {
                Id = u.Id,
                Email = u.Email ?? string.Empty,
                FullName = (u.FirstName != null && u.LastName != null) ? u.FirstName + " " + u.LastName : u.Email ?? string.Empty
            })
            .ToListAsync();

        var teams = await _context.Teams
            .Where(t => t.IsActive)
            .OrderBy(t => t.Name)
            .ToListAsync();

        ViewBag.Users = users;
        ViewBag.Teams = teams;

        // Load available evidence files for dropdown
        var evidenceFiles = await _context.EvidenceFiles
            .Where(e => !e.IsDeleted)
            .OrderByDescending(e => e.UploadedDate)
            .Select(e => new
            {
                e.Id,
                e.OriginalFileName,
                e.Description,
                e.Category,
                e.FileSize,
                e.UploadedDate,
                FileSizeFormatted = FormatFileSize(e.FileSize)
            })
            .ToListAsync();

        ViewBag.EvidenceFiles = evidenceFiles;

        return View(testCase);
    }

    // Helper method to format file size
    private static string FormatFileSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }

    // POST: STP/UpdateTestCase - Update individual test case
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateTestCase(
        int testCaseId,
        string testMethod,
        string? testProcedure,
        string? expectedResult,
        string testStatus,
        string? assignedToUserId,
        int? assignedToTeamId,
        DateTime? testDate,
        string? testedBy,
        string? actualResult,
        string? notes,
        string? recommendedAction)
    {
        var testCase = await _context.STPTestCases
            .Include(tc => tc.STP)
            .FirstOrDefaultAsync(tc => tc.Id == testCaseId);

        if (testCase == null)
        {
            return NotFound();
        }

        var oldStatus = testCase.TestStatus;

        testCase.TestMethod = testMethod;
        testCase.TestProcedure = testProcedure;
        testCase.ExpectedResult = expectedResult;
        testCase.TestStatus = testStatus;

        // Handle FK-based assignments
        testCase.AssignedToUserId = assignedToUserId;
        testCase.AssignedToTeamId = assignedToTeamId;

        // Auto-populate denormalized AssignedTo text field for backward compatibility
        if (!string.IsNullOrEmpty(assignedToUserId))
        {
            var assignedUser = await _userManager.FindByIdAsync(assignedToUserId);
            if (assignedUser != null)
            {
                testCase.AssignedTo = $"{assignedUser.FirstName} {assignedUser.LastName}".Trim();
                if (string.IsNullOrEmpty(testCase.AssignedTo))
                {
                    testCase.AssignedTo = assignedUser.Email;
                }
            }
        }
        else
        {
            testCase.AssignedTo = null;
        }

        testCase.TestDate = testDate;
        testCase.TestedBy = testedBy;
        testCase.ActualResult = actualResult;
        testCase.Notes = notes;
        testCase.RecommendedAction = recommendedAction;
        testCase.ModifiedDate = DateTime.UtcNow;
        testCase.ModifiedBy = User.Identity?.Name ?? "Unknown";

        // Update linked AssetFinding when test status changes to Pass/Fail/Not Applicable
        // This ensures test case results override scan results for continuous vulnerability treatment
        if (!string.IsNullOrEmpty(testStatus))
        {
            var finding = await _context.AssetFindings.FindAsync(testCase.FindingId);
            if (finding != null)
            {
                var oldResult = finding.Result;

                // Map test status to finding result
                finding.Result = testStatus switch
                {
                    "Pass" => "pass",
                    "Passed" => "pass",
                    "Fail" => "fail",
                    "Failed" => "fail",
                    "Not Applicable" => "notapplicable",
                    "Not Started" => finding.Result, // Keep existing
                    "In Progress" => finding.Result, // Keep existing
                    _ => finding.Result
                };

                // Update finding details with test information
                if (testDate.HasValue)
                {
                    finding.CheckTime = testDate.Value;
                }

                if (!string.IsNullOrEmpty(testedBy))
                {
                    finding.ModifiedBy = testedBy;
                }

                finding.LastModifiedDate = DateTime.UtcNow;

                // Build comprehensive comment with test details
                var commentParts = new List<string> {
                    $"Manual test performed on {testDate?.ToString("MM/dd/yyyy") ?? DateTime.UtcNow.ToString("MM/dd/yyyy")} via STP {testCase.STP!.STPNumber}"
                };

                if (!string.IsNullOrEmpty(testedBy))
                {
                    commentParts.Add($"Tested by: {testedBy}");
                }

                if (!string.IsNullOrEmpty(actualResult))
                {
                    commentParts.Add($"Result: {actualResult}");
                }

                if (oldResult != finding.Result)
                {
                    commentParts.Add($"Status changed from '{oldResult}' to '{finding.Result}'");
                    finding.LastStatusChangeDate = DateTime.UtcNow;
                    finding.PreviousResult = oldResult;
                }

                finding.Comments = string.Join(". ", commentParts);

                // Track when findings are remediated via testing
                if (finding.Result == "pass" && oldResult != "pass")
                {
                    finding.IsRemediated = true;
                    finding.RemediatedDate = testDate ?? DateTime.UtcNow;
                    finding.RemediatedBy = testedBy ?? User.Identity?.Name ?? "Unknown";
                    finding.RemediationNotes = $"Validated as compliant through STP testing: {actualResult}";
                }

                // Enable ManualOverride protection when test is completed with a definitive result
                // This prevents future scan imports from overwriting manually verified findings
                if (testStatus == "Pass" || testStatus == "Passed" || testStatus == "Fail" || testStatus == "Failed" || testStatus == "Not Applicable")
                {
                    finding.ManualOverride = true;
                    finding.ManualOverrideDate = DateTime.UtcNow;
                    finding.ManualOverrideBy = testedBy ?? User.Identity?.Name ?? "Unknown";
                    finding.ManualOverrideReason = $"Verified through STP testing ({testCase.STP!.STPNumber}). " +
                        $"Test result: {testStatus}. This finding is protected from scan import overwrites.";
                    finding.STPTestCaseId = testCase.Id;
                }
            }
        }

        await _context.SaveChangesAsync();

        // Update control scope statistics
        await UpdateControlScopeStats(testCase.STP!.Id, testCase.ControlId);

        // Update STP overall completion
        await UpdateSTPCompletion(testCase.STP.Id);

        // Log activity if status changed
        if (oldStatus != testStatus)
        {
            var activityLog = new STPActivityLog
            {
                STPId = testCase.STP.Id,
                ActivityType = "TestStatusChanged",
                Description = $"Test case for {testCase.VulnId} ({testCase.CCINumber}) changed from {oldStatus} to {testStatus}",
                PerformedBy = User.Identity?.Name ?? "Unknown",
                Timestamp = DateTime.UtcNow
            };
            _context.STPActivityLogs.Add(activityLog);
            await _context.SaveChangesAsync();
        }

        TempData["Success"] = "Test case updated successfully.";
        return RedirectToAction(nameof(Details), new { id = testCase.STPId });
    }

    // POST: STP/CreatePOAMFromTestCase - Create POAM from failed test case
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePOAMFromTestCase(int testCaseId)
    {
        var testCase = await _context.STPTestCases
            .Include(tc => tc.STP)
                .ThenInclude(stp => stp!.Site)
            .Include(tc => tc.STP)
                .ThenInclude(stp => stp!.Asset)
            .FirstOrDefaultAsync(tc => tc.Id == testCaseId);

        if (testCase == null || testCase.STP == null)
        {
            return NotFound();
        }

        // Generate POAM Number
        var year = DateTime.Now.Year;
        var lastPOAM = await _context.POAMs
            .Where(p => p.POAMNumber.StartsWith($"POAM-{year}-"))
            .OrderByDescending(p => p.POAMNumber)
            .FirstOrDefaultAsync();

        int nextNumber = 1;
        if (lastPOAM != null)
        {
            var lastNumberStr = lastPOAM.POAMNumber.Split('-').Last();
            if (int.TryParse(lastNumberStr, out int lastNumber))
            {
                nextNumber = lastNumber + 1;
            }
        }
        string poamNumber = $"POAM-{year}-{nextNumber:D3}";

        // Create POAM from test case
        var poam = new POAM
        {
            POAMNumber = poamNumber,
            Title = $"Remediation: {testCase.CCIDefinition}",
            SiteId = testCase.STP.SiteId,
            ControlId = testCase.ControlId,
            CCIReferences = testCase.CCINumber,
            WeaknessDescription = $"Failed test case: {testCase.CCIDefinition}\n\nActual Result: {testCase.ActualResult}",
            WeaknessSource = "Security Test Plan",
            RiskLevel = "Medium", // Default - should be updated
            Likelihood = "Medium",
            Impact = "Medium",
            RiskAssessment = testCase.RecommendedAction ?? "Assessment required based on test results",
            MitigationStrategy = testCase.RecommendedAction ?? "Strategy to be determined",
            MitigationType = "Remediation",
            Status = "To Do", // Unified Task Board workflow
            // PercentComplete is now auto-calculated from milestones
            CreatedDate = DateTime.UtcNow,
            CreatedBy = User.Identity?.Name ?? "Unknown",
            ModifiedDate = DateTime.UtcNow,
            ModifiedBy = User.Identity?.Name ?? "Unknown"
        };

        _context.POAMs.Add(poam);
        await _context.SaveChangesAsync();

        // Link POAM to test case
        testCase.POAMCreated = true;
        testCase.POAMId = poam.Id;
        testCase.ModifiedDate = DateTime.UtcNow;
        testCase.ModifiedBy = User.Identity?.Name ?? "Unknown";
        await _context.SaveChangesAsync();

        // Log activity
        var activityLog = new STPActivityLog
        {
            STPId = testCase.STPId,
            ActivityType = "POAMCreated",
            Description = $"POAM {poamNumber} created from failed test case {testCase.CCINumber}",
            RelatedData = JsonSerializer.Serialize(new { POAMId = poam.Id }),
            PerformedBy = User.Identity?.Name ?? "Unknown",
            Timestamp = DateTime.UtcNow
        };
        _context.STPActivityLogs.Add(activityLog);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"POAM {poamNumber} created successfully from test case.";
        return RedirectToAction("Details", "POAM", new { id = poam.Id });
    }

    // Helper: Update control scope statistics
    private async Task UpdateControlScopeStats(int stpId, string controlId)
    {
        var controlScope = await _context.STPControlScopes
            .FirstOrDefaultAsync(cs => cs.STPId == stpId && cs.ControlId == controlId);

        if (controlScope == null) return;

        var testCases = await _context.STPTestCases
            .Where(tc => tc.STPId == stpId && tc.ControlId == controlId)
            .ToListAsync();

        controlScope.TotalTestCases = testCases.Count;
        controlScope.PassedTestCases = testCases.Count(tc => tc.TestStatus == "Pass");
        controlScope.FailedTestCases = testCases.Count(tc => tc.TestStatus == "Fail");
        controlScope.InProgressTestCases = testCases.Count(tc => tc.TestStatus == "In Progress");
        controlScope.NotStartedTestCases = testCases.Count(tc => tc.TestStatus == "Not Started");
        controlScope.NotApplicableTestCases = testCases.Count(tc => tc.TestStatus == "Not Applicable");

        if (testCases.Count > 0)
        {
            var completedTests = testCases.Count(tc => tc.TestStatus == "Pass" || tc.TestStatus == "Fail" || tc.TestStatus == "Not Applicable");
            controlScope.CompletionPercentage = (int)((completedTests / (double)testCases.Count) * 100);
        }

        await _context.SaveChangesAsync();
    }

    // Helper: Update STP overall completion
    private async Task UpdateSTPCompletion(int stpId)
    {
        var stp = await _context.SecurityTestPlans
            .Include(s => s.TestCases)
            .FirstOrDefaultAsync(s => s.Id == stpId);

        if (stp == null) return;

        var totalTests = stp.TestCases.Count;
        if (totalTests > 0)
        {
            var completedTests = stp.TestCases.Count(tc => tc.TestStatus == "Pass" || tc.TestStatus == "Fail" || tc.TestStatus == "Not Applicable");
            stp.PercentComplete = (int)((completedTests / (double)totalTests) * 100);

            // Auto-update status based on completion
            if (stp.PercentComplete == 0)
            {
                stp.Status = "Planning";
            }
            else if (stp.PercentComplete == 100)
            {
                stp.Status = "Complete";
            }
            else if (stp.PercentComplete > 0)
            {
                stp.Status = "Testing";
            }

            stp.ModifiedDate = DateTime.UtcNow;
            stp.ModifiedBy = User.Identity?.Name ?? "Unknown";
            await _context.SaveChangesAsync();
        }
    }

    // POST: STP/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var stp = await _context.SecurityTestPlans.FindAsync(id);
        if (stp != null)
        {
            _context.SecurityTestPlans.Remove(stp);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Security Test Plan deleted successfully.";
        }
        return RedirectToAction(nameof(Index));
    }

    // POST: STP/LinkEvidence - Link existing evidence to test case
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LinkEvidence(int testCaseId, int evidenceFileId, string linkType, string? notes)
    {
        try
        {
            var testCase = await _context.STPTestCases.FindAsync(testCaseId);
            if (testCase == null)
            {
                return Json(new { success = false, message = "Test case not found." });
            }

            var evidenceFile = await _context.EvidenceFiles.FindAsync(evidenceFileId);
            if (evidenceFile == null || evidenceFile.IsDeleted)
            {
                return Json(new { success = false, message = "Evidence file not found." });
            }

            // Check if already linked
            var existingLink = await _context.STPTestCaseEvidences
                .FirstOrDefaultAsync(e => e.STPTestCaseId == testCaseId && e.EvidenceFileId == evidenceFileId);

            if (existingLink != null)
            {
                return Json(new { success = false, message = "This evidence is already linked to this test case." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            var link = new STPTestCaseEvidence
            {
                STPTestCaseId = testCaseId,
                EvidenceFileId = evidenceFileId,
                LinkType = linkType,
                Notes = notes,
                LinkedBy = username,
                LinkedDate = DateTime.UtcNow
            };

            _context.STPTestCaseEvidences.Add(link);
            testCase.HasEvidence = true;
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Evidence linked successfully." });
        }
        catch (Exception)
        {
            return Json(new { success = false, message = "An error occurred while linking evidence." });
        }
    }

    // POST: STP/UploadAndLinkEvidence - Upload new evidence and link to test case
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadAndLinkEvidence(
        int testCaseId,
        IFormFile file,
        string description,
        string linkType,
        string? category,
        string? tags)
    {
        try
        {
            var testCase = await _context.STPTestCases
                .Include(tc => tc.STP)
                .FirstOrDefaultAsync(tc => tc.Id == testCaseId);

            if (testCase == null)
            {
                return Json(new { success = false, message = "Test case not found." });
            }

            if (file == null || file.Length == 0)
            {
                return Json(new { success = false, message = "No file was uploaded." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            // Upload file using storage service
            var uploadResult = await _storageService.UploadFileAsync(file, description, category, username);

            if (!uploadResult.Success)
            {
                return Json(new { success = false, message = uploadResult.ErrorMessage });
            }

            // Create database record for evidence file
            var evidenceFile = new EvidenceFile
            {
                OriginalFileName = uploadResult.OriginalFileName,
                StoredFileName = uploadResult.StoredFileName,
                FilePath = uploadResult.RelativePath,
                Description = description,
                FileSize = uploadResult.FileSize,
                MimeType = uploadResult.MimeType,
                FileExtension = uploadResult.FileExtension,
                FileHash = uploadResult.FileHash,
                Category = category,
                Tags = tags,
                UploadedBy = username,
                UploadedDate = DateTime.UtcNow,
                ModifiedBy = username,
                ModifiedDate = DateTime.UtcNow
            };

            _context.EvidenceFiles.Add(evidenceFile);
            await _context.SaveChangesAsync();

            // Link to test case
            var link = new STPTestCaseEvidence
            {
                STPTestCaseId = testCaseId,
                EvidenceFileId = evidenceFile.Id,
                LinkType = linkType,
                Notes = $"Uploaded directly for test case {testCase.VulnId}",
                LinkedBy = username,
                LinkedDate = DateTime.UtcNow
            };

            _context.STPTestCaseEvidences.Add(link);
            testCase.HasEvidence = true;
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = "Evidence uploaded and linked successfully.",
                fileId = evidenceFile.Id
            });
        }
        catch (Exception)
        {
            return Json(new { success = false, message = "An error occurred while uploading evidence." });
        }
    }

    // POST: STP/UnlinkEvidence - Unlink evidence from test case
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UnlinkEvidence(int linkId)
    {
        try
        {
            var link = await _context.STPTestCaseEvidences
                .Include(e => e.STPTestCase)
                .FirstOrDefaultAsync(e => e.Id == linkId);

            if (link == null)
            {
                return Json(new { success = false, message = "Evidence link not found." });
            }

            var testCaseId = link.STPTestCaseId;
            _context.STPTestCaseEvidences.Remove(link);
            await _context.SaveChangesAsync();

            // Update HasEvidence flag
            var remainingLinks = await _context.STPTestCaseEvidences
                .AnyAsync(e => e.STPTestCaseId == testCaseId);

            if (!remainingLinks)
            {
                var testCase = await _context.STPTestCases.FindAsync(testCaseId);
                if (testCase != null)
                {
                    testCase.HasEvidence = false;
                    await _context.SaveChangesAsync();
                }
            }

            return Json(new { success = true, message = "Evidence unlinked successfully." });
        }
        catch (Exception)
        {
            return Json(new { success = false, message = "An error occurred while unlinking evidence." });
        }
    }

    // Private helper methods for calendar integration

    /// <summary>
    /// Creates or updates a calendar event for an STP's testing period
    /// </summary>
    private async Task CreateOrUpdateCalendarEventForSTP(SecurityTestPlan stp)
    {
        if (!stp.TestingPeriodStart.HasValue && !stp.TestingPeriodEnd.HasValue)
            return;

        var username = User.Identity?.Name ?? "System";

        // Check if calendar event already exists for this STP
        var existingEvent = await _context.CalendarEvents
            .FirstOrDefaultAsync(e => e.STPId == stp.Id && !e.IsDeleted);

        var eventDate = stp.TestingPeriodStart ?? stp.TestingPeriodEnd!.Value;
        var endDate = stp.TestingPeriodEnd;

        if (existingEvent != null)
        {
            // Update existing event
            existingEvent.Title = $"STP: {stp.STPNumber} - {stp.Title}";
            existingEvent.Description = $"Security Test Plan: {stp.STPNumber}\n{stp.TestObjective}\n\nEnvironment: {stp.TestEnvironment}";
            existingEvent.StartDate = eventDate;
            existingEvent.EndDate = endDate;
            existingEvent.Status = stp.Status switch
            {
                "Done" => "Completed",
                "In Progress" => "In Progress",
                "Blocked" => "Overdue",
                _ => "Scheduled"
            };
            existingEvent.IsCompleted = stp.Status == "Done";
            existingEvent.ModifiedBy = username;
            existingEvent.ModifiedDate = DateTime.UtcNow;
        }
        else
        {
            // Create new event
            var calendarEvent = new CalendarEvent
            {
                Title = $"STP: {stp.STPNumber} - {stp.Title}",
                Description = $"Security Test Plan: {stp.STPNumber}\n{stp.TestObjective}\n\nEnvironment: {stp.TestEnvironment}",
                EventType = CalendarEventType.STPScheduled,
                EventCategory = "STP",
                StartDate = eventDate,
                EndDate = endDate,
                IsAllDay = true,
                Status = "Scheduled",
                Priority = "High", // STPs are typically high priority
                Color = "#10b981", // Green for STPs
                Icon = "clipboard-check",
                STPId = stp.Id,
                SendReminder = true,
                ReminderDaysBefore = 7,
                CreatedBy = username,
                CreatedDate = DateTime.UtcNow,
                ModifiedBy = username,
                ModifiedDate = DateTime.UtcNow
            };

            _context.CalendarEvents.Add(calendarEvent);
        }

        await _context.SaveChangesAsync();
    }
}
