using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class MilestonesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public MilestonesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: Milestones
    public async Task<IActionResult> Index(string? searchTerm, string? status, int? siteId)
    {
        var query = _context.Milestones
            .Include(m => m.ControlImplementation)
            .ThenInclude(ci => ci!.Site)
            .Include(m => m.AssignedToUser)
            .Include(m => m.AssignedToTeam)
            .AsQueryable();

        // Apply filters
        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(m =>
                m.Title.Contains(searchTerm) ||
                m.Description!.Contains(searchTerm) ||
                m.AssignedTo!.Contains(searchTerm));
        }

        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(m => m.Status == status);
        }

        if (siteId.HasValue)
        {
            query = query.Where(m => m.ControlImplementation!.SiteId == siteId.Value);
        }

        var milestones = await query
            .OrderBy(m => m.ScheduledCompletionDate)
            .ThenBy(m => m.Priority)
            .ToListAsync();

        // Get sites for filter
        var sites = await _context.Sites.OrderBy(s => s.Name).ToListAsync();

        // Calculate statistics
        var totalMilestones = milestones.Count;
        var completedMilestones = milestones.Count(m => m.Status == "Completed");
        var overdueMilestones = milestones.Count(m =>
            m.Status != "Completed" &&
            m.Status != "Cancelled" &&
            m.ScheduledCompletionDate.HasValue &&
            m.ScheduledCompletionDate < DateTime.Today);

        ViewData["Sites"] = sites;
        ViewData["SearchTerm"] = searchTerm;
        ViewData["SelectedStatus"] = status;
        ViewData["SelectedSiteId"] = siteId;
        ViewData["TotalMilestones"] = totalMilestones;
        ViewData["CompletedMilestones"] = completedMilestones;
        ViewData["OverdueMilestones"] = overdueMilestones;

        return View(milestones);
    }

    // GET: Milestones/Create
    public async Task<IActionResult> Create(int? controlImplementationId)
    {
        if (controlImplementationId.HasValue)
        {
            var implementation = await _context.ControlImplementations
                .Include(ci => ci.Site)
                .FirstOrDefaultAsync(ci => ci.Id == controlImplementationId.Value);

            if (implementation == null)
            {
                return NotFound();
            }

            ViewData["ControlImplementation"] = implementation;
        }

        var implementations = await _context.ControlImplementations
            .Include(ci => ci.Site)
            .OrderBy(ci => ci.Site!.Name)
            .ThenBy(ci => ci.ControlId)
            .ToListAsync();

        ViewData["ControlImplementations"] = implementations;

        return View(new Milestone { ControlImplementationId = controlImplementationId ?? 0 });
    }

    // POST: Milestones/Create
    [HttpPost]
    public async Task<IActionResult> Create(Milestone milestone)
    {
        // Auto-adjust milestone due date to match POAM due date if it exceeds (if milestone belongs to a POAM)
        if (milestone.POAMId.HasValue)
        {
            var poam = await _context.POAMs.FindAsync(milestone.POAMId.Value);
            if (poam != null &&
                poam.ScheduledCompletionDate.HasValue &&
                milestone.ScheduledCompletionDate.HasValue &&
                milestone.ScheduledCompletionDate.Value > poam.ScheduledCompletionDate.Value)
            {
                var originalDate = milestone.ScheduledCompletionDate.Value;
                milestone.ScheduledCompletionDate = poam.ScheduledCompletionDate;
                TempData["WarningMessage"] = $"Milestone due date was automatically adjusted from {originalDate:yyyy-MM-dd} to {poam.ScheduledCompletionDate.Value:yyyy-MM-dd} to match POAM due date.";
            }
        }

        var username = User.Identity?.Name ?? "Unknown";
        milestone.CreatedBy = username;
        milestone.ModifiedBy = username;
        milestone.CreatedDate = DateTime.UtcNow;
        milestone.ModifiedDate = DateTime.UtcNow;

        _context.Milestones.Add(milestone);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Milestone created successfully.";
        return RedirectToAction("Index", "POAM");
    }

    // GET: Milestones/Edit/{id}
    public async Task<IActionResult> Edit(int id)
    {
        var milestone = await _context.Milestones
            .Include(m => m.ControlImplementation)
            .ThenInclude(ci => ci!.Site)
            .Include(m => m.AssignedToUser)
            .Include(m => m.AssignedToTeam)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (milestone == null)
        {
            return NotFound();
        }

        var implementations = await _context.ControlImplementations
            .Include(ci => ci.Site)
            .OrderBy(ci => ci.Site!.Name)
            .ThenBy(ci => ci.ControlId)
            .ToListAsync();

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

        ViewData["ControlImplementations"] = implementations;
        ViewBag.Users = users;
        ViewBag.Teams = teams;

        return View(milestone);
    }

    // POST: Milestones/Edit
    [HttpPost]
    public async Task<IActionResult> Edit(
        int id,
        string title,
        string? description,
        string status,
        int priority,
        DateTime? scheduledStartDate,
        DateTime? scheduledCompletionDate,
        DateTime? actualStartDate,
        DateTime? actualCompletionDate,
        string? assignedToUserId,
        int? assignedToTeamId,
        int percentComplete,
        string? completionNotes,
        string? dependsOn,
        string? blockers,
        decimal? estimatedCost,
        decimal? actualCost,
        string? resourcesRequired)
    {
        var milestone = await _context.Milestones
            .Include(m => m.POAM)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (milestone == null)
        {
            return NotFound();
        }

        // Auto-adjust milestone due date to match POAM due date if it exceeds (if milestone belongs to a POAM)
        if (milestone.POAMId.HasValue && milestone.POAM != null)
        {
            if (milestone.POAM.ScheduledCompletionDate.HasValue &&
                scheduledCompletionDate.HasValue &&
                scheduledCompletionDate.Value > milestone.POAM.ScheduledCompletionDate.Value)
            {
                var originalDate = scheduledCompletionDate.Value;
                scheduledCompletionDate = milestone.POAM.ScheduledCompletionDate;
                TempData["WarningMessage"] = $"Milestone due date was automatically adjusted from {originalDate:yyyy-MM-dd} to {milestone.POAM.ScheduledCompletionDate.Value:yyyy-MM-dd} to match POAM due date.";
            }
        }

        var username = User.Identity?.Name ?? "Unknown";

        milestone.Title = title;
        milestone.Description = description;
        milestone.Status = status;
        milestone.Priority = priority;
        milestone.ScheduledStartDate = scheduledStartDate;
        milestone.ScheduledCompletionDate = scheduledCompletionDate;
        milestone.ActualStartDate = actualStartDate;
        milestone.ActualCompletionDate = actualCompletionDate;

        // Handle FK-based assignments
        milestone.AssignedToUserId = assignedToUserId;
        milestone.AssignedToTeamId = assignedToTeamId;

        // Auto-populate denormalized text fields for backward compatibility
        if (!string.IsNullOrEmpty(assignedToUserId))
        {
            var assignedUser = await _userManager.FindByIdAsync(assignedToUserId);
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

        if (assignedToTeamId.HasValue)
        {
            var assignedTeam = await _context.Teams.FindAsync(assignedToTeamId.Value);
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
        milestone.CompletionNotes = completionNotes;
        milestone.DependsOn = dependsOn;
        milestone.Blockers = blockers;
        milestone.EstimatedCost = estimatedCost;
        milestone.ActualCost = actualCost;
        milestone.ResourcesRequired = resourcesRequired;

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

        TempData["SuccessMessage"] = "Milestone updated successfully.";
        return RedirectToAction("Details", "POAM", new { id = milestone.ControlImplementationId });
    }

    // POST: Milestones/Delete/{id}
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var milestone = await _context.Milestones.FindAsync(id);

        if (milestone == null)
        {
            return NotFound();
        }

        var controlImplementationId = milestone.ControlImplementationId;

        _context.Milestones.Remove(milestone);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Milestone deleted successfully.";
        return RedirectToAction("Details", "POAM", new { id = controlImplementationId });
    }
}
