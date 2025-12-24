using System.Diagnostics;
using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IBannerService _bannerService;

        public HomeController(
            ILogger<HomeController> logger,
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            IBannerService bannerService)
        {
            _logger = logger;
            _userManager = userManager;
            _context = context;
            _bannerService = bannerService;
        }

        public async Task<IActionResult> Index()
        {
            // Get classification level for splash page (unauthenticated users)
            if (User.Identity?.IsAuthenticated != true)
            {
                try
                {
                    var classificationLevel = await _bannerService.GetClassificationLevelAsync();
                    ViewData["ClassificationLevel"] = classificationLevel;
                }
                catch
                {
                    // Default to CUI if service fails (e.g., during initial setup before migrations)
                    ViewData["ClassificationLevel"] = DataClassificationLevel.CUI;
                }
            }

            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    ViewData["FirstName"] = user.FirstName;
                    ViewData["LastName"] = user.LastName;
                    ViewData["UserName"] = user.UserName;
                }

                // Calculate dashboard statistics
                var totalUsers = await _userManager.Users.CountAsync();
                var totalSites = await _context.Sites.CountAsync();
                var totalAssets = await _context.Assets.CountAsync();

                // Calculate compliance rate from asset findings
                var allFindings = await _context.AssetFindings.ToListAsync();
                var applicableFindings = allFindings.Where(f => f.Result != "notapplicable").ToList();
                var passedFindings = applicableFindings.Count(f => f.Result == "pass");
                var complianceRate = applicableFindings.Count > 0
                    ? Math.Round((double)passedFindings / applicableFindings.Count * 100, 1)
                    : 0;

                // Calculate open POAMs (control implementations)
                var openPoams = await _context.ControlImplementations
                    .Where(p => p.HasPOAM && p.ImplementationStatus != "Implemented")
                    .CountAsync();

                // Calculate completed this month
                var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
                var completedThisMonth = await _context.ControlImplementations
                    .Where(p => p.ImplementationStatus == "Implemented" &&
                                p.ModifiedDate >= startOfMonth)
                    .CountAsync();

                // Get recent activity (last 10 control implementations updated)
                var recentActivity = await _context.ControlImplementations
                    .Include(ci => ci.Site)
                    .OrderByDescending(p => p.ModifiedDate)
                    .Take(10)
                    .ToListAsync();

                // Calculate STIG compliance by severity (for progress bars)
                var stigFindings = await _context.AssetFindings
                    .Where(f => !string.IsNullOrEmpty(f.Severity))
                    .ToListAsync();

                var highSeverity = stigFindings.Where(f => f.Severity == "high").ToList();
                var highApplicable = highSeverity.Count(f => f.Result != "notapplicable");
                var highPassed = highSeverity.Count(f => f.Result == "pass");
                var highCompliance = highApplicable > 0 ? Math.Round((double)highPassed / highApplicable * 100, 1) : 0;

                var mediumSeverity = stigFindings.Where(f => f.Severity == "medium").ToList();
                var mediumApplicable = mediumSeverity.Count(f => f.Result != "notapplicable");
                var mediumPassed = mediumSeverity.Count(f => f.Result == "pass");
                var mediumCompliance = mediumApplicable > 0 ? Math.Round((double)mediumPassed / mediumApplicable * 100, 1) : 0;

                var lowSeverity = stigFindings.Where(f => f.Severity == "low").ToList();
                var lowApplicable = lowSeverity.Count(f => f.Result != "notapplicable");
                var lowPassed = lowSeverity.Count(f => f.Result == "pass");
                var lowCompliance = lowApplicable > 0 ? Math.Round((double)lowPassed / lowApplicable * 100, 1) : 0;

                ViewData["TotalUsers"] = totalUsers;
                ViewData["TotalSites"] = totalSites;
                ViewData["TotalAssets"] = totalAssets;
                ViewData["ComplianceRate"] = complianceRate;
                ViewData["OpenPoams"] = openPoams;
                ViewData["CompletedThisMonth"] = completedThisMonth;
                ViewData["RecentActivity"] = recentActivity;
                ViewData["HighSeverityCompliance"] = highCompliance;
                ViewData["MediumSeverityCompliance"] = mediumCompliance;
                ViewData["LowSeverityCompliance"] = lowCompliance;
            }
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
