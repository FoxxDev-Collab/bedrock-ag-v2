using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers
{
    [Authorize]
    public class TeamController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ITeamAuthorizationService _teamAuth;

        public TeamController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ITeamAuthorizationService teamAuth)
        {
            _context = context;
            _userManager = userManager;
            _teamAuth = teamAuth;
        }

        // GET: Team
        // Users only see teams they are members of (admins see all)
        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Challenge();
            }

            var userTeamIds = await _teamAuth.GetUserTeamIdsAsync(currentUser.Id);

            var teams = await _context.Teams
                .Include(t => t.TeamLead)
                .Include(t => t.TeamMembers)
                    .ThenInclude(tm => tm.User)
                .Where(t => t.IsActive && userTeamIds.Contains(t.Id))
                .OrderBy(t => t.Name)
                .ToListAsync();

            // Pass flag to view indicating if user is admin (can create teams)
            ViewBag.IsAdmin = await _teamAuth.IsAdminAsync(currentUser.Id);

            return View(teams);
        }

        // GET: Team/Details/5
        // Only team members and admins can view team details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Challenge();
            }

            // Authorization check
            if (!await _teamAuth.CanViewTeamAsync(currentUser.Id, id.Value))
            {
                TempData["ToastMessage"] = "You are not authorized to view this team.";
                TempData["ToastVariant"] = "error";
                return RedirectToAction(nameof(Index));
            }

            var team = await _context.Teams
                .Include(t => t.TeamLead)
                .Include(t => t.TeamMembers.Where(tm => tm.IsActive))
                    .ThenInclude(tm => tm.User)
                .Include(t => t.WorkItems.Where(wi => !wi.IsArchived))
                .FirstOrDefaultAsync(m => m.Id == id);

            if (team == null)
            {
                return NotFound();
            }

            // Check user permissions for this team
            ViewBag.CanEdit = await _teamAuth.CanEditTeamAsync(currentUser.Id, id.Value);
            ViewBag.CanManageMembers = await _teamAuth.CanManageTeamMembersAsync(currentUser.Id, id.Value);
            ViewBag.UserTeamRole = await _teamAuth.GetTeamRoleAsync(currentUser.Id, id.Value);
            ViewBag.IsAdmin = await _teamAuth.IsAdminAsync(currentUser.Id);

            // Get users who are not already members of this team (only if user can manage members)
            if (ViewBag.CanManageMembers)
            {
                var currentMemberIds = team.TeamMembers.Where(tm => tm.IsActive).Select(tm => tm.UserId).ToList();
                ViewBag.AvailableUsers = await _userManager.Users
                    .Where(u => u.IsActive && !currentMemberIds.Contains(u.Id))
                    .OrderBy(u => u.LastName)
                    .ThenBy(u => u.FirstName)
                    .ToListAsync();
            }

            return View(team);
        }

        // GET: Team/Create
        // Admins and ISSMs can create new teams
        [Authorize(Roles = "Admin,ISSM")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Users = await _userManager.Users
                .Where(u => u.IsActive)
                .OrderBy(u => u.LastName)
                .ThenBy(u => u.FirstName)
                .Select(u => new { u.Id, FullName = u.FirstName + " " + u.LastName })
                .ToListAsync();

            return View();
        }

        // POST: Team/Create
        // Admins and ISSMs can create new teams
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,ISSM")]
        public async Task<IActionResult> Create([Bind("Id,Name,Description,TeamLeadId,Color")] Team team)
        {
            // Remove validation errors for fields we'll set programmatically
            ModelState.Remove("CreatedBy");

            if (ModelState.IsValid)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                team.CreatedBy = currentUser?.UserName ?? "System";
                team.CreatedDate = DateTime.UtcNow;
                team.IsActive = true;

                _context.Add(team);
                await _context.SaveChangesAsync();

                // Create default "General" channel for the team
                var defaultChannel = new TeamChannel
                {
                    TeamId = team.Id,
                    Name = "General",
                    Description = "General discussion channel",
                    IsDefault = true,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = currentUser?.UserName ?? "System",
                    IsActive = true
                };
                _context.TeamChannels.Add(defaultChannel);

                // Automatically add the creator as a member of the team
                if (currentUser != null)
                {
                    var creatorMembership = new UserTeamMembership
                    {
                        TeamId = team.Id,
                        UserId = currentUser.Id,
                        Role = currentUser.Id == team.TeamLeadId ? "Lead" : "Owner",
                        IsActive = true,
                        JoinedDate = DateTime.UtcNow,
                        CreatedBy = currentUser.UserName ?? "System",
                        CreatedDate = DateTime.UtcNow
                    };
                    _context.UserTeamMemberships.Add(creatorMembership);
                }

                // Also add the team lead as a member if specified and different from creator
                if (!string.IsNullOrEmpty(team.TeamLeadId) && team.TeamLeadId != currentUser?.Id)
                {
                    var leadMembership = new UserTeamMembership
                    {
                        TeamId = team.Id,
                        UserId = team.TeamLeadId,
                        Role = "Lead",
                        IsActive = true,
                        JoinedDate = DateTime.UtcNow,
                        CreatedBy = currentUser?.UserName ?? "System",
                        CreatedDate = DateTime.UtcNow
                    };
                    _context.UserTeamMemberships.Add(leadMembership);
                }

                await _context.SaveChangesAsync();

                TempData["ToastMessage"] = $"Team '{team.Name}' created successfully!";
                TempData["ToastVariant"] = "success";

                return RedirectToAction(nameof(Details), new { id = team.Id });
            }

            ViewBag.Users = await _userManager.Users
                .Where(u => u.IsActive)
                .OrderBy(u => u.LastName)
                .ThenBy(u => u.FirstName)
                .Select(u => new { u.Id, FullName = u.FirstName + " " + u.LastName })
                .ToListAsync();

            return View(team);
        }

        // GET: Team/Edit/5
        // Only team leads and admins can edit teams
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Challenge();
            }

            // Authorization check
            if (!await _teamAuth.CanEditTeamAsync(currentUser.Id, id.Value))
            {
                TempData["ToastMessage"] = "You are not authorized to edit this team.";
                TempData["ToastVariant"] = "error";
                return RedirectToAction(nameof(Details), new { id });
            }

            var team = await _context.Teams.FindAsync(id);
            if (team == null)
            {
                return NotFound();
            }

            ViewBag.Users = await _userManager.Users
                .Where(u => u.IsActive)
                .OrderBy(u => u.LastName)
                .ThenBy(u => u.FirstName)
                .Select(u => new { u.Id, FullName = u.FirstName + " " + u.LastName })
                .ToListAsync();

            return View(team);
        }

        // POST: Team/Edit/5
        // Only team leads and admins can edit teams
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,TeamLeadId,IsActive,Color,CreatedBy,CreatedDate")] Team team)
        {
            if (id != team.Id)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Challenge();
            }

            // Authorization check
            if (!await _teamAuth.CanEditTeamAsync(currentUser.Id, id))
            {
                TempData["ToastMessage"] = "You are not authorized to edit this team.";
                TempData["ToastVariant"] = "error";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (ModelState.IsValid)
            {
                try
                {
                    team.ModifiedBy = currentUser.UserName ?? "System";
                    team.ModifiedDate = DateTime.UtcNow;

                    _context.Update(team);
                    await _context.SaveChangesAsync();

                    TempData["ToastMessage"] = $"Team '{team.Name}' updated successfully!";
                    TempData["ToastVariant"] = "success";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TeamExists(team.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Details), new { id = team.Id });
            }

            ViewBag.Users = await _userManager.Users
                .Where(u => u.IsActive)
                .OrderBy(u => u.LastName)
                .Select(u => new { u.Id, FullName = u.FirstName + " " + u.LastName })
                .ToListAsync();

            return View(team);
        }

        // GET: Team/Delete/5
        // Only admins can delete teams
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var team = await _context.Teams
                .Include(t => t.TeamLead)
                .Include(t => t.TeamMembers)
                .Include(t => t.WorkItems)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (team == null)
            {
                return NotFound();
            }

            return View(team);
        }

        // POST: Team/Delete/5
        // Only admins can delete teams
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var team = await _context.Teams.FindAsync(id);
            if (team != null)
            {
                // Soft delete - set IsActive to false instead of removing
                team.IsActive = false;
                team.ModifiedDate = DateTime.UtcNow;
                var currentUser = await _userManager.GetUserAsync(User);
                team.ModifiedBy = currentUser?.UserName ?? "System";

                _context.Update(team);
                await _context.SaveChangesAsync();

                TempData["ToastMessage"] = $"Team '{team.Name}' deleted successfully.";
                TempData["ToastVariant"] = "success";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Team/AddMember/5
        // Only team leads and admins can add members
        public async Task<IActionResult> AddMember(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Challenge();
            }

            // Authorization check
            if (!await _teamAuth.CanManageTeamMembersAsync(currentUser.Id, id.Value))
            {
                TempData["ToastMessage"] = "You are not authorized to manage team members.";
                TempData["ToastVariant"] = "error";
                return RedirectToAction(nameof(Details), new { id });
            }

            var team = await _context.Teams.FindAsync(id);
            if (team == null)
            {
                return NotFound();
            }

            // Get users not already in this team
            var existingMemberIds = await _context.UserTeamMemberships
                .Where(utm => utm.TeamId == id && utm.IsActive)
                .Select(utm => utm.UserId)
                .ToListAsync();

            ViewBag.AvailableUsers = await _userManager.Users
                .Where(u => u.IsActive && !existingMemberIds.Contains(u.Id))
                .OrderBy(u => u.LastName)
                .ThenBy(u => u.FirstName)
                .Select(u => new { u.Id, FullName = u.FirstName + " " + u.LastName, u.Email })
                .ToListAsync();

            ViewBag.TeamName = team.Name;
            ViewBag.TeamId = id;

            return View();
        }

        // POST: Team/AddMember
        // Only team leads and admins can add members
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMember(int teamId, string userId, string? role)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Challenge();
            }

            // Authorization check
            if (!await _teamAuth.CanManageTeamMembersAsync(currentUser.Id, teamId))
            {
                TempData["ToastMessage"] = "You are not authorized to manage team members.";
                TempData["ToastVariant"] = "error";
                return RedirectToAction(nameof(Details), new { id = teamId });
            }

            // Check if user is already a member
            var existingMembership = await _context.UserTeamMemberships
                .FirstOrDefaultAsync(m => m.TeamId == teamId && m.UserId == userId);

            if (existingMembership != null)
            {
                if (existingMembership.IsActive)
                {
                    TempData["ToastMessage"] = "User is already a member of this team.";
                    TempData["ToastVariant"] = "warning";
                    return RedirectToAction(nameof(Details), new { id = teamId });
                }
                else
                {
                    // Reactivate membership
                    existingMembership.IsActive = true;
                    existingMembership.Role = role;
                    existingMembership.ModifiedBy = currentUser.UserName;
                    existingMembership.ModifiedDate = DateTime.UtcNow;
                    await _context.SaveChangesAsync();

                    TempData["ToastMessage"] = "Team member re-added successfully!";
                    TempData["ToastVariant"] = "success";
                    return RedirectToAction(nameof(Details), new { id = teamId });
                }
            }

            var membership = new UserTeamMembership
            {
                TeamId = teamId,
                UserId = userId,
                Role = role,
                IsActive = true,
                JoinedDate = DateTime.UtcNow,
                CreatedBy = currentUser.UserName ?? "System",
                CreatedDate = DateTime.UtcNow
            };

            _context.UserTeamMemberships.Add(membership);
            await _context.SaveChangesAsync();

            TempData["ToastMessage"] = "Team member added successfully!";
            TempData["ToastVariant"] = "success";

            return RedirectToAction(nameof(Details), new { id = teamId });
        }

        // POST: Team/RemoveMember
        // Only team leads and admins can remove members
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveMember(int membershipId, int teamId)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Challenge();
            }

            // Authorization check
            if (!await _teamAuth.CanManageTeamMembersAsync(currentUser.Id, teamId))
            {
                TempData["ToastMessage"] = "You are not authorized to manage team members.";
                TempData["ToastVariant"] = "error";
                return RedirectToAction(nameof(Details), new { id = teamId });
            }

            var membership = await _context.UserTeamMemberships
                .Include(m => m.User)
                .FirstOrDefaultAsync(m => m.Id == membershipId);

            if (membership != null)
            {
                // Check if trying to remove the team lead
                var team = await _context.Teams.FindAsync(teamId);
                if (team != null && team.TeamLeadId == membership.UserId)
                {
                    TempData["ToastMessage"] = "Cannot remove the team lead. Change the team lead first.";
                    TempData["ToastVariant"] = "error";
                    return RedirectToAction(nameof(Details), new { id = teamId });
                }

                // Soft delete - set IsActive to false
                membership.IsActive = false;
                membership.ModifiedBy = currentUser.UserName;
                membership.ModifiedDate = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                TempData["ToastMessage"] = "Team member removed successfully.";
                TempData["ToastVariant"] = "success";
            }

            return RedirectToAction(nameof(Details), new { id = teamId });
        }

        private bool TeamExists(int id)
        {
            return _context.Teams.Any(e => e.Id == id);
        }
    }
}
