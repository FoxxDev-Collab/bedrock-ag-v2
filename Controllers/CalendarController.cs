using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class CalendarController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CalendarController> _logger;

    public CalendarController(ApplicationDbContext context, ILogger<CalendarController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: Calendar/Index - Month view (default)
    public IActionResult Index(int? year, int? month)
    {
        var targetDate = new DateTime(year ?? DateTime.Now.Year, month ?? DateTime.Now.Month, 1);
        ViewData["CurrentDate"] = targetDate;
        ViewData["ViewType"] = "month";

        return View(targetDate);
    }

    // GET: Calendar/Week - Week view
    public IActionResult Week(DateTime? date)
    {
        var targetDate = date ?? DateTime.Now;
        ViewData["CurrentDate"] = targetDate;
        ViewData["ViewType"] = "week";

        return View("Index", targetDate);
    }

    // GET: Calendar/Day - Day view
    public IActionResult Day(DateTime? date)
    {
        var targetDate = date ?? DateTime.Now;
        ViewData["CurrentDate"] = targetDate;
        ViewData["ViewType"] = "day";

        return View("Index", targetDate);
    }

    // GET: Calendar/Agenda - List/Agenda view
    public IActionResult Agenda(DateTime? startDate, DateTime? endDate)
    {
        var start = startDate ?? DateTime.Now;
        var end = endDate ?? start.AddMonths(3);

        ViewData["StartDate"] = start;
        ViewData["EndDate"] = end;
        ViewData["ViewType"] = "agenda";

        return View("Index", start);
    }

    // GET: Calendar/GetEvents - API endpoint for calendar events (AJAX)
    [HttpGet]
    public async Task<IActionResult> GetEvents(DateTime? start, DateTime? end, string? category, string? status)
    {
        try
        {
            var startDate = start ?? DateTime.Now.AddMonths(-1);
            var endDate = end ?? DateTime.Now.AddMonths(2);

            var query = _context.CalendarEvents
                .Where(e => !e.IsDeleted)
                .Where(e => e.StartDate >= startDate && e.StartDate <= endDate)
                .Include(e => e.POAM)
                .Include(e => e.STP)
                .Include(e => e.Document)
                .AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(e => e.EventCategory == category);
            }

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(e => e.Status == status);
            }

            var events = await query
                .OrderBy(e => e.StartDate)
                .Select(e => new
                {
                    e.Id,
                    e.Title,
                    e.Description,
                    e.EventType,
                    e.EventCategory,
                    start = e.StartDate,
                    end = e.EndDate,
                    e.IsAllDay,
                    e.Status,
                    e.Priority,
                    e.Color,
                    e.Icon,
                    e.IsCompleted,
                    e.Location,
                    e.AssignedTo,
                    e.POAMId,
                    e.STPId,
                    e.DocumentId,
                    relatedTitle = e.POAMId.HasValue ? e.POAM!.Title :
                                  e.STPId.HasValue ? e.STP!.Title :
                                  e.DocumentId.HasValue ? e.Document!.DocumentTitle :
                                  null,
                    statusVariant = e.StatusBadgeVariant,
                    priorityVariant = e.PriorityBadgeVariant,
                    isOverdue = e.IsOverdue
                })
                .ToListAsync();

            return Json(new { success = true, events });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving calendar events");
            return Json(new { success = false, message = "An error occurred while retrieving events." });
        }
    }

    // POST: Calendar/CreateEvent - Create new calendar event
    // Only Admin, ISSM, ISSO can create events (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> CreateEvent(CalendarEvent calendarEvent)
    {
        try
        {
            var username = User.Identity?.Name ?? "Unknown";

            calendarEvent.CreatedBy = username;
            calendarEvent.CreatedDate = DateTime.UtcNow;
            calendarEvent.ModifiedBy = username;
            calendarEvent.ModifiedDate = DateTime.UtcNow;

            // Check if overdue
            if (calendarEvent.StartDate < DateTime.UtcNow && !calendarEvent.IsCompleted)
            {
                calendarEvent.Status = "Overdue";
            }

            _context.CalendarEvents.Add(calendarEvent);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Calendar event created: {Title} (ID: {Id}) by {User}",
                calendarEvent.Title, calendarEvent.Id, username);

            return Json(new
            {
                success = true,
                message = "Event created successfully.",
                eventId = calendarEvent.Id
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating calendar event");
            return Json(new { success = false, message = "An error occurred while creating the event." });
        }
    }

    // POST: Calendar/UpdateEvent - Update existing calendar event
    // Only Admin, ISSM, ISSO can update events (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> UpdateEvent(int id, CalendarEvent updatedEvent)
    {
        try
        {
            var existingEvent = await _context.CalendarEvents.FindAsync(id);

            if (existingEvent == null)
            {
                return Json(new { success = false, message = "Event not found." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            // Update properties
            existingEvent.Title = updatedEvent.Title;
            existingEvent.Description = updatedEvent.Description;
            existingEvent.EventType = updatedEvent.EventType;
            existingEvent.EventCategory = updatedEvent.EventCategory;
            existingEvent.StartDate = updatedEvent.StartDate;
            existingEvent.EndDate = updatedEvent.EndDate;
            existingEvent.IsAllDay = updatedEvent.IsAllDay;
            existingEvent.Status = updatedEvent.Status;
            existingEvent.Priority = updatedEvent.Priority;
            existingEvent.Color = updatedEvent.Color;
            existingEvent.Icon = updatedEvent.Icon;
            existingEvent.Location = updatedEvent.Location;
            existingEvent.MeetingUrl = updatedEvent.MeetingUrl;
            existingEvent.AssignedTo = updatedEvent.AssignedTo;
            existingEvent.Attendees = updatedEvent.Attendees;
            existingEvent.IsRecurring = updatedEvent.IsRecurring;
            existingEvent.RecurrencePattern = updatedEvent.RecurrencePattern;
            existingEvent.RecurrenceInterval = updatedEvent.RecurrenceInterval;
            existingEvent.RecurrenceEndDate = updatedEvent.RecurrenceEndDate;
            existingEvent.SendReminder = updatedEvent.SendReminder;
            existingEvent.ReminderDaysBefore = updatedEvent.ReminderDaysBefore;

            existingEvent.ModifiedBy = username;
            existingEvent.ModifiedDate = DateTime.UtcNow;

            // Check if overdue
            if (existingEvent.StartDate < DateTime.UtcNow && !existingEvent.IsCompleted)
            {
                existingEvent.Status = "Overdue";
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Calendar event updated: {Title} (ID: {Id}) by {User}",
                existingEvent.Title, existingEvent.Id, username);

            return Json(new
            {
                success = true,
                message = "Event updated successfully."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating calendar event ID: {Id}", id);
            return Json(new { success = false, message = "An error occurred while updating the event." });
        }
    }

    // POST: Calendar/CompleteEvent - Mark event as completed
    // Only Admin, ISSM, ISSO can complete events (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> CompleteEvent(int id, string? completionNotes)
    {
        try
        {
            var calendarEvent = await _context.CalendarEvents.FindAsync(id);

            if (calendarEvent == null)
            {
                return Json(new { success = false, message = "Event not found." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            calendarEvent.IsCompleted = true;
            calendarEvent.CompletedDate = DateTime.UtcNow;
            calendarEvent.CompletionNotes = completionNotes;
            calendarEvent.Status = "Completed";
            calendarEvent.ModifiedBy = username;
            calendarEvent.ModifiedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Calendar event completed: {Title} (ID: {Id}) by {User}",
                calendarEvent.Title, calendarEvent.Id, username);

            return Json(new
            {
                success = true,
                message = "Event marked as completed."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error completing calendar event ID: {Id}", id);
            return Json(new { success = false, message = "An error occurred while completing the event." });
        }
    }

    // POST: Calendar/DeleteEvent - Soft delete event
    // Only Admin, ISSM, ISSO can delete events (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> DeleteEvent(int id)
    {
        try
        {
            var calendarEvent = await _context.CalendarEvents.FindAsync(id);

            if (calendarEvent == null)
            {
                return Json(new { success = false, message = "Event not found." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            calendarEvent.IsDeleted = true;
            calendarEvent.DeletedDate = DateTime.UtcNow;
            calendarEvent.DeletedBy = username;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Calendar event deleted: {Title} (ID: {Id}) by {User}",
                calendarEvent.Title, calendarEvent.Id, username);

            return Json(new
            {
                success = true,
                message = "Event deleted successfully."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting calendar event ID: {Id}", id);
            return Json(new { success = false, message = "An error occurred while deleting the event." });
        }
    }

    // GET: Calendar/EventDetails - Get event details for modal
    [HttpGet]
    public async Task<IActionResult> EventDetails(int id)
    {
        try
        {
            var calendarEvent = await _context.CalendarEvents
                .Include(e => e.POAM)
                .Include(e => e.STP)
                .Include(e => e.Document)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (calendarEvent == null)
            {
                return Json(new { success = false, message = "Event not found." });
            }

            var eventDetails = new
            {
                Id = calendarEvent.Id,
                Title = calendarEvent.Title,
                Description = calendarEvent.Description,
                eventType = calendarEvent.EventType.ToString(),
                EventCategory = calendarEvent.EventCategory,
                startDate = calendarEvent.StartDate.ToString("yyyy-MM-dd"),
                startTime = calendarEvent.IsAllDay ? null : calendarEvent.StartDate.ToString("HH:mm"),
                endDate = calendarEvent.EndDate?.ToString("yyyy-MM-dd"),
                endTime = calendarEvent.EndDate.HasValue && !calendarEvent.IsAllDay ? calendarEvent.EndDate.Value.ToString("HH:mm") : null,
                IsAllDay = calendarEvent.IsAllDay,
                Status = calendarEvent.Status,
                Priority = calendarEvent.Priority,
                Color = calendarEvent.Color,
                Icon = calendarEvent.Icon,
                Location = calendarEvent.Location,
                MeetingUrl = calendarEvent.MeetingUrl,
                Resources = calendarEvent.Resources,
                AssignedTo = calendarEvent.AssignedTo,
                Attendees = calendarEvent.Attendees,
                IsRecurring = calendarEvent.IsRecurring,
                RecurrencePattern = calendarEvent.RecurrencePattern,
                RecurrenceInterval = calendarEvent.RecurrenceInterval,
                recurrenceEndDate = calendarEvent.RecurrenceEndDate?.ToString("yyyy-MM-dd"),
                SendReminder = calendarEvent.SendReminder,
                ReminderDaysBefore = calendarEvent.ReminderDaysBefore,
                IsCompleted = calendarEvent.IsCompleted,
                completedDate = calendarEvent.CompletedDate?.ToString("yyyy-MM-dd HH:mm"),
                CompletionNotes = calendarEvent.CompletionNotes,
                POAMId = calendarEvent.POAMId,
                STPId = calendarEvent.STPId,
                DocumentId = calendarEvent.DocumentId,
                relatedTitle = calendarEvent.POAMId.HasValue ? calendarEvent.POAM!.Title :
                              calendarEvent.STPId.HasValue ? calendarEvent.STP!.Title :
                              calendarEvent.DocumentId.HasValue ? calendarEvent.Document!.DocumentTitle :
                              null,
                relatedUrl = calendarEvent.POAMId.HasValue ? $"/POAM/Details/{calendarEvent.POAMId}" :
                            calendarEvent.STPId.HasValue ? $"/STP/Details/{calendarEvent.STPId}" :
                            calendarEvent.DocumentId.HasValue ? $"/DocumentCenter/Details/{calendarEvent.DocumentId}" :
                            null,
                createdBy = calendarEvent.CreatedBy,
                createdDate = calendarEvent.CreatedDate.ToString("yyyy-MM-dd HH:mm"),
                statusVariant = calendarEvent.StatusBadgeVariant,
                priorityVariant = calendarEvent.PriorityBadgeVariant,
                formattedDateRange = calendarEvent.FormattedDateRange,
                isOverdue = calendarEvent.IsOverdue
            };

            return Json(new { success = true, data = eventDetails });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving event details for ID: {Id}", id);
            return Json(new { success = false, message = "An error occurred while retrieving event details." });
        }
    }

    // GET: Calendar/MigrateExistingData - One-time migration to populate calendar with existing POAMs and STPs
    // Only Admin can run migrations
    [HttpGet]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> MigrateExistingData()
    {
        try
        {
            var username = User.Identity?.Name ?? "System";
            int poamEventsCreated = 0;
            int milestoneEventsCreated = 0;
            int stpEventsCreated = 0;

            // Migrate POAMs
            var poams = await _context.POAMs
                .Where(p => p.ScheduledCompletionDate.HasValue)
                .ToListAsync();

            foreach (var poam in poams)
            {
                // Check if calendar event already exists
                var existingEvent = await _context.CalendarEvents
                    .FirstOrDefaultAsync(e => e.POAMId == poam.Id && !e.IsDeleted);

                if (existingEvent == null)
                {
                    var calendarEvent = new CalendarEvent
                    {
                        Title = $"POAM Due: {poam.POAMNumber} - {poam.Title}",
                        Description = $"POAM: {poam.POAMNumber}\n{poam.WeaknessDescription}\n\nControl: {poam.ControlId}\nRisk: {poam.RiskLevel}",
                        EventType = CalendarEventType.POAMDueDate,
                        EventCategory = "POA&M",
                        StartDate = poam.ScheduledCompletionDate!.Value,
                        IsAllDay = true,
                        Status = poam.Status == "Done" ? "Completed" : "Scheduled",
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
                            "Critical" => "#dc2626",
                            "High" => "#ea580c",
                            "Medium" => "#f59e0b",
                            "Low" => "#3b82f6",
                            _ => "#3b82f6"
                        },
                        Icon = "alert-circle",
                        POAMId = poam.Id,
                        AssignedTo = poam.AssignedTo,
                        SendReminder = true,
                        ReminderDaysBefore = 7,
                        IsCompleted = poam.Status == "Done",
                        CreatedBy = username,
                        CreatedDate = DateTime.UtcNow,
                        ModifiedBy = username,
                        ModifiedDate = DateTime.UtcNow
                    };

                    _context.CalendarEvents.Add(calendarEvent);
                    poamEventsCreated++;
                }
            }

            // Migrate Milestones
            var milestones = await _context.Milestones
                .Where(m => m.ScheduledCompletionDate.HasValue && m.POAMId.HasValue)
                .Include(m => m.POAM)
                .ToListAsync();

            foreach (var milestone in milestones)
            {
                if (milestone.POAM == null)
                    continue;

                // Check if calendar event already exists (match by title pattern)
                var existingEvent = await _context.CalendarEvents
                    .FirstOrDefaultAsync(e => e.POAMId == milestone.POAMId &&
                                             e.EventType == CalendarEventType.POAMMilestone &&
                                             e.Title.Contains(milestone.Title) &&
                                             !e.IsDeleted);

                if (existingEvent == null)
                {
                    var calendarEvent = new CalendarEvent
                    {
                        Title = $"Milestone: {milestone.Title}",
                        Description = $"POAM: {milestone.POAM.POAMNumber}\nMilestone: {milestone.Title}\n{milestone.Description}",
                        EventType = CalendarEventType.POAMMilestone,
                        EventCategory = "POA&M",
                        StartDate = milestone.ScheduledCompletionDate!.Value,
                        IsAllDay = true,
                        Status = milestone.Status == "Done" ? "Completed" : "Scheduled",
                        Priority = milestone.Priority switch
                        {
                            1 => "Critical",
                            2 => "High",
                            3 => "Medium",
                            4 => "Low",
                            _ => "Medium"
                        },
                        Color = "#8b5cf6",
                        Icon = "flag",
                        POAMId = milestone.POAMId,
                        AssignedTo = milestone.AssignedTo,
                        SendReminder = true,
                        ReminderDaysBefore = 3,
                        IsCompleted = milestone.Status == "Done",
                        CreatedBy = username,
                        CreatedDate = DateTime.UtcNow,
                        ModifiedBy = username,
                        ModifiedDate = DateTime.UtcNow
                    };

                    _context.CalendarEvents.Add(calendarEvent);
                    milestoneEventsCreated++;
                }
            }

            // Migrate STPs
            var stps = await _context.SecurityTestPlans
                .Where(s => s.TestingPeriodStart.HasValue || s.TestingPeriodEnd.HasValue)
                .ToListAsync();

            foreach (var stp in stps)
            {
                // Check if calendar event already exists
                var existingEvent = await _context.CalendarEvents
                    .FirstOrDefaultAsync(e => e.STPId == stp.Id && !e.IsDeleted);

                if (existingEvent == null)
                {
                    var eventDate = stp.TestingPeriodStart ?? stp.TestingPeriodEnd!.Value;
                    var endDate = stp.TestingPeriodEnd;

                    var calendarEvent = new CalendarEvent
                    {
                        Title = $"STP: {stp.STPNumber} - {stp.Title}",
                        Description = $"Security Test Plan: {stp.STPNumber}\n{stp.TestObjective}\n\nEnvironment: {stp.TestEnvironment}",
                        EventType = CalendarEventType.STPScheduled,
                        EventCategory = "STP",
                        StartDate = eventDate,
                        EndDate = endDate,
                        IsAllDay = true,
                        Status = stp.Status == "Done" ? "Completed" : "Scheduled",
                        Priority = "High",
                        Color = "#10b981",
                        Icon = "clipboard-check",
                        STPId = stp.Id,
                        SendReminder = true,
                        ReminderDaysBefore = 7,
                        IsCompleted = stp.Status == "Done",
                        CreatedBy = username,
                        CreatedDate = DateTime.UtcNow,
                        ModifiedBy = username,
                        ModifiedDate = DateTime.UtcNow
                    };

                    _context.CalendarEvents.Add(calendarEvent);
                    stpEventsCreated++;
                }
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Calendar migration completed: {POAMs} POAM events, {Milestones} milestone events, {STPs} STP events created by {User}",
                poamEventsCreated, milestoneEventsCreated, stpEventsCreated, username);

            TempData["SuccessMessage"] = $"Calendar migration completed successfully! Created {poamEventsCreated} POAM events, {milestoneEventsCreated} milestone events, and {stpEventsCreated} STP events.";
            return RedirectToAction("Index");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during calendar migration");
            TempData["ErrorMessage"] = "An error occurred during calendar migration. Please check the logs.";
            return RedirectToAction("Index");
        }
    }
}
