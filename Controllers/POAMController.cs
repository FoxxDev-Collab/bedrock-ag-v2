using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using Compliance_Tracker.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class POAMController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly FileStorageService _storageService;
    private readonly FileValidationService _validationService;
    private readonly ITeamAuthorizationService _teamAuth;

    public POAMController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        FileStorageService storageService,
        FileValidationService validationService,
        ITeamAuthorizationService teamAuth)
    {
        _context = context;
        _userManager = userManager;
        _storageService = storageService;
        _validationService = validationService;
        _teamAuth = teamAuth;
    }

    // GET: POAM - Dashboard view
    public async Task<IActionResult> Index(string? searchTerm, string? status, string? riskLevel, int? siteId)
    {
        var currentUser = await _userManager.GetUserAsync(User);
        var isAdmin = await _teamAuth.IsAdminAsync(currentUser?.Id ?? "");
        var userTeamIds = await _teamAuth.GetUserTeamIdsAsync(currentUser?.Id ?? "");

        var query = _context.POAMs
            .Include(p => p.Site)
            .Include(p => p.Milestones)
            .Include(p => p.AssignedToUser)
            .Include(p => p.AssignedToTeam)
            .AsQueryable();

        // Apply team-based access control for non-admin users
        if (!isAdmin && currentUser != null)
        {
            query = query.Where(p =>
                // User is directly assigned
                p.AssignedToUserId == currentUser.Id ||
                // POAM is assigned to a team the user is a member of
                (p.AssignedToTeamId.HasValue && userTeamIds.Contains(p.AssignedToTeamId.Value)) ||
                // POAM has no team assignment (visible to all authenticated users)
                p.AssignedToTeamId == null);
        }

        // Apply filters
        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(p =>
                p.POAMNumber.Contains(searchTerm) ||
                p.Title.Contains(searchTerm) ||
                p.ControlId.Contains(searchTerm) ||
                (p.AssignedTo != null && p.AssignedTo.Contains(searchTerm)));
        }

        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(p => p.Status == status);
        }

        if (!string.IsNullOrEmpty(riskLevel))
        {
            query = query.Where(p => p.RiskLevel == riskLevel);
        }

        if (siteId.HasValue)
        {
            query = query.Where(p => p.SiteId == siteId.Value);
        }

        var poams = await query
            .OrderByDescending(p => p.CreatedDate)
            .ToListAsync();

        // Calculate statistics
        var totalPOAMs = poams.Count;
        var openPOAMs = poams.Count(p => p.Status == "Open" || p.Status == "In Progress");
        var overduePOAMs = poams.Count(p =>
            (p.Status == "Open" || p.Status == "In Progress") &&
            p.ScheduledCompletionDate.HasValue &&
            p.ScheduledCompletionDate < DateTime.Today);
        var criticalPOAMs = poams.Count(p => p.RiskLevel == "Critical" && (p.Status == "Open" || p.Status == "In Progress"));
        var highPOAMs = poams.Count(p => p.RiskLevel == "High" && (p.Status == "Open" || p.Status == "In Progress"));

        // Get sites for filter
        var sites = await _context.Sites.OrderBy(s => s.Name).ToListAsync();

        ViewData["Sites"] = sites;
        ViewData["SearchTerm"] = searchTerm;
        ViewData["SelectedStatus"] = status;
        ViewData["SelectedRiskLevel"] = riskLevel;
        ViewData["SelectedSiteId"] = siteId;
        ViewData["TotalPOAMs"] = totalPOAMs;
        ViewData["OpenPOAMs"] = openPOAMs;
        ViewData["OverduePOAMs"] = overduePOAMs;
        ViewData["CriticalPOAMs"] = criticalPOAMs;
        ViewData["HighPOAMs"] = highPOAMs;

        return View(poams);
    }

    // GET: POAM/Create - Step 1: Select Site
    public async Task<IActionResult> Create(int? siteId)
    {
        var sites = await _context.Sites.OrderBy(s => s.Name).ToListAsync();
        ViewData["Sites"] = sites;
        ViewData["SelectedSiteId"] = siteId;

        return View();
    }

    // GET: POAM/SelectControls - Step 2: Select NIST Controls for site-wide POAM
    public async Task<IActionResult> SelectControls(int siteId)
    {
        var site = await _context.Sites.FindAsync(siteId);
        if (site == null)
        {
            return NotFound();
        }

        // Get non-compliant controls for this site
        var nonCompliantControls = await _context.ControlStatuses
            .Where(cs => cs.SiteId == siteId && cs.Status == "Non-Compliant")
            .OrderBy(cs => cs.ControlId)
            .ToListAsync();

        // Group by control family from control ID prefix (e.g., AC-2 -> AC)
        var controlsByFamily = nonCompliantControls
            .GroupBy(c => c.ControlId.Contains('-') ? c.ControlId.Split('-')[0] : "Other")
            .OrderBy(g => g.Key)
            .ToList();

        ViewData["SiteId"] = siteId;
        ViewData["SiteName"] = site.Name;
        ViewData["NonCompliantControls"] = nonCompliantControls;
        ViewData["ControlsByFamily"] = controlsByFamily;
        ViewData["TotalControls"] = nonCompliantControls.Count;

        return View();
    }

    // GET: POAM/CreateFromControl - Step 3: Create POAM for selected control
    public async Task<IActionResult> CreateFromControl(int siteId, string controlId)
    {
        var site = await _context.Sites.FindAsync(siteId);
        if (site == null)
        {
            return NotFound();
        }

        var controlStatus = await _context.ControlStatuses
            .FirstOrDefaultAsync(cs => cs.SiteId == siteId && cs.ControlId == controlId);

        var users = await _userManager.Users
            .OrderBy(u => u.Email)
            .Select(u => new UserDto {
                Id = u.Id,
                Email = u.Email ?? string.Empty,
                FullName = (u.FirstName != null && u.LastName != null) ? u.FirstName + " " + u.LastName : u.Email ?? string.Empty
            })
            .ToListAsync();

        // Generate next POAM number
        var year = DateTime.Now.Year;
        var lastPOAM = await _context.POAMs
            .Where(p => p.SiteId == siteId)
            .OrderByDescending(p => p.POAMNumber)
            .FirstOrDefaultAsync();

        var nextNumber = 1;
        if (lastPOAM != null && lastPOAM.POAMNumber.Contains($"{year}"))
        {
            var parts = lastPOAM.POAMNumber.Split('-');
            if (parts.Length == 3 && int.TryParse(parts[2], out var num))
            {
                nextNumber = num + 1;
            }
        }

        ViewData["Sites"] = new List<Site> { site };
        ViewData["Users"] = users;
        ViewData["SelectedSiteId"] = siteId;
        ViewData["ControlId"] = controlId;
        ViewData["ControlStatus"] = controlStatus;
        ViewData["SuggestedPOAMNumber"] = $"POAM-{year}-{nextNumber:D3}";

        return View();
    }

    // POST: POAM/Create
    // Only Admin, ISSM, ISSO can create POAMs (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> Create(POAM poam)
    {
        if (!ModelState.IsValid)
        {
            var sites = await _context.Sites.OrderBy(s => s.Name).ToListAsync();
            var users = await _userManager.Users
                .OrderBy(u => u.Email)
                .Select(u => new UserDto {
                    Id = u.Id,
                    Email = u.Email ?? string.Empty,
                    FullName = (u.FirstName != null && u.LastName != null) ? u.FirstName + " " + u.LastName : u.Email ?? string.Empty
                })
                .ToListAsync();
            ViewData["Sites"] = sites;
            ViewData["Users"] = users;
            ViewData["SelectedSiteId"] = poam.SiteId;
            return View(poam);
        }

        var username = User.Identity?.Name ?? "Unknown";

        // Check if POAM number already exists
        var existing = await _context.POAMs.FirstOrDefaultAsync(p => p.POAMNumber == poam.POAMNumber);
        if (existing != null)
        {
            ModelState.AddModelError("POAMNumber", "This POAM number already exists.");
            var sites = await _context.Sites.OrderBy(s => s.Name).ToListAsync();
            var users = await _userManager.Users
                .OrderBy(u => u.Email)
                .Select(u => new UserDto {
                    Id = u.Id,
                    Email = u.Email ?? string.Empty,
                    FullName = (u.FirstName != null && u.LastName != null) ? u.FirstName + " " + u.LastName : u.Email ?? string.Empty
                })
                .ToListAsync();
            ViewData["Sites"] = sites;
            ViewData["Users"] = users;
            ViewData["SelectedSiteId"] = poam.SiteId;
            return View(poam);
        }

        poam.CreatedBy = username;
        poam.CreatedDate = DateTime.UtcNow;
        poam.ModifiedBy = username;
        poam.ModifiedDate = DateTime.UtcNow;

        _context.POAMs.Add(poam);
        await _context.SaveChangesAsync();

        // Add initial comment
        var comment = new POAMComment
        {
            POAMId = poam.Id,
            CommentText = "POAM created.",
            CommentType = "Status Update",
            CreatedBy = username,
            CreatedDate = DateTime.UtcNow
        };
        _context.POAMComments.Add(comment);
        await _context.SaveChangesAsync();

        // Create calendar event for POAM due date
        await CreateOrUpdateCalendarEventForPOAM(poam);

        TempData["SuccessMessage"] = $"POAM {poam.POAMNumber} created successfully.";
        return RedirectToAction("Details", new { id = poam.Id });
    }

    // GET: POAM/Details/{id}
    public async Task<IActionResult> Details(int id)
    {
        var poam = await _context.POAMs
            .Include(p => p.Site)
            .Include(p => p.Milestones.OrderBy(m => m.ScheduledCompletionDate))
            .Include(p => p.Comments.OrderByDescending(c => c.CreatedDate))
            .Include(p => p.Attachments.OrderByDescending(a => a.UploadedDate))
            .Include(p => p.EvidenceLinks.OrderByDescending(e => e.LinkedDate))
                .ThenInclude(e => e.EvidenceFile)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (poam == null)
        {
            return NotFound();
        }

        // Authorization check
        var currentUser = await _userManager.GetUserAsync(User);
        var isAdmin = await _teamAuth.IsAdminAsync(currentUser?.Id ?? "");
        if (!isAdmin && currentUser != null)
        {
            var userTeamIds = await _teamAuth.GetUserTeamIdsAsync(currentUser.Id);
            var hasAccess = poam.AssignedToUserId == currentUser.Id ||
                           (poam.AssignedToTeamId.HasValue && userTeamIds.Contains(poam.AssignedToTeamId.Value)) ||
                           poam.AssignedToTeamId == null;

            if (!hasAccess)
            {
                TempData["ToastMessage"] = "You are not authorized to view this POAM.";
                TempData["ToastVariant"] = "error";
                return RedirectToAction(nameof(Index));
            }
        }

        // Auto-delay milestones that are past due and not completed
        var today = DateTime.Today;
        var anyDelayed = false;
        foreach (var milestone in poam.Milestones)
        {
            if (milestone.ScheduledCompletionDate.HasValue &&
                milestone.ScheduledCompletionDate < today &&
                milestone.Status != "Done")
            {
                milestone.Status = "Blocked";
                milestone.ModifiedDate = DateTime.UtcNow;
                milestone.ModifiedBy = User.Identity?.Name ?? "System";
                anyDelayed = true;
            }
        }

        if (anyDelayed)
        {
            await _context.SaveChangesAsync();
            TempData["InfoMessage"] = "One or more overdue milestones were automatically set to Blocked status.";
        }

        // Calculate milestone statistics
        var totalMilestones = poam.Milestones.Count;
        var completedMilestones = poam.Milestones.Count(m => m.Status == "Done");
        var delayedMilestones = poam.Milestones.Count(m => m.Status == "Blocked");

        ViewData["TotalMilestones"] = totalMilestones;
        ViewData["CompletedMilestones"] = completedMilestones;
        ViewData["DelayedMilestones"] = delayedMilestones;

        // Populate users and teams for milestone assignment dropdowns
        var users = await _userManager.Users
            .Where(u => u.IsActive)
            .OrderBy(u => u.LastName)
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

        return View(poam);
    }

    // GET: POAM/Edit/{id}
    public async Task<IActionResult> Edit(int id)
    {
        var poam = await _context.POAMs
            .Include(p => p.Site)
            .Include(p => p.AssignedToUser)
            .Include(p => p.AssignedToTeam)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (poam == null)
        {
            return NotFound();
        }

        // Authorization check - only admin, assignee, or team members can edit
        var currentUser = await _userManager.GetUserAsync(User);
        var isAdmin = await _teamAuth.IsAdminAsync(currentUser?.Id ?? "");
        if (!isAdmin && currentUser != null)
        {
            var userTeamIds = await _teamAuth.GetUserTeamIdsAsync(currentUser.Id);
            var hasAccess = poam.AssignedToUserId == currentUser.Id ||
                           (poam.AssignedToTeamId.HasValue && userTeamIds.Contains(poam.AssignedToTeamId.Value));

            if (!hasAccess)
            {
                TempData["ToastMessage"] = "You are not authorized to edit this POAM.";
                TempData["ToastVariant"] = "error";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        var sites = await _context.Sites.OrderBy(s => s.Name).ToListAsync();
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

        ViewData["Sites"] = sites;
        ViewData["Users"] = users;
        ViewBag.Teams = teams;

        return View(poam);
    }

    // POST: POAM/Edit/{id}
    // Only Admin, ISSM, ISSO can edit POAMs (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> Edit(int id, POAM updatedPoam)
    {
        if (id != updatedPoam.Id)
        {
            return NotFound();
        }

        var poam = await _context.POAMs.FirstOrDefaultAsync(p => p.Id == id);
        if (poam == null)
        {
            return NotFound();
        }

        // Authorization check - only admin, assignee, or team members can edit
        var currentUser = await _userManager.GetUserAsync(User);
        var isAdmin = await _teamAuth.IsAdminAsync(currentUser?.Id ?? "");
        if (!isAdmin && currentUser != null)
        {
            var userTeamIds = await _teamAuth.GetUserTeamIdsAsync(currentUser.Id);
            var hasAccess = poam.AssignedToUserId == currentUser.Id ||
                           (poam.AssignedToTeamId.HasValue && userTeamIds.Contains(poam.AssignedToTeamId.Value));

            if (!hasAccess)
            {
                TempData["ToastMessage"] = "You are not authorized to edit this POAM.";
                TempData["ToastVariant"] = "error";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        var username = User.Identity?.Name ?? "Unknown";

        // Track status change
        var statusChanged = poam.Status != updatedPoam.Status;
        var oldStatus = poam.Status;

        // Update fields
        poam.Title = updatedPoam.Title;
        poam.ControlId = updatedPoam.ControlId;
        poam.CCIReferences = updatedPoam.CCIReferences;
        poam.VulnerabilityIds = updatedPoam.VulnerabilityIds;
        poam.WeaknessDescription = updatedPoam.WeaknessDescription;
        poam.WeaknessSource = updatedPoam.WeaknessSource;
        poam.RiskLevel = updatedPoam.RiskLevel;
        poam.Likelihood = updatedPoam.Likelihood;
        poam.Impact = updatedPoam.Impact;
        poam.RiskAssessment = updatedPoam.RiskAssessment;
        poam.AffectsConfidentiality = updatedPoam.AffectsConfidentiality;
        poam.AffectsIntegrity = updatedPoam.AffectsIntegrity;
        poam.AffectsAvailability = updatedPoam.AffectsAvailability;
        poam.MitigationStrategy = updatedPoam.MitigationStrategy;
        poam.MitigationType = updatedPoam.MitigationType;
        poam.TemporaryMitigations = updatedPoam.TemporaryMitigations;
        poam.ResourcesRequired = updatedPoam.ResourcesRequired;
        poam.ScheduledStartDate = updatedPoam.ScheduledStartDate;
        poam.ScheduledCompletionDate = updatedPoam.ScheduledCompletionDate;
        poam.ActualStartDate = updatedPoam.ActualStartDate;
        poam.ActualCompletionDate = updatedPoam.ActualCompletionDate;
        poam.Status = updatedPoam.Status;
        // PercentComplete is now auto-calculated from milestones, so no manual assignment
        poam.StatusComments = updatedPoam.StatusComments;

        // Handle FK-based assignments
        poam.AssignedToUserId = updatedPoam.AssignedToUserId;
        poam.AssignedToTeamId = updatedPoam.AssignedToTeamId;

        // Auto-populate denormalized AssignedTo text field for backward compatibility
        if (!string.IsNullOrEmpty(updatedPoam.AssignedToUserId))
        {
            var assignedUser = await _userManager.FindByIdAsync(updatedPoam.AssignedToUserId);
            if (assignedUser != null)
            {
                poam.AssignedTo = $"{assignedUser.FirstName} {assignedUser.LastName}".Trim();
                if (string.IsNullOrEmpty(poam.AssignedTo))
                {
                    poam.AssignedTo = assignedUser.Email;
                }
            }
        }
        else
        {
            poam.AssignedTo = null;
        }

        poam.EstimatedCost = updatedPoam.EstimatedCost;
        poam.ActualCost = updatedPoam.ActualCost;
        poam.CostJustification = updatedPoam.CostJustification;
        poam.Dependencies = updatedPoam.Dependencies;
        poam.Blockers = updatedPoam.Blockers;
        poam.RelatedPOAMs = updatedPoam.RelatedPOAMs;
        poam.EvidenceOfCompletion = updatedPoam.EvidenceOfCompletion;
        poam.CompletionNotes = updatedPoam.CompletionNotes;
        poam.TestPlan = updatedPoam.TestPlan;
        poam.TestResults = updatedPoam.TestResults;
        poam.TestDate = updatedPoam.TestDate;
        poam.TestedBy = updatedPoam.TestedBy;
        poam.ATOPackageVersion = updatedPoam.ATOPackageVersion;

        poam.ModifiedBy = username;
        poam.ModifiedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Update calendar event for POAM due date
        await CreateOrUpdateCalendarEventForPOAM(poam);

        // Add comment for status change
        if (statusChanged)
        {
            var comment = new POAMComment
            {
                POAMId = poam.Id,
                CommentText = $"Status changed from '{oldStatus}' to '{poam.Status}'.",
                CommentType = "Status Update",
                CreatedBy = username,
                CreatedDate = DateTime.UtcNow
            };
            _context.POAMComments.Add(comment);
            await _context.SaveChangesAsync();
        }

        TempData["SuccessMessage"] = "POAM updated successfully.";
        return RedirectToAction("Details", new { id });
    }

    // POST: POAM/AddComment
    // Only Admin, ISSM, ISSO can add comments (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> AddComment(int poamId, string commentText, string commentType)
    {
        var username = User.Identity?.Name ?? "Unknown";

        var comment = new POAMComment
        {
            POAMId = poamId,
            CommentText = commentText,
            CommentType = commentType,
            CreatedBy = username,
            CreatedDate = DateTime.UtcNow
        };

        _context.POAMComments.Add(comment);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Comment added successfully.";
        return RedirectToAction("Details", new { id = poamId });
    }

    // POST: POAM/AddMilestone
    // Only Admin, ISSM, ISSO can add milestones (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> AddMilestone(int poamId, Milestone milestone)
    {
        var username = User.Identity?.Name ?? "Unknown";

        // Auto-adjust milestone due date to match POAM due date if it exceeds
        var poam = await _context.POAMs.FirstOrDefaultAsync(p => p.Id == poamId);
        if (poam == null)
        {
            return NotFound();
        }

        if (poam.ScheduledCompletionDate.HasValue &&
            milestone.ScheduledCompletionDate.HasValue &&
            milestone.ScheduledCompletionDate.Value > poam.ScheduledCompletionDate.Value)
        {
            var originalDate = milestone.ScheduledCompletionDate.Value;
            milestone.ScheduledCompletionDate = poam.ScheduledCompletionDate;
            TempData["WarningMessage"] = $"Milestone due date was automatically adjusted from {originalDate:yyyy-MM-dd} to {poam.ScheduledCompletionDate.Value:yyyy-MM-dd} to match POAM due date.";
        }

        milestone.POAMId = poamId;
        milestone.CreatedBy = username;
        milestone.CreatedDate = DateTime.UtcNow;
        milestone.ModifiedBy = username;
        milestone.ModifiedDate = DateTime.UtcNow;

        _context.Milestones.Add(milestone);
        await _context.SaveChangesAsync();

        // Create calendar event for milestone
        await CreateOrUpdateCalendarEventForMilestone(milestone);

        TempData["SuccessMessage"] = "Milestone added successfully.";
        return RedirectToAction("Details", new { id = poamId });
    }

    // POST: POAM/UpdateMilestone
    // Only Admin, ISSM, ISSO can update milestones (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> UpdateMilestone(int id, Milestone updatedMilestone)
    {
        var milestone = await _context.Milestones
            .Include(m => m.POAM)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (milestone == null)
        {
            return NotFound();
        }

        // Auto-adjust milestone due date to match POAM due date if it exceeds
        if (milestone.POAM?.ScheduledCompletionDate.HasValue == true &&
            updatedMilestone.ScheduledCompletionDate.HasValue &&
            updatedMilestone.ScheduledCompletionDate.Value > milestone.POAM.ScheduledCompletionDate.Value)
        {
            var originalDate = updatedMilestone.ScheduledCompletionDate.Value;
            updatedMilestone.ScheduledCompletionDate = milestone.POAM.ScheduledCompletionDate;
            TempData["WarningMessage"] = $"Milestone due date was automatically adjusted from {originalDate:yyyy-MM-dd} to {milestone.POAM.ScheduledCompletionDate.Value:yyyy-MM-dd} to match POAM due date.";
        }

        var username = User.Identity?.Name ?? "Unknown";

        milestone.Title = updatedMilestone.Title;
        milestone.Description = updatedMilestone.Description;
        milestone.Status = updatedMilestone.Status;
        milestone.Priority = updatedMilestone.Priority;
        milestone.ScheduledStartDate = updatedMilestone.ScheduledStartDate;
        milestone.ScheduledCompletionDate = updatedMilestone.ScheduledCompletionDate;
        milestone.ActualStartDate = updatedMilestone.ActualStartDate;
        milestone.ActualCompletionDate = updatedMilestone.ActualCompletionDate;

        // Handle FK-based assignments
        milestone.AssignedToUserId = updatedMilestone.AssignedToUserId;
        milestone.AssignedToTeamId = updatedMilestone.AssignedToTeamId;

        // Auto-populate denormalized text fields for backward compatibility
        if (!string.IsNullOrEmpty(updatedMilestone.AssignedToUserId))
        {
            var assignedUser = await _userManager.FindByIdAsync(updatedMilestone.AssignedToUserId);
            if (assignedUser != null)
            {
                milestone.AssignedTo = $"{assignedUser.FirstName} {assignedUser.LastName}".Trim();
                if (string.IsNullOrEmpty(milestone.AssignedTo))
                {
                    milestone.AssignedTo = assignedUser.Email;
                }
            }
        }
        else
        {
            milestone.AssignedTo = null;
        }

        if (updatedMilestone.AssignedToTeamId.HasValue)
        {
            var assignedTeam = await _context.Teams.FindAsync(updatedMilestone.AssignedToTeamId.Value);
            if (assignedTeam != null)
            {
                milestone.Team = assignedTeam.Name;
            }
        }
        else
        {
            milestone.Team = null;
        }

        // PercentComplete removed - milestones don't track individual progress
        milestone.CompletionNotes = updatedMilestone.CompletionNotes;

        // Auto-delay milestones that are past due and not completed
        if (milestone.ScheduledCompletionDate.HasValue &&
            milestone.ScheduledCompletionDate < DateTime.Today &&
            milestone.Status != "Done")
        {
            milestone.Status = "Blocked";
            TempData["InfoMessage"] = "Milestone status was automatically set to Blocked because it is past due.";
        }
        milestone.ModifiedBy = username;
        milestone.ModifiedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Update calendar event for milestone
        await CreateOrUpdateCalendarEventForMilestone(milestone);

        TempData["SuccessMessage"] = "Milestone updated successfully.";
        return RedirectToAction("Details", new { id = milestone.POAMId });
    }

    // POST: POAM/DeleteMilestone
    // Only Admin, ISSM, ISSO can delete milestones (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> DeleteMilestone(int id)
    {
        var milestone = await _context.Milestones
            .Include(m => m.POAM)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (milestone == null)
        {
            return NotFound();
        }

        // Authorization check
        var currentUser = await _userManager.GetUserAsync(User);
        var isAdmin = await _teamAuth.IsAdminAsync(currentUser?.Id ?? "");
        if (!isAdmin && currentUser != null && milestone.POAM != null)
        {
            var userTeamIds = await _teamAuth.GetUserTeamIdsAsync(currentUser.Id);
            var hasAccess = milestone.POAM.AssignedToUserId == currentUser.Id ||
                           (milestone.POAM.AssignedToTeamId.HasValue && userTeamIds.Contains(milestone.POAM.AssignedToTeamId.Value));

            if (!hasAccess)
            {
                TempData["ToastMessage"] = "You are not authorized to delete this milestone.";
                TempData["ToastVariant"] = "error";
                return RedirectToAction(nameof(Details), new { id = milestone.POAMId });
            }
        }

        var poamId = milestone.POAMId;
        _context.Milestones.Remove(milestone);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Milestone deleted successfully.";
        return RedirectToAction("Details", new { id = poamId });
    }

    // POST: POAM/Delete/{id}
    // Only admins can delete POAMs
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var poam = await _context.POAMs.FirstOrDefaultAsync(p => p.Id == id);
        if (poam == null)
        {
            return NotFound();
        }

        _context.POAMs.Remove(poam);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "POAM deleted successfully.";
        return RedirectToAction("Index");
    }

    // POST: POAM/LinkEvidence - Link existing evidence to POAM
    // Only Admin, ISSM, ISSO can link evidence (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> LinkEvidence(int poamId, int evidenceFileId, string linkType, string? notes)
    {
        try
        {
            var poam = await _context.POAMs.FindAsync(poamId);
            if (poam == null)
            {
                return Json(new { success = false, message = "POAM not found." });
            }

            var evidenceFile = await _context.EvidenceFiles.FindAsync(evidenceFileId);
            if (evidenceFile == null || evidenceFile.IsDeleted)
            {
                return Json(new { success = false, message = "Evidence file not found." });
            }

            // Check if already linked
            var existingLink = await _context.POAMEvidences
                .FirstOrDefaultAsync(e => e.POAMId == poamId && e.EvidenceFileId == evidenceFileId);

            if (existingLink != null)
            {
                return Json(new { success = false, message = "This evidence is already linked to this POAM." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            var link = new POAMEvidence
            {
                POAMId = poamId,
                EvidenceFileId = evidenceFileId,
                LinkType = linkType,
                Notes = notes,
                LinkedBy = username,
                LinkedDate = DateTime.UtcNow
            };

            _context.POAMEvidences.Add(link);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Evidence linked successfully." });
        }
        catch (Exception)
        {
            return Json(new { success = false, message = "An error occurred while linking evidence." });
        }
    }

    // POST: POAM/UploadAndLinkEvidence - Upload new evidence and link to POAM
    // Only Admin, ISSM, ISSO can upload evidence (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> UploadAndLinkEvidence(
        int poamId,
        IFormFile file,
        string description,
        string linkType,
        string? category,
        string? tags)
    {
        try
        {
            var poam = await _context.POAMs.FindAsync(poamId);
            if (poam == null)
            {
                return Json(new { success = false, message = "POAM not found." });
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

            // Link to POAM
            var link = new POAMEvidence
            {
                POAMId = poamId,
                EvidenceFileId = evidenceFile.Id,
                LinkType = linkType,
                Notes = $"Uploaded directly for POAM {poam.POAMNumber}",
                LinkedBy = username,
                LinkedDate = DateTime.UtcNow
            };

            _context.POAMEvidences.Add(link);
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

    // POST: POAM/UnlinkEvidence - Unlink evidence from POAM
    // Only Admin, ISSM, ISSO can unlink evidence (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> UnlinkEvidence(int linkId)
    {
        try
        {
            var link = await _context.POAMEvidences.FindAsync(linkId);
            if (link == null)
            {
                return Json(new { success = false, message = "Evidence link not found." });
            }

            _context.POAMEvidences.Remove(link);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Evidence unlinked successfully." });
        }
        catch (Exception)
        {
            return Json(new { success = false, message = "An error occurred while unlinking evidence." });
        }
    }

    // Private helper methods for calendar integration

    /// <summary>
    /// Creates or updates a calendar event for a POAM's scheduled completion date
    /// </summary>
    private async Task CreateOrUpdateCalendarEventForPOAM(POAM poam)
    {
        if (!poam.ScheduledCompletionDate.HasValue)
            return;

        var username = User.Identity?.Name ?? "System";

        // Check if calendar event already exists for this POAM
        var existingEvent = await _context.CalendarEvents
            .FirstOrDefaultAsync(e => e.POAMId == poam.Id && !e.IsDeleted);

        if (existingEvent != null)
        {
            // Update existing event
            existingEvent.Title = $"POAM Due: {poam.POAMNumber} - {poam.Title}";
            existingEvent.Description = $"POAM: {poam.POAMNumber}\n{poam.WeaknessDescription}\n\nControl: {poam.ControlId}\nRisk: {poam.RiskLevel}";
            existingEvent.StartDate = poam.ScheduledCompletionDate.Value;
            existingEvent.Priority = poam.RiskLevel switch
            {
                "Critical" => "Critical",
                "High" => "High",
                "Medium" => "Medium",
                "Low" => "Low",
                _ => "Medium"
            };
            existingEvent.Color = poam.RiskLevel switch
            {
                "Critical" => "#dc2626",
                "High" => "#ea580c",
                "Medium" => "#f59e0b",
                "Low" => "#3b82f6",
                _ => "#3b82f6"
            };
            existingEvent.AssignedTo = poam.AssignedTo;
            existingEvent.Status = poam.Status == "Done" ? "Completed" : "Scheduled";
            existingEvent.IsCompleted = poam.Status == "Done";
            existingEvent.ModifiedBy = username;
            existingEvent.ModifiedDate = DateTime.UtcNow;
        }
        else
        {
            // Create new event
            var calendarEvent = new CalendarEvent
            {
                Title = $"POAM Due: {poam.POAMNumber} - {poam.Title}",
                Description = $"POAM: {poam.POAMNumber}\n{poam.WeaknessDescription}\n\nControl: {poam.ControlId}\nRisk: {poam.RiskLevel}",
                EventType = CalendarEventType.POAMDueDate,
                EventCategory = "POA&M",
                StartDate = poam.ScheduledCompletionDate.Value,
                IsAllDay = true,
                Status = "Scheduled",
                Priority = poam.RiskLevel switch
                {
                    "Critical" => "Critical",
                    "High" => "High",
                    "Medium" => "Medium",
                    "Low" => "Low",
                    _ => "Medium"
                },
                Color = poam.RiskLevel switch
                {
                    "Critical" => "#dc2626", // Red
                    "High" => "#ea580c",     // Orange
                    "Medium" => "#f59e0b",   // Amber
                    "Low" => "#3b82f6",      // Blue
                    _ => "#3b82f6"
                },
                Icon = "alert-circle",
                POAMId = poam.Id,
                AssignedTo = poam.AssignedTo,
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

    /// <summary>
    /// Creates or updates a calendar event for a milestone's scheduled completion date
    /// </summary>
    private async Task CreateOrUpdateCalendarEventForMilestone(Milestone milestone)
    {
        if (!milestone.ScheduledCompletionDate.HasValue || !milestone.POAMId.HasValue)
            return;

        var username = User.Identity?.Name ?? "System";

        // Get the parent POAM for context
        var poam = await _context.POAMs.FindAsync(milestone.POAMId.Value);
        if (poam == null)
            return;

        // Check if calendar event already exists (we'll use a marker in description)
        // Since Milestone doesn't have a direct FK to CalendarEvent, we match by description pattern
        var existingEvent = await _context.CalendarEvents
            .FirstOrDefaultAsync(e => e.POAMId == poam.Id &&
                                     e.EventType == CalendarEventType.POAMMilestone &&
                                     e.Title.Contains(milestone.Title) &&
                                     !e.IsDeleted);

        if (existingEvent != null)
        {
            // Update existing event
            existingEvent.Title = $"Milestone: {milestone.Title}";
            existingEvent.Description = $"POAM: {poam.POAMNumber}\nMilestone: {milestone.Title}\n{milestone.Description}";
            existingEvent.StartDate = milestone.ScheduledCompletionDate.Value;
            existingEvent.Priority = milestone.Priority switch
            {
                1 => "Critical",
                2 => "High",
                3 => "Medium",
                4 => "Low",
                _ => "Medium"
            };
            existingEvent.AssignedTo = milestone.AssignedTo;
            existingEvent.Status = milestone.Status == "Done" ? "Completed" : "Scheduled";
            existingEvent.IsCompleted = milestone.Status == "Done";
            existingEvent.ModifiedBy = username;
            existingEvent.ModifiedDate = DateTime.UtcNow;
        }
        else
        {
            // Create new event
            var calendarEvent = new CalendarEvent
            {
                Title = $"Milestone: {milestone.Title}",
                Description = $"POAM: {poam.POAMNumber}\nMilestone: {milestone.Title}\n{milestone.Description}",
                EventType = CalendarEventType.POAMMilestone,
                EventCategory = "POA&M",
                StartDate = milestone.ScheduledCompletionDate.Value,
                IsAllDay = true,
                Status = "Scheduled",
                Priority = milestone.Priority switch
                {
                    1 => "Critical",
                    2 => "High",
                    3 => "Medium",
                    4 => "Low",
                    _ => "Medium"
                },
                Color = "#8b5cf6", // Purple for milestones
                Icon = "flag",
                POAMId = poam.Id,
                AssignedTo = milestone.AssignedTo,
                SendReminder = true,
                ReminderDaysBefore = 3,
                CreatedBy = username,
                CreatedDate = DateTime.UtcNow,
                ModifiedBy = username,
                ModifiedDate = DateTime.UtcNow
            };

            _context.CalendarEvents.Add(calendarEvent);
        }

        await _context.SaveChangesAsync();
    }

    // ========================================
    // Vulnerability Linking Methods
    // ========================================

    /// <summary>
    /// Link a vulnerability (VulnId) to a POAM
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> LinkVulnerability(int poamId, string vulnId, string? ruleId, string? benchmarkId)
    {
        try
        {
            var poam = await _context.POAMs.FindAsync(poamId);
            if (poam == null)
            {
                return Json(new { success = false, message = "POAM not found." });
            }

            if (string.IsNullOrWhiteSpace(vulnId))
            {
                return Json(new { success = false, message = "Vulnerability ID is required." });
            }

            vulnId = vulnId.Trim();

            // Check if already linked
            var existingLink = await _context.POAMVulnerabilities
                .FirstOrDefaultAsync(pv => pv.POAMId == poamId && pv.VulnId == vulnId);

            if (existingLink != null)
            {
                return Json(new { success = false, message = "This vulnerability is already linked to this POAM." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            var link = new POAMVulnerability
            {
                POAMId = poamId,
                VulnId = vulnId,
                RuleId = ruleId?.Trim(),
                BenchmarkId = benchmarkId?.Trim(),
                LinkedBy = username,
                LinkedDate = DateTime.UtcNow
            };

            _context.POAMVulnerabilities.Add(link);

            // Sync the comma-separated VulnerabilityIds field for backward compatibility
            await SyncVulnerabilityIdsField(poam);

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Vulnerability linked successfully.", linkId = link.Id });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = $"An error occurred while linking vulnerability: {ex.Message}" });
        }
    }

    /// <summary>
    /// Unlink a vulnerability from a POAM by link ID
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> UnlinkVulnerability(int linkId)
    {
        try
        {
            var link = await _context.POAMVulnerabilities
                .Include(pv => pv.POAM)
                .FirstOrDefaultAsync(pv => pv.Id == linkId);

            if (link == null)
            {
                return Json(new { success = false, message = "Vulnerability link not found." });
            }

            var poam = link.POAM;
            _context.POAMVulnerabilities.Remove(link);

            // Sync the comma-separated VulnerabilityIds field for backward compatibility
            if (poam != null)
            {
                await SyncVulnerabilityIdsField(poam);
            }

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Vulnerability unlinked successfully." });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = $"An error occurred while unlinking vulnerability: {ex.Message}" });
        }
    }

    /// <summary>
    /// Unlink a vulnerability from a POAM by VulnId
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> UnlinkVulnerabilityByVulnId(int poamId, string vulnId)
    {
        try
        {
            var link = await _context.POAMVulnerabilities
                .Include(pv => pv.POAM)
                .FirstOrDefaultAsync(pv => pv.POAMId == poamId && pv.VulnId == vulnId);

            if (link == null)
            {
                return Json(new { success = false, message = "Vulnerability link not found." });
            }

            var poam = link.POAM;
            _context.POAMVulnerabilities.Remove(link);

            // Sync the comma-separated VulnerabilityIds field for backward compatibility
            if (poam != null)
            {
                await SyncVulnerabilityIdsField(poam);
            }

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Vulnerability unlinked successfully." });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = $"An error occurred while unlinking vulnerability: {ex.Message}" });
        }
    }

    /// <summary>
    /// Get linked vulnerabilities for a POAM (for AJAX)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetLinkedVulnerabilities(int poamId)
    {
        try
        {
            var linkedVulns = await _context.POAMVulnerabilities
                .Where(pv => pv.POAMId == poamId)
                .OrderBy(pv => pv.VulnId)
                .Select(pv => new
                {
                    pv.Id,
                    pv.VulnId,
                    pv.RuleId,
                    pv.BenchmarkId,
                    pv.LinkedDate,
                    pv.LinkedBy
                })
                .ToListAsync();

            return Json(new { success = true, vulnerabilities = linkedVulns });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = $"An error occurred: {ex.Message}" });
        }
    }

    /// <summary>
    /// Bulk link vulnerabilities from a comma-separated string
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> BulkLinkVulnerabilities(int poamId, string vulnIds)
    {
        try
        {
            var poam = await _context.POAMs.FindAsync(poamId);
            if (poam == null)
            {
                return Json(new { success = false, message = "POAM not found." });
            }

            if (string.IsNullOrWhiteSpace(vulnIds))
            {
                return Json(new { success = false, message = "No vulnerability IDs provided." });
            }

            var username = User.Identity?.Name ?? "Unknown";
            var vulnIdList = vulnIds.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(v => v.Trim())
                .Where(v => !string.IsNullOrEmpty(v))
                .Distinct()
                .ToList();

            var existingLinks = await _context.POAMVulnerabilities
                .Where(pv => pv.POAMId == poamId)
                .Select(pv => pv.VulnId)
                .ToListAsync();

            var newLinks = new List<POAMVulnerability>();
            var skippedCount = 0;

            foreach (var vulnId in vulnIdList)
            {
                if (existingLinks.Contains(vulnId))
                {
                    skippedCount++;
                    continue;
                }

                newLinks.Add(new POAMVulnerability
                {
                    POAMId = poamId,
                    VulnId = vulnId,
                    LinkedBy = username,
                    LinkedDate = DateTime.UtcNow
                });
            }

            if (newLinks.Any())
            {
                _context.POAMVulnerabilities.AddRange(newLinks);

                // Sync the comma-separated VulnerabilityIds field for backward compatibility
                await SyncVulnerabilityIdsField(poam);

                await _context.SaveChangesAsync();
            }

            return Json(new
            {
                success = true,
                message = $"Linked {newLinks.Count} vulnerabilities. {(skippedCount > 0 ? $"Skipped {skippedCount} already linked." : "")}",
                linked = newLinks.Count,
                skipped = skippedCount
            });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = $"An error occurred: {ex.Message}" });
        }
    }

    /// <summary>
    /// Sync the comma-separated VulnerabilityIds field with the normalized POAMVulnerabilities table.
    /// Call this after any link/unlink operation to keep backward compatibility.
    /// </summary>
    private async Task SyncVulnerabilityIdsField(POAM poam)
    {
        var linkedVulnIds = await _context.POAMVulnerabilities
            .Where(pv => pv.POAMId == poam.Id)
            .OrderBy(pv => pv.VulnId)
            .Select(pv => pv.VulnId)
            .ToListAsync();

        poam.VulnerabilityIds = linkedVulnIds.Any() ? string.Join(",", linkedVulnIds) : null;
        poam.ModifiedDate = DateTime.UtcNow;
        poam.ModifiedBy = User.Identity?.Name ?? "System";
    }
}
