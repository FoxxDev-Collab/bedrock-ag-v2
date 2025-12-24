using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers
{
    [Authorize]
    public class MessageBoardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IHubContext<MessageHub> _hubContext;
        private const int MessagesPerPage = 50;

        public MessageBoardController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IHubContext<MessageHub> hubContext)
        {
            _context = context;
            _userManager = userManager;
            _hubContext = hubContext;
        }

        // GET: MessageBoard/Index/5?channelId=1&page=1
        public async Task<IActionResult> Index(int id, int? channelId = null, int page = 1)
        {
            // Verify team exists
            var team = await _context.Teams
                .Include(t => t.TeamLead)
                .Include(t => t.TeamMembers.Where(tm => tm.IsActive))
                    .ThenInclude(tm => tm.User)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (team == null)
            {
                TempData["ToastMessage"] = "Team not found.";
                TempData["ToastVariant"] = "error";
                return RedirectToAction("Index", "Team");
            }

            // Verify user is a member of the team
            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = User.IsInRole("Admin");
            var isTeamMember = currentUser != null && team.TeamMembers.Any(tm => tm.UserId == currentUser.Id && tm.IsActive);
            var isTeamLead = currentUser != null && team.TeamLeadId == currentUser.Id;

            if (!isAdmin && !isTeamMember && !isTeamLead)
            {
                TempData["ToastMessage"] = "You are not a member of this team.";
                TempData["ToastVariant"] = "error";
                return RedirectToAction("Index", "Team");
            }

            // Get all active channels for this team
            var channels = await _context.TeamChannels
                .Where(c => c.TeamId == id && c.IsActive)
                .OrderByDescending(c => c.IsDefault)
                .ThenBy(c => c.CreatedDate)
                .ToListAsync();

            // If team has no channels, create a default "General" channel
            if (!channels.Any())
            {
                var defaultChannel = new TeamChannel
                {
                    TeamId = id,
                    Name = "General",
                    Description = "General discussion channel",
                    IsDefault = true,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = currentUser?.UserName ?? "System",
                    IsActive = true
                };
                _context.TeamChannels.Add(defaultChannel);
                await _context.SaveChangesAsync();
                channels.Add(defaultChannel);
            }

            // If no channelId specified, use the default General channel
            if (!channelId.HasValue && channels.Any())
            {
                var defaultChannel = channels.FirstOrDefault(c => c.IsDefault);
                channelId = defaultChannel?.Id ?? channels.First().Id;
            }

            // Verify channel exists and belongs to this team
            var currentChannel = channels.FirstOrDefault(c => c.Id == channelId);
            if (currentChannel == null)
            {
                TempData["ToastMessage"] = "Channel not found.";
                TempData["ToastVariant"] = "error";
                return RedirectToAction("Index", new { id });
            }

            // Get messages with pagination
            var totalMessages = await _context.TeamMessages
                .Where(m => m.ChannelId == channelId && !m.IsDeleted)
                .CountAsync();

            var messages = await _context.TeamMessages
                .Include(m => m.User)
                .Where(m => m.ChannelId == channelId && !m.IsDeleted)
                .OrderByDescending(m => m.CreatedDate)
                .Skip((page - 1) * MessagesPerPage)
                .Take(MessagesPerPage)
                .ToListAsync();

            // Reverse to show oldest first on page
            messages.Reverse();

            ViewBag.Team = team;
            ViewBag.Channels = channels;
            ViewBag.CurrentChannel = currentChannel;
            ViewBag.CurrentUserId = currentUser?.Id;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalMessages / MessagesPerPage);
            ViewBag.TotalMessages = totalMessages;

            return View(messages);
        }

        // POST: MessageBoard/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int teamId, int channelId, string content, MessageType messageType = MessageType.Normal)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return Json(new { success = false, message = "Message cannot be empty." });
            }

            if (content.Length > 2000)
            {
                return Json(new { success = false, message = "Message cannot exceed 2000 characters." });
            }

            // Verify team and channel exist
            var channel = await _context.TeamChannels
                .Include(c => c.Team)
                    .ThenInclude(t => t!.TeamMembers)
                .FirstOrDefaultAsync(c => c.Id == channelId && c.TeamId == teamId);

            if (channel == null)
            {
                return Json(new { success = false, message = "Channel not found." });
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = User.IsInRole("Admin");
            var isTeamMember = currentUser != null && channel.Team?.TeamMembers.Any(tm => tm.UserId == currentUser.Id && tm.IsActive) == true;
            var isTeamLead = currentUser != null && channel.Team?.TeamLeadId == currentUser.Id;

            if (!isAdmin && !isTeamMember && !isTeamLead)
            {
                return Json(new { success = false, message = "You are not a member of this team." });
            }

            var message = new TeamMessage
            {
                TeamId = teamId,
                ChannelId = channelId,
                UserId = currentUser?.Id ?? string.Empty,
                Content = content.Trim(),
                Type = messageType,
                CreatedDate = DateTime.UtcNow,
                IsEdited = false,
                IsDeleted = false
            };

            _context.TeamMessages.Add(message);
            await _context.SaveChangesAsync();

            // Load user for response
            await _context.Entry(message).Reference(m => m.User).LoadAsync();

            var messageData = new
            {
                id = message.Id,
                content = message.Content,
                type = message.Type.ToString(),
                createdDate = message.CreatedDate.ToLocalTime().ToString("MM/dd/yyyy hh:mm tt"),
                isEdited = message.IsEdited,
                userId = message.UserId,
                userFirstName = message.User?.FirstName,
                userLastName = message.User?.LastName,
                userAvatarColor = message.User?.AvatarColor
            };

            // Broadcast new message to all users in the channel via SignalR
            // Note: Client-side has duplicate detection, so sender won't see double
            var channelGroup = $"team_{teamId}_channel_{channelId}";
            await _hubContext.Clients.Group(channelGroup).SendAsync("ReceiveMessage", messageData);

            return Json(new
            {
                success = true,
                message = messageData
            });
        }

        // POST: MessageBoard/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return Json(new { success = false, message = "Message cannot be empty." });
            }

            if (content.Length > 2000)
            {
                return Json(new { success = false, message = "Message cannot exceed 2000 characters." });
            }

            var message = await _context.TeamMessages
                .Include(m => m.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (message == null)
            {
                return Json(new { success = false, message = "Message not found." });
            }

            var currentUser = await _userManager.GetUserAsync(User);

            // Only allow user to edit their own messages
            if (currentUser == null || message.UserId != currentUser.Id)
            {
                return Json(new { success = false, message = "You can only edit your own messages." });
            }

            message.Content = content.Trim();
            message.ModifiedDate = DateTime.UtcNow;
            message.IsEdited = true;

            _context.Update(message);
            await _context.SaveChangesAsync();

            var messageData = new
            {
                id = message.Id,
                content = message.Content,
                isEdited = message.IsEdited,
                modifiedDate = message.ModifiedDate?.ToString("MM/dd/yyyy hh:mm tt")
            };

            // Broadcast message edit to all users in the channel via SignalR
            var channelGroup = $"team_{message.TeamId}_channel_{message.ChannelId}";
            await _hubContext.Clients.Group(channelGroup).SendAsync("MessageEdited", messageData);

            return Json(new
            {
                success = true,
                message = messageData
            });
        }

        // POST: MessageBoard/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var message = await _context.TeamMessages.FindAsync(id);

            if (message == null)
            {
                return Json(new { success = false, message = "Message not found." });
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = User.IsInRole("Admin");

            // Allow user to delete their own messages, or admin to delete any message
            if (currentUser == null || (message.UserId != currentUser.Id && !isAdmin))
            {
                return Json(new { success = false, message = "You can only delete your own messages." });
            }

            // Soft delete
            message.IsDeleted = true;
            message.ModifiedDate = DateTime.UtcNow;

            _context.Update(message);
            await _context.SaveChangesAsync();

            // Broadcast message deletion to all users in the channel via SignalR
            var channelGroup = $"team_{message.TeamId}_channel_{message.ChannelId}";
            await _hubContext.Clients.Group(channelGroup).SendAsync("MessageDeleted", new { id = message.Id });

            return Json(new { success = true });
        }

        // POST: MessageBoard/CreateChannel
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateChannel(int teamId, string name, string? description = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return Json(new { success = false, message = "Channel name cannot be empty." });
            }

            if (name.Length > 100)
            {
                return Json(new { success = false, message = "Channel name cannot exceed 100 characters." });
            }

            // Verify team exists and user is a member
            var team = await _context.Teams
                .Include(t => t.TeamMembers)
                .FirstOrDefaultAsync(t => t.Id == teamId);

            if (team == null)
            {
                return Json(new { success = false, message = "Team not found." });
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = User.IsInRole("Admin");
            var isTeamMember = currentUser != null && team.TeamMembers.Any(tm => tm.UserId == currentUser.Id && tm.IsActive);
            var isTeamLead = currentUser != null && team.TeamLeadId == currentUser.Id;

            if (!isAdmin && !isTeamMember && !isTeamLead)
            {
                return Json(new { success = false, message = "You are not a member of this team." });
            }

            var channel = new TeamChannel
            {
                TeamId = teamId,
                Name = name.Trim(),
                Description = description?.Trim(),
                IsDefault = false,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = currentUser?.UserName ?? "Unknown",
                IsActive = true
            };

            _context.TeamChannels.Add(channel);
            await _context.SaveChangesAsync();

            var channelData = new
            {
                id = channel.Id,
                name = channel.Name,
                description = channel.Description,
                isDefault = channel.IsDefault
            };

            // Broadcast new channel to all team members via SignalR
            var teamGroup = $"team_{teamId}";
            await _hubContext.Clients.Group(teamGroup).SendAsync("ChannelCreated", channelData);

            return Json(new
            {
                success = true,
                channel = channelData
            });
        }

        // POST: MessageBoard/RenameChannel
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RenameChannel(int id, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return Json(new { success = false, message = "Channel name cannot be empty." });
            }

            if (name.Length > 100)
            {
                return Json(new { success = false, message = "Channel name cannot exceed 100 characters." });
            }

            var channel = await _context.TeamChannels
                .Include(c => c.Team)
                    .ThenInclude(t => t!.TeamMembers)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (channel == null)
            {
                return Json(new { success = false, message = "Channel not found." });
            }

            if (channel.IsDefault)
            {
                return Json(new { success = false, message = "Cannot rename the default General channel." });
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = User.IsInRole("Admin");
            var isTeamLead = currentUser != null && channel.Team?.TeamLeadId == currentUser.Id;

            // Only team leads and admins can rename channels
            if (!isAdmin && !isTeamLead)
            {
                return Json(new { success = false, message = "Only team leads and admins can rename channels." });
            }

            channel.Name = name.Trim();
            channel.ModifiedDate = DateTime.UtcNow;
            channel.ModifiedBy = currentUser?.UserName ?? "Unknown";

            _context.Update(channel);
            await _context.SaveChangesAsync();

            // Broadcast channel rename to all team members via SignalR
            var teamGroup = $"team_{channel.TeamId}";
            await _hubContext.Clients.Group(teamGroup).SendAsync("ChannelRenamed", new { id = channel.Id, name = channel.Name });

            return Json(new { success = true, name = channel.Name });
        }

        // POST: MessageBoard/DeleteChannel
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteChannel(int id)
        {
            var channel = await _context.TeamChannels
                .Include(c => c.Team)
                    .ThenInclude(t => t!.TeamMembers)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (channel == null)
            {
                return Json(new { success = false, message = "Channel not found." });
            }

            if (channel.IsDefault)
            {
                return Json(new { success = false, message = "Cannot delete the default General channel." });
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = User.IsInRole("Admin");
            var isTeamLead = currentUser != null && channel.Team?.TeamLeadId == currentUser.Id;

            // Only team leads and admins can delete channels
            if (!isAdmin && !isTeamLead)
            {
                return Json(new { success = false, message = "Only team leads and admins can delete channels." });
            }

            // Soft delete the channel
            channel.IsActive = false;
            channel.ModifiedDate = DateTime.UtcNow;
            channel.ModifiedBy = currentUser?.UserName ?? "Unknown";

            _context.Update(channel);
            await _context.SaveChangesAsync();

            // Broadcast channel deletion to all team members via SignalR
            var teamGroup = $"team_{channel.TeamId}";
            await _hubContext.Clients.Group(teamGroup).SendAsync("ChannelDeleted", new { id = channel.Id });

            return Json(new { success = true });
        }
    }
}
