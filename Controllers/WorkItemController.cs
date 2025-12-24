using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers
{
    [Authorize]
    public class WorkItemController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public WorkItemController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: WorkItem/Create
        public async Task<IActionResult> Create()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = User.IsInRole("Admin");

            // Get teams the user is a member of or all teams if admin
            var teams = isAdmin
                ? await _context.Teams.Where(t => t.IsActive).OrderBy(t => t.Name).ToListAsync()
                : await _context.Teams
                    .Where(t => t.IsActive && t.TeamMembers.Any(tm => tm.UserId == currentUser!.Id && tm.IsActive))
                    .OrderBy(t => t.Name)
                    .ToListAsync();

            ViewBag.Teams = teams;
            await PopulateDropdowns();
            return View();
        }

        // POST: WorkItem/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(WorkItem workItem)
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
                        await PopulateDropdowns();
                        return View(workItem);
                    }
                }

                workItem.CreatedBy = currentUser?.UserName ?? "System";
                workItem.CreatedDate = DateTime.UtcNow;

                // Auto-set completed date when status is Done
                if (workItem.Status == "Done" && !workItem.CompletedDate.HasValue)
                {
                    workItem.CompletedDate = DateTime.UtcNow;
                }

                _context.WorkItems.Add(workItem);
                await _context.SaveChangesAsync();

                TempData["ToastMessage"] = "Work item created successfully!";
                TempData["ToastVariant"] = "success";

                return RedirectToAction("Index", "TaskBoard");
            }

            await PopulateDropdowns();
            return View(workItem);
        }

        // GET: WorkItem/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var workItem = await _context.WorkItems
                .Include(w => w.AssignedToTeam)
                .Include(w => w.AssignedToUser)
                .FirstOrDefaultAsync(w => w.Id == id);

            if (workItem == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = User.IsInRole("Admin");

            // Check if user has access to this work item
            var hasAccess = isAdmin ||
                           workItem.AssignedToUserId == currentUser!.Id ||
                           (workItem.AssignedToTeamId.HasValue &&
                            await _context.Teams.AnyAsync(t => t.Id == workItem.AssignedToTeamId.Value &&
                                                               t.TeamMembers.Any(tm => tm.UserId == currentUser.Id && tm.IsActive)));

            if (!hasAccess)
            {
                TempData["ToastMessage"] = "You don't have access to edit this work item.";
                TempData["ToastVariant"] = "error";
                return RedirectToAction("Index", "TaskBoard");
            }

            await PopulateDropdowns();
            return View(workItem);
        }

        // POST: WorkItem/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, WorkItem workItem, string? action)
        {
            if (id != workItem.Id) return NotFound();

            // Remove validation for fields set programmatically
            ModelState.Remove("CreatedBy");

            if (ModelState.IsValid)
            {
                try
                {
                    var existingWorkItem = await _context.WorkItems
                        .Include(w => w.AssignedToTeam)
                        .FirstOrDefaultAsync(w => w.Id == id);

                    if (existingWorkItem == null) return NotFound();

                    var currentUser = await _userManager.GetUserAsync(User);
                    var isAdmin = User.IsInRole("Admin");

                    // Verify user has access to this work item
                    var hasAccess = isAdmin ||
                                   existingWorkItem.AssignedToUserId == currentUser!.Id ||
                                   (existingWorkItem.AssignedToTeamId.HasValue &&
                                    await _context.Teams.AnyAsync(t => t.Id == existingWorkItem.AssignedToTeamId.Value &&
                                                                       t.TeamMembers.Any(tm => tm.UserId == currentUser.Id && tm.IsActive)));

                    if (!hasAccess)
                    {
                        TempData["ToastMessage"] = "You don't have access to edit this work item.";
                        TempData["ToastVariant"] = "error";
                        return RedirectToAction("Index", "TaskBoard");
                    }

                    // Verify user has access to the new assigned team
                    if (workItem.AssignedToTeamId.HasValue && workItem.AssignedToTeamId != existingWorkItem.AssignedToTeamId)
                    {
                        var hasTeamAccess = isAdmin || await _context.Teams
                            .AnyAsync(t => t.Id == workItem.AssignedToTeamId.Value &&
                                          t.TeamMembers.Any(tm => tm.UserId == currentUser!.Id && tm.IsActive));

                        if (!hasTeamAccess)
                        {
                            TempData["ToastMessage"] = "You don't have access to assign work items to that team.";
                            TempData["ToastVariant"] = "error";
                            await PopulateDropdowns();
                            return View(workItem);
                        }
                    }

                    // Handle archive action
                    if (action == "archive")
                    {
                        existingWorkItem.IsArchived = true;
                        existingWorkItem.ModifiedBy = currentUser?.UserName ?? "System";
                        existingWorkItem.ModifiedDate = DateTime.UtcNow;
                        await _context.SaveChangesAsync();

                        TempData["ToastMessage"] = "Work item archived successfully!";
                        TempData["ToastVariant"] = "success";
                        return RedirectToAction("Index", "TaskBoard");
                    }

                    // Update properties
                    existingWorkItem.Title = workItem.Title;
                    existingWorkItem.Description = workItem.Description;
                    existingWorkItem.Status = workItem.Status;
                    existingWorkItem.Priority = workItem.Priority;
                    existingWorkItem.WorkItemType = workItem.WorkItemType;
                    existingWorkItem.AssignedToUserId = workItem.AssignedToUserId;
                    existingWorkItem.AssignedToTeamId = workItem.AssignedToTeamId;
                    existingWorkItem.DueDate = workItem.DueDate;
                    existingWorkItem.StartDate = workItem.StartDate;
                    existingWorkItem.EstimatedHours = workItem.EstimatedHours;
                    existingWorkItem.ActualHours = workItem.ActualHours;
                    existingWorkItem.Tags = workItem.Tags;
                    existingWorkItem.AcceptanceCriteria = workItem.AcceptanceCriteria;
                    existingWorkItem.Notes = workItem.Notes;
                    existingWorkItem.ModifiedBy = currentUser?.UserName ?? "System";
                    existingWorkItem.ModifiedDate = DateTime.UtcNow;

                    // Auto-set completed date when status is Done
                    if (existingWorkItem.Status == "Done" && !existingWorkItem.CompletedDate.HasValue)
                    {
                        existingWorkItem.CompletedDate = DateTime.UtcNow;
                    }
                    else if (existingWorkItem.Status != "Done")
                    {
                        existingWorkItem.CompletedDate = null;
                    }

                    await _context.SaveChangesAsync();

                    TempData["ToastMessage"] = "Work item updated successfully!";
                    TempData["ToastVariant"] = "success";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await WorkItemExists(workItem.Id))
                        return NotFound();
                    throw;
                }
                return RedirectToAction("Index", "TaskBoard");
            }

            await PopulateDropdowns();
            return View(workItem);
        }

        // POST: WorkItem/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var workItem = await _context.WorkItems
                .Include(w => w.AssignedToTeam)
                .FirstOrDefaultAsync(w => w.Id == id);

            if (workItem != null)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                var isAdmin = User.IsInRole("Admin");

                // Verify user has access to delete this work item
                var hasAccess = isAdmin ||
                               workItem.AssignedToUserId == currentUser!.Id ||
                               (workItem.AssignedToTeamId.HasValue &&
                                await _context.Teams.AnyAsync(t => t.Id == workItem.AssignedToTeamId.Value &&
                                                                   t.TeamMembers.Any(tm => tm.UserId == currentUser.Id && tm.IsActive)));

                if (!hasAccess)
                {
                    TempData["ToastMessage"] = "You don't have access to delete this work item.";
                    TempData["ToastVariant"] = "error";
                    return RedirectToAction("Index", "TaskBoard");
                }

                _context.WorkItems.Remove(workItem);
                await _context.SaveChangesAsync();

                TempData["ToastMessage"] = "Work item deleted successfully.";
                TempData["ToastVariant"] = "success";
            }

            return RedirectToAction("Index", "TaskBoard");
        }

        private async Task PopulateDropdowns()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = User.IsInRole("Admin");

            // Get teams the user has access to
            var teams = isAdmin
                ? await _context.Teams.Where(t => t.IsActive).OrderBy(t => t.Name).ToListAsync()
                : await _context.Teams
                    .Where(t => t.IsActive && t.TeamMembers.Any(tm => tm.UserId == currentUser!.Id && tm.IsActive))
                    .OrderBy(t => t.Name)
                    .ToListAsync();

            ViewBag.Teams = teams;
            ViewBag.Users = await _userManager.Users.Where(u => u.IsActive).OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ToListAsync();
            ViewBag.POAMs = await _context.POAMs.Where(p => p.Status != "Closed").OrderBy(p => p.POAMNumber).ToListAsync();
            ViewBag.Milestones = await _context.Milestones.Where(m => m.Status != "Completed").OrderBy(m => m.Title).ToListAsync();
            ViewBag.Sites = await _context.Sites.OrderBy(s => s.Name).ToListAsync();
        }

        private async Task<bool> WorkItemExists(int id)
        {
            return await _context.WorkItems.AnyAsync(e => e.Id == id);
        }
    }
}
