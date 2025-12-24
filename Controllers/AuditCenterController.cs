using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

[Authorize(Roles = $"{Roles.Admin},{Roles.ISSM},{Roles.ISSO},{Roles.Auditor}")]
public class AuditCenterController : Controller
{
    private readonly ApplicationDbContext _context;

    public AuditCenterController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: AuditCenter - Dashboard view
    public async Task<IActionResult> Index()
    {
        var allEvents = await _context.AuditEvents.ToListAsync();

        // Calculate overall statistics
        var viewModel = new AuditCenterDashboardViewModel
        {
            TotalEvents = allEvents.Count,
            CriticalEvents = allEvents.Count(e => e.Severity == EventSeverity.Critical),
            HighEvents = allEvents.Count(e => e.Severity == EventSeverity.High),
            MediumEvents = allEvents.Count(e => e.Severity == EventSeverity.Medium),
            LowEvents = allEvents.Count(e => e.Severity == EventSeverity.Low),
            SuccessfulEvents = allEvents.Count(e => e.IsSuccess),
            FailedEvents = allEvents.Count(e => !e.IsSuccess),
            LastEntryDate = allEvents.Any() ? allEvents.Max(e => e.EventDate) : (DateTime?)null
        };

        // Calculate category-specific statistics
        foreach (AuditEventCategory category in Enum.GetValues(typeof(AuditEventCategory)))
        {
            var categoryEvents = allEvents.Where(e => e.Category == category).ToList();

            viewModel.CategoryStats.Add(new CategoryStatistics
            {
                Category = category,
                CategoryName = AuditCategoryHelper.GetCategoryDisplayName(category),
                EventCount = categoryEvents.Count,
                CriticalCount = categoryEvents.Count(e => e.Severity == EventSeverity.Critical),
                HighCount = categoryEvents.Count(e => e.Severity == EventSeverity.High),
                LastEntryDate = categoryEvents.Any() ? categoryEvents.Max(e => e.EventDate) : (DateTime?)null,
                IconName = AuditCategoryHelper.GetCategoryIcon(category)
            });
        }

        return View(viewModel);
    }

    // GET: AuditCenter/Category/{category} - Category sheet view
    public async Task<IActionResult> Category(
        AuditEventCategory category,
        string? searchTerm,
        EventSeverity? severity,
        bool? isSuccess,
        DateTime? startDate,
        DateTime? endDate,
        int page = 1,
        int pageSize = 25)
    {
        var query = _context.AuditEvents
            .Where(e => e.Category == category)
            .AsQueryable();

        // Apply filters
        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(e =>
                e.Description.Contains(searchTerm) ||
                e.User.Contains(searchTerm) ||
                e.Source.Contains(searchTerm) ||
                (e.Resource != null && e.Resource.Contains(searchTerm)));
        }

        if (severity.HasValue)
        {
            query = query.Where(e => e.Severity == severity.Value);
        }

        if (isSuccess.HasValue)
        {
            query = query.Where(e => e.IsSuccess == isSuccess.Value);
        }

        if (startDate.HasValue)
        {
            query = query.Where(e => e.EventDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            // Include the entire end date (up to 23:59:59)
            var endOfDay = endDate.Value.Date.AddDays(1).AddSeconds(-1);
            query = query.Where(e => e.EventDate <= endOfDay);
        }

        // Get total count for pagination
        var totalCount = await query.CountAsync();

        // Get events for current page
        var events = await query
            .OrderByDescending(e => e.EventDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Calculate category statistics
        var allCategoryEvents = await _context.AuditEvents
            .Where(e => e.Category == category)
            .ToListAsync();

        var viewModel = new AuditCategoryViewModel
        {
            Category = category,
            CategoryName = AuditCategoryHelper.GetCategoryDisplayName(category),
            CategoryDescription = AuditCategoryHelper.GetCategoryDescription(category),
            Events = events,
            TotalCount = totalCount,
            SearchTerm = searchTerm,
            SeverityFilter = severity,
            SuccessFilter = isSuccess,
            StartDate = startDate,
            EndDate = endDate,
            CurrentPage = page,
            PageSize = pageSize,
            CriticalCount = allCategoryEvents.Count(e => e.Severity == EventSeverity.Critical),
            HighCount = allCategoryEvents.Count(e => e.Severity == EventSeverity.High),
            MediumCount = allCategoryEvents.Count(e => e.Severity == EventSeverity.Medium),
            LowCount = allCategoryEvents.Count(e => e.Severity == EventSeverity.Low),
            SuccessCount = allCategoryEvents.Count(e => e.IsSuccess),
            FailureCount = allCategoryEvents.Count(e => !e.IsSuccess)
        };

        return View(viewModel);
    }

    // GET: AuditCenter/CreateModal/{category} - Return partial view for modal
    // Only Admin, ISSM, ISSO can access create modal (Auditor is read-only)
    [Authorize(Roles = Roles.AuditWriteRoles)]
    public IActionResult CreateModal(AuditEventCategory category)
    {
        var auditEvent = new AuditEvent
        {
            Category = category,
            EventDate = DateTime.Now
        };

        ViewData["Category"] = category;
        ViewData["CategoryName"] = AuditCategoryHelper.GetCategoryDisplayName(category);

        return PartialView("_CreateEventModal", auditEvent);
    }

    // POST: AuditCenter/Create
    // Only Admin, ISSM, ISSO can create audit events (Auditor is read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AuditWriteRoles)]
    public async Task<IActionResult> Create(AuditEvent auditEvent)
    {
        if (ModelState.IsValid)
        {
            auditEvent.CreatedBy = User.Identity?.Name ?? "Unknown";
            auditEvent.CreatedDate = DateTime.UtcNow;
            auditEvent.ModifiedBy = auditEvent.CreatedBy;
            auditEvent.ModifiedDate = DateTime.UtcNow;

            _context.AuditEvents.Add(auditEvent);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Audit event created successfully" });
        }

        return Json(new { success = false, message = "Failed to create audit event", errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });
    }

    // GET: AuditCenter/DetailsModal/{id} - Return partial view for modal
    public async Task<IActionResult> DetailsModal(int id)
    {
        var auditEvent = await _context.AuditEvents.FindAsync(id);
        if (auditEvent == null)
        {
            return NotFound();
        }

        return PartialView("_DetailsModal", auditEvent);
    }

    // GET: AuditCenter/EditModal/{id} - Return partial view for modal
    // Only Admin, ISSM, ISSO can access edit modal (Auditor is read-only)
    [Authorize(Roles = Roles.AuditWriteRoles)]
    public async Task<IActionResult> EditModal(int id)
    {
        var auditEvent = await _context.AuditEvents.FindAsync(id);
        if (auditEvent == null)
        {
            return NotFound();
        }

        ViewData["CategoryName"] = AuditCategoryHelper.GetCategoryDisplayName(auditEvent.Category);

        return PartialView("_EditEventModal", auditEvent);
    }

    // POST: AuditCenter/Edit/{id}
    // Only Admin, ISSM, ISSO can edit audit events (Auditor is read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AuditWriteRoles)]
    public async Task<IActionResult> Edit(int id, AuditEvent auditEvent)
    {
        if (id != auditEvent.Id)
        {
            return Json(new { success = false, message = "Invalid audit event ID" });
        }

        if (ModelState.IsValid)
        {
            try
            {
                var existingEvent = await _context.AuditEvents.FindAsync(id);
                if (existingEvent == null)
                {
                    return Json(new { success = false, message = "Audit event not found" });
                }

                // Update properties
                existingEvent.EventDate = auditEvent.EventDate;
                existingEvent.Source = auditEvent.Source;
                existingEvent.Description = auditEvent.Description;
                existingEvent.User = auditEvent.User;
                existingEvent.Resource = auditEvent.Resource;
                existingEvent.IsSuccess = auditEvent.IsSuccess;
                existingEvent.Severity = auditEvent.Severity;
                existingEvent.IpAddress = auditEvent.IpAddress;
                existingEvent.HostName = auditEvent.HostName;
                existingEvent.Command = auditEvent.Command;
                existingEvent.OldValue = auditEvent.OldValue;
                existingEvent.NewValue = auditEvent.NewValue;
                existingEvent.ImpactNotes = auditEvent.ImpactNotes;
                existingEvent.RemediationNotes = auditEvent.RemediationNotes;
                existingEvent.FollowUpRequired = auditEvent.FollowUpRequired;
                existingEvent.ModifiedBy = User.Identity?.Name ?? "Unknown";
                existingEvent.ModifiedDate = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Audit event updated successfully" });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!AuditEventExists(auditEvent.Id))
                {
                    return Json(new { success = false, message = "Audit event not found" });
                }
                else
                {
                    throw;
                }
            }
        }

        return Json(new { success = false, message = "Failed to update audit event", errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });
    }

    // POST: AuditCenter/Delete/{id}
    // Only Admin, ISSM, ISSO can delete audit events (Auditor is read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.AuditWriteRoles)]
    public async Task<IActionResult> Delete(int id)
    {
        var auditEvent = await _context.AuditEvents.FindAsync(id);
        if (auditEvent == null)
        {
            return Json(new { success = false, message = "Audit event not found" });
        }

        _context.AuditEvents.Remove(auditEvent);
        await _context.SaveChangesAsync();

        return Json(new { success = true, message = "Audit event deleted successfully" });
    }

    // GET: AuditCenter/ExportCsv/{category}
    public async Task<IActionResult> ExportCsv(AuditEventCategory? category)
    {
        var query = _context.AuditEvents.AsQueryable();

        if (category.HasValue)
        {
            query = query.Where(e => e.Category == category.Value);
        }

        var events = await query.OrderByDescending(e => e.EventDate).ToListAsync();

        var csv = new System.Text.StringBuilder();
        csv.AppendLine("Category,Event Date,Source,User,Description,Resource,Severity,Status,Impact Notes,Remediation Notes,Created By,Created Date");

        foreach (var evt in events)
        {
            csv.AppendLine($"\"{AuditCategoryHelper.GetCategoryDisplayName(evt.Category)}\",\"{evt.EventDate:yyyy-MM-dd HH:mm:ss}\",\"{evt.Source}\",\"{evt.User}\",\"{evt.Description.Replace("\"", "\"\"")}\",\"{evt.Resource}\",\"{evt.Severity}\",\"{(evt.IsSuccess ? "Success" : "Failure")}\",\"{evt.ImpactNotes?.Replace("\"", "\"\"")}\",\"{evt.RemediationNotes?.Replace("\"", "\"\"")}\",\"{evt.CreatedBy}\",\"{evt.CreatedDate:yyyy-MM-dd HH:mm:ss}\"");
        }

        var fileName = category.HasValue
            ? $"AuditEvents_{AuditCategoryHelper.GetCategoryDisplayName(category.Value)}_{DateTime.Now:yyyyMMdd}.csv"
            : $"AuditEvents_All_{DateTime.Now:yyyyMMdd}.csv";

        return File(System.Text.Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", fileName);
    }

    private bool AuditEventExists(int id)
    {
        return _context.AuditEvents.Any(e => e.Id == id);
    }
}
