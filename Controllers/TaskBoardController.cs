using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers
{
    [Authorize]
    public class TaskBoardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public TaskBoardController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: TaskBoard (Kanban View - Default)
        public async Task<IActionResult> Index(string? view, string? filter, int? teamId, string? assignedTo, string? priority, string? type, bool includeAll = false)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = User.IsInRole("Admin");

            var userTeamIds = await _context.UserTeamMemberships
                .Where(utm => utm.UserId == currentUser!.Id && utm.IsActive)
                .Select(utm => utm.TeamId)
                .ToListAsync();

            var allTasks = new List<TaskBoardItem>();

            // Query WorkItems - with team access control
            var workItemQuery = _context.WorkItems
                .Include(w => w.AssignedToUser)
                .Include(w => w.AssignedToTeam)
                .Where(w => !w.IsArchived);

            // Apply team access control for non-admin users
            if (!isAdmin)
            {
                workItemQuery = workItemQuery.Where(w =>
                    w.AssignedToUserId == currentUser!.Id ||
                    (w.AssignedToTeamId.HasValue && userTeamIds.Contains(w.AssignedToTeamId.Value)) ||
                    (w.AssignedToUserId == null && w.AssignedToTeamId == null));
            }

            var workItems = await workItemQuery.ToListAsync();
            allTasks.AddRange(workItems.Select(w => new TaskBoardItem
            {
                ItemType = "WorkItem",
                Id = w.Id,
                Title = w.Title,
                Description = w.Description,
                Status = MapStatusToKanban(w.Status, "WorkItem"),
                OriginalStatus = w.Status,
                Priority = w.Priority,
                DueDate = w.DueDate,
                AssignedToUserId = w.AssignedToUserId,
                AssignedToUserName = w.AssignedToUser != null ? $"{w.AssignedToUser.FirstName} {w.AssignedToUser.LastName}".Trim() : null,
                AssignedToTeamId = w.AssignedToTeamId,
                AssignedToTeamName = w.AssignedToTeam?.Name,
                DetailsUrl = Url.Action("Edit", "WorkItem", new { id = w.Id }) ?? "",
                IsOverdue = w.DueDate.HasValue && w.DueDate < DateTime.Today && w.Status != "Done",
                Badge = w.WorkItemType
            }));

            // Include POAMs, Milestones, and STP Test Cases if requested
            if (includeAll)
            {
                // Query POAMs (exclude Done items with False Positive resolution) - with team access control
                var poamQuery = _context.POAMs
                    .Include(p => p.AssignedToUser)
                    .Include(p => p.AssignedToTeam)
                    .Include(p => p.Site)
                    .Where(p => !(p.Status == "Done" && p.ResolutionType == "False Positive"));

                if (!isAdmin)
                {
                    poamQuery = poamQuery.Where(p =>
                        p.AssignedToUserId == currentUser!.Id ||
                        (p.AssignedToTeamId.HasValue && userTeamIds.Contains(p.AssignedToTeamId.Value)) ||
                        (p.AssignedToUserId == null && p.AssignedToTeamId == null));
                }

                var poams = await poamQuery.ToListAsync();

                allTasks.AddRange(poams.Select(p => new TaskBoardItem
                {
                    ItemType = "POAM",
                    Id = p.Id,
                    Title = p.Title,
                    Description = p.WeaknessDescription,
                    Status = MapStatusToKanban(p.Status, "POAM"),
                    OriginalStatus = p.Status,
                    Priority = p.RiskLevel ?? "Medium",
                    DueDate = p.ScheduledCompletionDate,
                    AssignedToUserId = p.AssignedToUserId,
                    AssignedToUserName = p.AssignedToUser != null ? $"{p.AssignedToUser.FirstName} {p.AssignedToUser.LastName}".Trim() : null,
                    AssignedToTeamId = p.AssignedToTeamId,
                    AssignedToTeamName = p.AssignedToTeam?.Name,
                    DetailsUrl = Url.Action("Details", "POAM", new { id = p.Id }) ?? "",
                    SiteName = p.Site?.Name,
                    IsOverdue = p.ScheduledCompletionDate.HasValue && p.ScheduledCompletionDate < DateTime.Today && p.Status != "Done",
                    Badge = p.POAMNumber
                }));

                // Query Milestones (exclude Done items with Cancelled resolution) - with team access control
                var milestoneQuery = _context.Milestones
                    .Include(m => m.AssignedToUser)
                    .Include(m => m.AssignedToTeam)
                    .Include(m => m.ControlImplementation)
                        .ThenInclude(ci => ci!.Site)
                    .Where(m => !(m.Status == "Done" && m.ResolutionType == "Cancelled"));

                if (!isAdmin)
                {
                    milestoneQuery = milestoneQuery.Where(m =>
                        m.AssignedToUserId == currentUser!.Id ||
                        (m.AssignedToTeamId.HasValue && userTeamIds.Contains(m.AssignedToTeamId.Value)) ||
                        (m.AssignedToUserId == null && m.AssignedToTeamId == null));
                }

                var milestones = await milestoneQuery.ToListAsync();

                allTasks.AddRange(milestones.Select(m => new TaskBoardItem
                {
                    ItemType = "Milestone",
                    Id = m.Id,
                    Title = m.Title,
                    Description = m.Description,
                    Status = MapStatusToKanban(m.Status, "Milestone"),
                    OriginalStatus = m.Status,
                    Priority = m.Priority switch { 1 => "Critical", 2 => "High", 3 => "Medium", 4 => "Low", _ => "Medium" },
                    DueDate = m.ScheduledCompletionDate,
                    AssignedToUserId = m.AssignedToUserId,
                    AssignedToUserName = m.AssignedToUser != null ? $"{m.AssignedToUser.FirstName} {m.AssignedToUser.LastName}".Trim() : null,
                    AssignedToTeamId = m.AssignedToTeamId,
                    AssignedToTeamName = m.AssignedToTeam?.Name,
                    DetailsUrl = Url.Action("Edit", "Milestones", new { id = m.Id }) ?? "",
                    SiteName = m.ControlImplementation?.Site?.Name,
                    IsOverdue = m.ScheduledCompletionDate.HasValue && m.ScheduledCompletionDate < DateTime.Today && m.Status != "Done",
                    Badge = $"Milestone #{m.Id}"
                }));

                // Query STP Test Cases (exclude Done items with Pass or Not Applicable results) - with team access control
                var stpQuery = _context.STPTestCases
                    .Include(tc => tc.AssignedToUser)
                    .Include(tc => tc.AssignedToTeam)
                    .Include(tc => tc.STP)
                        .ThenInclude(stp => stp!.Site)
                    .Where(tc => !(tc.TestStatus == "Done" && (tc.TestResult == "Pass" || tc.TestResult == "Not Applicable")));

                if (!isAdmin)
                {
                    stpQuery = stpQuery.Where(tc =>
                        tc.AssignedToUserId == currentUser!.Id ||
                        (tc.AssignedToTeamId.HasValue && userTeamIds.Contains(tc.AssignedToTeamId.Value)) ||
                        (tc.AssignedToUserId == null && tc.AssignedToTeamId == null));
                }

                var stpTestCases = await stpQuery.ToListAsync();

                allTasks.AddRange(stpTestCases.Select(tc => new TaskBoardItem
                {
                    ItemType = "STPTestCase",
                    Id = tc.Id,
                    Title = $"{tc.CCINumber}: {tc.VulnTitle}",
                    Description = tc.CCIDefinition,
                    Status = MapStatusToKanban(tc.TestStatus, "STPTestCase"),
                    OriginalStatus = tc.TestStatus,
                    Priority = tc.Severity switch { "high" => "High", "medium" => "Medium", "low" => "Low", _ => "Medium" },
                    DueDate = tc.TestDate,
                    AssignedToUserId = tc.AssignedToUserId,
                    AssignedToUserName = tc.AssignedToUser != null ? $"{tc.AssignedToUser.FirstName} {tc.AssignedToUser.LastName}".Trim() : null,
                    AssignedToTeamId = tc.AssignedToTeamId,
                    AssignedToTeamName = tc.AssignedToTeam?.Name,
                    DetailsUrl = Url.Action("Details", "STP", new { id = tc.STPId }) ?? "",
                    SiteName = tc.STP?.Site?.Name,
                    IsOverdue = tc.TestDate.HasValue && tc.TestDate < DateTime.Today && tc.TestStatus == "In Progress",
                    Badge = tc.STP?.STPNumber
                }));
            }

            // Apply filters
            if (!string.IsNullOrEmpty(filter))
            {
                switch (filter.ToLower())
                {
                    case "my":
                        allTasks = allTasks.Where(t => t.AssignedToUserId == currentUser!.Id).ToList();
                        break;
                    case "myteams":
                        allTasks = allTasks.Where(t => t.AssignedToTeamId.HasValue && userTeamIds.Contains(t.AssignedToTeamId.Value)).ToList();
                        break;
                    case "unassigned":
                        allTasks = allTasks.Where(t => string.IsNullOrEmpty(t.AssignedToUserId) && !t.AssignedToTeamId.HasValue).ToList();
                        break;
                }
            }

            if (teamId.HasValue)
            {
                allTasks = allTasks.Where(t => t.AssignedToTeamId == teamId).ToList();
            }

            if (!string.IsNullOrEmpty(assignedTo))
            {
                allTasks = allTasks.Where(t => t.AssignedToUserId == assignedTo).ToList();
            }

            if (!string.IsNullOrEmpty(priority))
            {
                allTasks = allTasks.Where(t => t.Priority == priority).ToList();
            }

            if (!string.IsNullOrEmpty(type))
            {
                allTasks = allTasks.Where(t => t.ItemType == type).ToList();
            }

            // Sort by due date and priority
            allTasks = allTasks
                .OrderBy(t => t.DueDate ?? DateTime.MaxValue)
                .ThenByDescending(t => t.Priority == "Critical")
                .ThenByDescending(t => t.Priority == "High")
                .ToList();

            // Prepare view data
            ViewBag.View = view ?? "kanban";
            ViewBag.Filter = filter;
            ViewBag.TeamId = teamId;
            ViewBag.AssignedTo = assignedTo;
            ViewBag.Priority = priority;
            ViewBag.Type = type;
            ViewBag.IncludeAll = includeAll;

            // Get teams the user has access to
            var teams = isAdmin
                ? await _context.Teams.Where(t => t.IsActive).OrderBy(t => t.Name).ToListAsync()
                : await _context.Teams
                    .Where(t => t.IsActive && t.TeamMembers.Any(tm => tm.UserId == currentUser!.Id && tm.IsActive))
                    .OrderBy(t => t.Name)
                    .ToListAsync();

            ViewBag.Teams = teams;
            ViewBag.Users = await _userManager.Users.Where(u => u.IsActive).OrderBy(u => u.LastName).ToListAsync();

            // Group by status for Kanban view
            if (view == "kanban" || view == null)
            {
                ViewBag.TodoItems = allTasks.Where(t => t.Status == "To Do").ToList();
                ViewBag.InProgressItems = allTasks.Where(t => t.Status == "In Progress").ToList();
                ViewBag.InReviewItems = allTasks.Where(t => t.Status == "In Review").ToList();
                ViewBag.DoneItems = allTasks.Where(t => t.Status == "Done").ToList();
                ViewBag.BlockedItems = allTasks.Where(t => t.Status == "Blocked").ToList();

                return View("Kanban", allTasks);
            }

            return View("List", allTasks);
        }

        // Helper method to map status values to Kanban columns
        // All entities now use unified Task Board workflow: To Do, In Progress, In Review, Done, Blocked
        private string MapStatusToKanban(string originalStatus, string itemType)
        {
            return originalStatus; // All entities use the same workflow now
        }

        // POST: TaskBoard/UpdateStatus (AJAX)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus([FromBody] UpdateStatusRequest request)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = User.IsInRole("Admin");

            var workItem = await _context.WorkItems
                .Include(w => w.AssignedToTeam)
                .FirstOrDefaultAsync(w => w.Id == request.WorkItemId);

            if (workItem == null)
            {
                return Json(new { success = false, message = "Work item not found" });
            }

            // Verify user has access to this work item
            var userTeamIds = await _context.UserTeamMemberships
                .Where(tm => tm.UserId == currentUser!.Id && tm.IsActive)
                .Select(tm => tm.TeamId)
                .ToListAsync();

            var hasAccess = isAdmin ||
                           workItem.AssignedToUserId == currentUser!.Id ||
                           (workItem.AssignedToTeamId.HasValue && userTeamIds.Contains(workItem.AssignedToTeamId.Value));

            if (!hasAccess)
            {
                return Json(new { success = false, message = "You don't have access to update this work item" });
            }

            workItem.Status = request.NewStatus;
            workItem.ModifiedBy = currentUser?.UserName ?? "System";
            workItem.ModifiedDate = DateTime.UtcNow;

            if (request.NewStatus == "Done" && !workItem.CompletedDate.HasValue)
            {
                workItem.CompletedDate = DateTime.UtcNow;
            }
            else if (request.NewStatus != "Done")
            {
                workItem.CompletedDate = null;
            }

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Status updated successfully" });
        }

        // GET: TaskBoard/QuickCreate
        public async Task<IActionResult> QuickCreate()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = User.IsInRole("Admin");

            var teams = isAdmin
                ? await _context.Teams.Where(t => t.IsActive).OrderBy(t => t.Name).ToListAsync()
                : await _context.Teams
                    .Where(t => t.IsActive && t.TeamMembers.Any(tm => tm.UserId == currentUser!.Id && tm.IsActive))
                    .OrderBy(t => t.Name)
                    .ToListAsync();

            ViewBag.Teams = teams;
            ViewBag.Users = await _userManager.Users.Where(u => u.IsActive).OrderBy(u => u.LastName).ToListAsync();

            return PartialView("_QuickCreateModal");
        }

        // POST: TaskBoard/QuickCreate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickCreate(WorkItem workItem)
        {
            // Remove validation errors for fields we'll set programmatically
            ModelState.Remove("CreatedBy");

            if (ModelState.IsValid)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                var isAdmin = User.IsInRole("Admin");

                // Verify user has access to the assigned team
                if (workItem.AssignedToTeamId.HasValue)
                {
                    var hasAccess = isAdmin || await _context.Teams
                        .AnyAsync(t => t.Id == workItem.AssignedToTeamId.Value &&
                                      t.TeamMembers.Any(tm => tm.UserId == currentUser!.Id && tm.IsActive));

                    if (!hasAccess)
                    {
                        TempData["ToastMessage"] = "You don't have access to assign work items to that team.";
                        TempData["ToastVariant"] = "error";
                        return RedirectToAction(nameof(Index));
                    }
                }

                workItem.CreatedBy = currentUser?.UserName ?? "System";
                workItem.CreatedDate = DateTime.UtcNow;

                _context.WorkItems.Add(workItem);
                await _context.SaveChangesAsync();

                TempData["ToastMessage"] = "Task created successfully!";
                TempData["ToastVariant"] = "success";

                return RedirectToAction(nameof(Index));
            }

            var teams = await _context.Teams.Where(t => t.IsActive).OrderBy(t => t.Name).ToListAsync();
            ViewBag.Teams = teams;
            ViewBag.Users = await _userManager.Users.Where(u => u.IsActive).OrderBy(u => u.LastName).ToListAsync();

            return PartialView("_QuickCreateModal", workItem);
        }
    }

    // Request model for UpdateStatus action
    public class UpdateStatusRequest
    {
        public int WorkItemId { get; set; }
        public string NewStatus { get; set; } = string.Empty;
    }
}
