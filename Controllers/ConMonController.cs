using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Compliance_Tracker.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers;

[Authorize]
public class ConMonController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ConMonController> _logger;

    public ConMonController(ApplicationDbContext context, ILogger<ConMonController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: ConMon/Index - Dashboard view
    public async Task<IActionResult> Index(int? siteId)
    {
        var sites = await _context.Sites.OrderBy(s => s.Name).ToListAsync();
        ViewBag.Sites = sites;

        // If no site selected, use first site or show empty
        if (!siteId.HasValue && sites.Any())
        {
            siteId = sites.First().Id;
        }

        ViewBag.SelectedSiteId = siteId;

        if (siteId.HasValue)
        {
            var strategy = await _context.ConMonStrategies
                .Include(s => s.Site)
                .Include(s => s.Requirements)
                    .ThenInclude(r => r.Activities)
                .FirstOrDefaultAsync(s => s.SiteId == siteId.Value && !s.IsDeleted);

            return View(strategy);
        }

        return View(null);
    }

    // GET: ConMon/CreateStrategy
    public async Task<IActionResult> CreateStrategy(int siteId)
    {
        var site = await _context.Sites.FindAsync(siteId);
        if (site == null)
        {
            return NotFound();
        }

        // Check if strategy already exists for this site
        var existingStrategy = await _context.ConMonStrategies
            .FirstOrDefaultAsync(s => s.SiteId == siteId && !s.IsDeleted);

        if (existingStrategy != null)
        {
            return RedirectToAction(nameof(EditStrategy), new { id = existingStrategy.Id });
        }

        var strategy = new ConMonStrategy
        {
            SiteId = siteId,
            EffectiveDate = DateTime.UtcNow,
            ReviewDate = DateTime.UtcNow.AddYears(1),
            Objective = "Implement a continuous monitoring program that provides ongoing awareness of information security, vulnerabilities, and threats to support organizational risk management decisions.",
            Scope = "This continuous monitoring strategy applies to all information systems and components within the authorization boundary.",
            Methodology = "Continuous monitoring will be performed through a combination of automated tools, periodic assessments, and manual reviews.",
            Roles = "ISSM: Strategy oversight and approval\nISSO: Day-to-day monitoring operations\nSystem Administrators: Execute monitoring activities\nAuditors: Independent verification"
        };

        ViewBag.Site = site;
        return View(strategy);
    }

    // POST: ConMon/CreateStrategy
    // Only Admin, ISSM, ISSO can create strategies (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> CreateStrategy(ConMonStrategy strategy)
    {
        try
        {
            var username = User.Identity?.Name ?? "Unknown";

            strategy.CreatedBy = username;
            strategy.CreatedDate = DateTime.UtcNow;
            strategy.ModifiedBy = username;
            strategy.ModifiedDate = DateTime.UtcNow;

            _context.ConMonStrategies.Add(strategy);
            await _context.SaveChangesAsync();

            _logger.LogInformation("ConMon Strategy created for Site {SiteId} by {User}", strategy.SiteId, username);

            TempData["SuccessMessage"] = "Continuous Monitoring Strategy created successfully.";
            return RedirectToAction(nameof(Index), new { siteId = strategy.SiteId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating ConMon Strategy");
            ModelState.AddModelError("", "An error occurred while creating the strategy.");

            var site = await _context.Sites.FindAsync(strategy.SiteId);
            ViewBag.Site = site;
            return View(strategy);
        }
    }

    // GET: ConMon/EditStrategy
    public async Task<IActionResult> EditStrategy(int id)
    {
        var strategy = await _context.ConMonStrategies
            .Include(s => s.Site)
            .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

        if (strategy == null)
        {
            return NotFound();
        }

        ViewBag.Site = strategy.Site;
        return View(strategy);
    }

    // POST: ConMon/EditStrategy
    // Only Admin, ISSM, ISSO can edit strategies (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> EditStrategy(int id, ConMonStrategy updatedStrategy)
    {
        try
        {
            var strategy = await _context.ConMonStrategies.FindAsync(id);
            if (strategy == null)
            {
                return NotFound();
            }

            var username = User.Identity?.Name ?? "Unknown";

            // Update properties
            strategy.StrategyName = updatedStrategy.StrategyName;
            strategy.Version = updatedStrategy.Version;
            strategy.EffectiveDate = updatedStrategy.EffectiveDate;
            strategy.ReviewDate = updatedStrategy.ReviewDate;
            strategy.Status = updatedStrategy.Status;
            strategy.Objective = updatedStrategy.Objective;
            strategy.Scope = updatedStrategy.Scope;
            strategy.Methodology = updatedStrategy.Methodology;
            strategy.Roles = updatedStrategy.Roles;
            strategy.DefaultAssessmentFrequencyDays = updatedStrategy.DefaultAssessmentFrequencyDays;
            strategy.DefaultVulnScanFrequencyDays = updatedStrategy.DefaultVulnScanFrequencyDays;
            strategy.DefaultReviewFrequencyDays = updatedStrategy.DefaultReviewFrequencyDays;
            strategy.DaysPriorToAlert = updatedStrategy.DaysPriorToAlert;
            strategy.AutoCreateCalendarEvents = updatedStrategy.AutoCreateCalendarEvents;
            strategy.ModifiedBy = username;
            strategy.ModifiedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("ConMon Strategy {Id} updated by {User}", id, username);

            TempData["SuccessMessage"] = "Continuous Monitoring Strategy updated successfully.";
            return RedirectToAction(nameof(Index), new { siteId = strategy.SiteId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating ConMon Strategy {Id}", id);
            ModelState.AddModelError("", "An error occurred while updating the strategy.");

            var site = await _context.Sites.FindAsync(updatedStrategy.SiteId);
            ViewBag.Site = site;
            return View(updatedStrategy);
        }
    }

    // POST: ConMon/ApproveStrategy
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,ISSM")]
    public async Task<IActionResult> ApproveStrategy(int id, string? approvalComments)
    {
        try
        {
            var strategy = await _context.ConMonStrategies.FindAsync(id);
            if (strategy == null)
            {
                return Json(new { success = false, message = "Strategy not found." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            strategy.Status = "Approved";
            strategy.ApprovedBy = username;
            strategy.ApprovalDate = DateTime.UtcNow;
            strategy.ApprovalComments = approvalComments;
            strategy.ModifiedBy = username;
            strategy.ModifiedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("ConMon Strategy {Id} approved by {User}", id, username);

            return Json(new { success = true, message = "Strategy approved successfully." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error approving ConMon Strategy {Id}", id);
            return Json(new { success = false, message = "An error occurred while approving the strategy." });
        }
    }

    // POST: ConMon/ActivateStrategy
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,ISSM")]
    public async Task<IActionResult> ActivateStrategy(int id)
    {
        try
        {
            var strategy = await _context.ConMonStrategies.FindAsync(id);
            if (strategy == null)
            {
                return Json(new { success = false, message = "Strategy not found." });
            }

            if (strategy.Status != "Approved")
            {
                return Json(new { success = false, message = "Strategy must be approved before activation." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            strategy.Status = "Active";
            strategy.ModifiedBy = username;
            strategy.ModifiedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("ConMon Strategy {Id} activated by {User}", id, username);

            return Json(new { success = true, message = "Strategy activated successfully." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error activating ConMon Strategy {Id}", id);
            return Json(new { success = false, message = "An error occurred while activating the strategy." });
        }
    }

    // POST: ConMon/DeleteStrategy
    // Only Admin, ISSM, ISSO can delete strategies (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> DeleteStrategy(int id)
    {
        try
        {
            var strategy = await _context.ConMonStrategies
                .Include(s => s.Requirements)
                    .ThenInclude(r => r.Activities)
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

            if (strategy == null)
            {
                return Json(new { success = false, message = "Strategy not found." });
            }

            // Only allow deletion of Draft strategies, or if user is Admin/ISSM
            var isAuthorized = User.IsInRole("Admin") || User.IsInRole("ISSM") || strategy.Status == "Draft";
            if (!isAuthorized)
            {
                return Json(new { success = false, message = "Only Admin or ISSM can delete approved/active strategies." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            // Soft delete the strategy and all related data
            strategy.IsDeleted = true;
            strategy.DeletedDate = DateTime.UtcNow;
            strategy.DeletedBy = username;

            // Soft delete all requirements
            foreach (var requirement in strategy.Requirements)
            {
                requirement.IsDeleted = true;
                requirement.DeletedDate = DateTime.UtcNow;
                requirement.DeletedBy = username;

                // Soft delete all activities
                foreach (var activity in requirement.Activities)
                {
                    activity.IsDeleted = true;
                    activity.DeletedDate = DateTime.UtcNow;
                    activity.DeletedBy = username;
                }
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("ConMon Strategy {Id} and all related data deleted by {User}", id, username);

            return Json(new { success = true, message = "Strategy deleted successfully." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting ConMon Strategy {Id}", id);
            return Json(new { success = false, message = "An error occurred while deleting the strategy." });
        }
    }

    // GET: ConMon/Requirements
    public async Task<IActionResult> Requirements(int strategyId)
    {
        var strategy = await _context.ConMonStrategies
            .Include(s => s.Site)
            .Include(s => s.Requirements)
                .ThenInclude(r => r.Activities)
            .FirstOrDefaultAsync(s => s.Id == strategyId && !s.IsDeleted);

        if (strategy == null)
        {
            return NotFound();
        }

        return View(strategy);
    }

    // GET: ConMon/CreateRequirement
    public async Task<IActionResult> CreateRequirement(int strategyId)
    {
        var strategy = await _context.ConMonStrategies
            .Include(s => s.Site)
            .FirstOrDefaultAsync(s => s.Id == strategyId && !s.IsDeleted);

        if (strategy == null)
        {
            return NotFound();
        }

        var requirement = new ConMonRequirement
        {
            ConMonStrategyId = strategyId,
            StartDate = DateTime.UtcNow,
            FrequencyIntervalDays = strategy.DefaultReviewFrequencyDays
        };

        ViewBag.Strategy = strategy;
        return View(requirement);
    }

    // POST: ConMon/CreateRequirement
    // Only Admin, ISSM, ISSO can create requirements (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> CreateRequirement(ConMonRequirement requirement)
    {
        try
        {
            var username = User.Identity?.Name ?? "Unknown";

            requirement.CreatedBy = username;
            requirement.CreatedDate = DateTime.UtcNow;
            requirement.ModifiedBy = username;
            requirement.ModifiedDate = DateTime.UtcNow;

            // Calculate next due date based on frequency
            if (requirement.StartDate.HasValue)
            {
                requirement.NextDueDate = CalculateNextDueDate(requirement.StartDate.Value, requirement.Frequency, requirement.FrequencyIntervalDays);
            }

            _context.ConMonRequirements.Add(requirement);
            await _context.SaveChangesAsync();

            _logger.LogInformation("ConMon Requirement {RequirementName} created for Strategy {StrategyId} by {User}",
                requirement.RequirementName, requirement.ConMonStrategyId, username);

            // Auto-create calendar event if enabled
            if (requirement.AutoCreateCalendarEvent && requirement.NextDueDate.HasValue)
            {
                await CreateCalendarEventForRequirement(requirement);
            }

            TempData["SuccessMessage"] = "Monitoring Requirement created successfully.";
            return RedirectToAction(nameof(Requirements), new { strategyId = requirement.ConMonStrategyId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating ConMon Requirement");
            ModelState.AddModelError("", "An error occurred while creating the requirement.");

            var strategy = await _context.ConMonStrategies
                .Include(s => s.Site)
                .FirstOrDefaultAsync(s => s.Id == requirement.ConMonStrategyId);
            ViewBag.Strategy = strategy;
            return View(requirement);
        }
    }

    // GET: ConMon/EditRequirement
    public async Task<IActionResult> EditRequirement(int id)
    {
        var requirement = await _context.ConMonRequirements
            .Include(r => r.ConMonStrategy)
                .ThenInclude(s => s!.Site)
            .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);

        if (requirement == null)
        {
            return NotFound();
        }

        ViewBag.Strategy = requirement.ConMonStrategy;
        return View(requirement);
    }

    // POST: ConMon/EditRequirement
    // Only Admin, ISSM, ISSO can edit requirements (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> EditRequirement(int id, ConMonRequirement updatedRequirement)
    {
        try
        {
            var requirement = await _context.ConMonRequirements.FindAsync(id);
            if (requirement == null)
            {
                return NotFound();
            }

            var username = User.Identity?.Name ?? "Unknown";

            // Update properties
            requirement.ControlId = updatedRequirement.ControlId;
            requirement.CCINumber = updatedRequirement.CCINumber;
            requirement.RequirementName = updatedRequirement.RequirementName;
            requirement.RequirementDescription = updatedRequirement.RequirementDescription;
            requirement.MonitoringType = updatedRequirement.MonitoringType;
            requirement.AssessmentMethod = updatedRequirement.AssessmentMethod;
            requirement.Frequency = updatedRequirement.Frequency;
            requirement.FrequencyIntervalDays = updatedRequirement.FrequencyIntervalDays;
            requirement.StartDate = updatedRequirement.StartDate;
            requirement.IsContinuous = updatedRequirement.IsContinuous;
            requirement.IsEventTriggered = updatedRequirement.IsEventTriggered;
            requirement.TriggerConditions = updatedRequirement.TriggerConditions;
            requirement.RequiredEvidenceTypes = updatedRequirement.RequiredEvidenceTypes;
            requirement.RequiresEvidence = updatedRequirement.RequiresEvidence;
            requirement.MinimumEvidenceCount = updatedRequirement.MinimumEvidenceCount;
            requirement.AssignedTo = updatedRequirement.AssignedTo;
            requirement.ResponsibleRole = updatedRequirement.ResponsibleRole;
            requirement.AutoCreateCalendarEvent = updatedRequirement.AutoCreateCalendarEvent;
            requirement.CalendarEventType = updatedRequirement.CalendarEventType;
            requirement.CalendarEventColor = updatedRequirement.CalendarEventColor;
            requirement.ReminderDaysBefore = updatedRequirement.ReminderDaysBefore;
            requirement.Priority = updatedRequirement.Priority;
            requirement.IsMandatory = updatedRequirement.IsMandatory;
            requirement.IsActive = updatedRequirement.IsActive;
            requirement.Status = updatedRequirement.Status;
            requirement.ModifiedBy = username;
            requirement.ModifiedDate = DateTime.UtcNow;

            // Recalculate next due date if frequency changed
            if (requirement.StartDate.HasValue)
            {
                requirement.NextDueDate = CalculateNextDueDate(requirement.StartDate.Value, requirement.Frequency, requirement.FrequencyIntervalDays);
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("ConMon Requirement {Id} updated by {User}", id, username);

            TempData["SuccessMessage"] = "Monitoring Requirement updated successfully.";
            return RedirectToAction(nameof(Requirements), new { strategyId = requirement.ConMonStrategyId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating ConMon Requirement {Id}", id);
            ModelState.AddModelError("", "An error occurred while updating the requirement.");

            var strategy = await _context.ConMonStrategies
                .Include(s => s.Site)
                .FirstOrDefaultAsync(s => s.Id == updatedRequirement.ConMonStrategyId);
            ViewBag.Strategy = strategy;
            return View(updatedRequirement);
        }
    }

    // POST: ConMon/DeleteRequirement
    // Only Admin, ISSM, ISSO can delete requirements (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> DeleteRequirement(int id)
    {
        try
        {
            var requirement = await _context.ConMonRequirements.FindAsync(id);
            if (requirement == null)
            {
                return Json(new { success = false, message = "Requirement not found." });
            }

            var username = User.Identity?.Name ?? "Unknown";
            var strategyId = requirement.ConMonStrategyId;

            requirement.IsDeleted = true;
            requirement.DeletedDate = DateTime.UtcNow;
            requirement.DeletedBy = username;

            await _context.SaveChangesAsync();

            _logger.LogInformation("ConMon Requirement {Id} deleted by {User}", id, username);

            return Json(new { success = true, message = "Requirement deleted successfully.", strategyId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting ConMon Requirement {Id}", id);
            return Json(new { success = false, message = "An error occurred while deleting the requirement." });
        }
    }

    // GET: ConMon/Activities
    public async Task<IActionResult> Activities(int requirementId)
    {
        var requirement = await _context.ConMonRequirements
            .Include(r => r.ConMonStrategy)
                .ThenInclude(s => s!.Site)
            .Include(r => r.Activities.Where(a => !a.IsDeleted))
                .ThenInclude(a => a.CalendarEvent)
            .Include(r => r.Activities.Where(a => !a.IsDeleted))
                .ThenInclude(a => a.POAM)
            .FirstOrDefaultAsync(r => r.Id == requirementId && !r.IsDeleted);

        if (requirement == null)
        {
            return NotFound();
        }

        return View(requirement);
    }

    // POST: ConMon/CompleteActivity
    // Only Admin, ISSM, ISSO can complete activities (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> CompleteActivity(int activityId, string result, string? findings, string? notes, string? evidenceIds, bool createPOAM = false)
    {
        try
        {
            var activity = await _context.ConMonActivities
                .Include(a => a.ConMonRequirement)
                .FirstOrDefaultAsync(a => a.Id == activityId && !a.IsDeleted);

            if (activity == null)
            {
                return Json(new { success = false, message = "Activity not found." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            activity.Status = "Completed";
            activity.CompletedDate = DateTime.UtcNow;
            activity.CompletedBy = username;
            activity.Result = result;
            activity.Findings = findings;
            activity.Notes = notes;
            activity.EvidenceIds = evidenceIds;
            activity.EvidenceCount = string.IsNullOrEmpty(evidenceIds) ? 0 : evidenceIds.Split(',').Length;
            activity.IssuesIdentified = result == "Fail" || result == "Partial";

            // Calculate days overdue if late
            if (activity.ScheduledDate < DateTime.UtcNow)
            {
                activity.DaysOverdue = (int)(DateTime.UtcNow - activity.ScheduledDate).TotalDays;
            }

            activity.ModifiedBy = username;
            activity.ModifiedDate = DateTime.UtcNow;

            // Update requirement metrics
            var requirement = activity.ConMonRequirement;
            if (requirement != null)
            {
                requirement.CompletionCount++;
                requirement.LastCompletedDate = DateTime.UtcNow;
                requirement.LastCompletedBy = username;

                if (activity.DaysOverdue > 0)
                {
                    requirement.OverdueCount++;
                }

                // Calculate next due date
                requirement.NextDueDate = CalculateNextDueDate(DateTime.UtcNow, requirement.Frequency, requirement.FrequencyIntervalDays);
                requirement.ModifiedDate = DateTime.UtcNow;
                requirement.ModifiedBy = username;
            }

            // Mark calendar event as completed if linked
            if (activity.CalendarEventId.HasValue)
            {
                var calendarEvent = await _context.CalendarEvents.FindAsync(activity.CalendarEventId.Value);
                if (calendarEvent != null)
                {
                    calendarEvent.IsCompleted = true;
                    calendarEvent.CompletedDate = DateTime.UtcNow;
                    calendarEvent.Status = "Completed";
                    calendarEvent.CompletionNotes = notes;
                }
            }

            await _context.SaveChangesAsync();

            // Create next activity if recurring
            if (requirement != null && !requirement.IsContinuous && requirement.NextDueDate.HasValue)
            {
                await CreateNextActivity(requirement);
            }

            _logger.LogInformation("ConMon Activity {Id} completed by {User} with result {Result}", activityId, username, result);

            return Json(new {
                success = true,
                message = "Activity completed successfully.",
                nextDueDate = requirement?.NextDueDate?.ToString("yyyy-MM-dd")
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error completing ConMon Activity {Id}", activityId);
            return Json(new { success = false, message = "An error occurred while completing the activity." });
        }
    }

    // GET: ConMon/GetTemplates - Get pre-defined requirement templates
    [HttpGet]
    public IActionResult GetTemplates()
    {
        var templates = GetRequirementTemplates();
        return Json(templates);
    }

    // POST: ConMon/CreateFromTemplate
    // Only Admin, ISSM, ISSO can create from template (Auditor and Engineer are read-only)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.ComplianceWriteRoles)]
    public async Task<IActionResult> CreateFromTemplate(int strategyId, string templateName)
    {
        try
        {
            var strategy = await _context.ConMonStrategies.FindAsync(strategyId);
            if (strategy == null)
            {
                return Json(new { success = false, message = "Strategy not found." });
            }

            var templates = GetRequirementTemplates();
            var template = templates.FirstOrDefault(t => t.ControlId == templateName);

            if (template == null)
            {
                return Json(new { success = false, message = "Template not found." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            var requirement = new ConMonRequirement
            {
                ConMonStrategyId = strategyId,
                ControlId = template.ControlId,
                RequirementName = template.RequirementName,
                RequirementDescription = template.RequirementDescription,
                MonitoringType = template.MonitoringType,
                AssessmentMethod = template.AssessmentMethod,
                Frequency = template.Frequency,
                FrequencyIntervalDays = template.FrequencyIntervalDays,
                StartDate = DateTime.UtcNow,
                RequiredEvidenceTypes = template.RequiredEvidenceTypes,
                Priority = template.Priority,
                CreatedBy = username,
                CreatedDate = DateTime.UtcNow,
                ModifiedBy = username,
                ModifiedDate = DateTime.UtcNow
            };

            requirement.NextDueDate = CalculateNextDueDate(DateTime.UtcNow, requirement.Frequency, requirement.FrequencyIntervalDays);

            _context.ConMonRequirements.Add(requirement);
            await _context.SaveChangesAsync();

            // Auto-create calendar event if enabled in strategy
            if (strategy.AutoCreateCalendarEvents && requirement.NextDueDate.HasValue)
            {
                await CreateCalendarEventForRequirement(requirement);
            }

            _logger.LogInformation("ConMon Requirement created from template {TemplateControlId} for Strategy {StrategyId} by {User}",
                templateName, strategyId, username);

            return Json(new {
                success = true,
                message = "Requirement created from template successfully.",
                requirementId = requirement.Id
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating requirement from template");
            return Json(new { success = false, message = "An error occurred while creating the requirement." });
        }
    }

    // Helper Methods

    private DateTime CalculateNextDueDate(DateTime fromDate, MonitoringFrequency frequency, int intervalDays)
    {
        return frequency switch
        {
            MonitoringFrequency.Daily => fromDate.AddDays(1),
            MonitoringFrequency.Weekly => fromDate.AddDays(7),
            MonitoringFrequency.Monthly => fromDate.AddMonths(1),
            MonitoringFrequency.Quarterly => fromDate.AddMonths(3),
            MonitoringFrequency.SemiAnnual => fromDate.AddMonths(6),
            MonitoringFrequency.Annual => fromDate.AddYears(1),
            MonitoringFrequency.Biennial => fromDate.AddYears(2),
            MonitoringFrequency.Triennial => fromDate.AddYears(3),
            MonitoringFrequency.Custom => fromDate.AddDays(intervalDays),
            _ => fromDate.AddMonths(3) // Default to quarterly
        };
    }

    private async Task CreateCalendarEventForRequirement(ConMonRequirement requirement)
    {
        if (!requirement.NextDueDate.HasValue)
            return;

        var username = User.Identity?.Name ?? "Unknown";

        // Create activity first
        var activity = new ConMonActivity
        {
            ConMonRequirementId = requirement.Id,
            ScheduledDate = requirement.NextDueDate.Value,
            Status = "Scheduled",
            CreatedBy = username,
            CreatedDate = DateTime.UtcNow,
            ModifiedBy = username,
            ModifiedDate = DateTime.UtcNow
        };

        _context.ConMonActivities.Add(activity);
        await _context.SaveChangesAsync();

        // Create calendar event
        var calendarEvent = new CalendarEvent
        {
            Title = $"{requirement.RequirementName} ({requirement.ControlId})",
            Description = requirement.RequirementDescription,
            EventType = requirement.CalendarEventType,
            EventCategory = "Continuous Monitoring",
            StartDate = requirement.NextDueDate.Value,
            IsAllDay = true,
            Status = "Scheduled",
            Priority = requirement.Priority,
            Color = requirement.CalendarEventColor ?? "#8b5cf6",
            Icon = "activity",
            AssignedTo = requirement.AssignedTo,
            SendReminder = true,
            ReminderDaysBefore = requirement.ReminderDaysBefore ?? 7,
            ConMonActivityId = activity.Id,
            CreatedBy = username,
            CreatedDate = DateTime.UtcNow,
            ModifiedBy = username,
            ModifiedDate = DateTime.UtcNow
        };

        // Set recurrence if applicable
        if (requirement.Frequency != MonitoringFrequency.OnChange && requirement.Frequency != MonitoringFrequency.Continuous)
        {
            calendarEvent.IsRecurring = true;
            calendarEvent.RecurrencePattern = requirement.Frequency.ToString();
            calendarEvent.RecurrenceInterval = requirement.FrequencyIntervalDays;
        }

        _context.CalendarEvents.Add(calendarEvent);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Calendar event created for ConMon Requirement {RequirementId}", requirement.Id);
    }

    private async Task CreateNextActivity(ConMonRequirement requirement)
    {
        if (!requirement.NextDueDate.HasValue)
            return;

        var username = User.Identity?.Name ?? "Unknown";

        var activity = new ConMonActivity
        {
            ConMonRequirementId = requirement.Id,
            ScheduledDate = requirement.NextDueDate.Value,
            Status = "Scheduled",
            CreatedBy = username,
            CreatedDate = DateTime.UtcNow,
            ModifiedBy = username,
            ModifiedDate = DateTime.UtcNow
        };

        _context.ConMonActivities.Add(activity);
        await _context.SaveChangesAsync();

        // Create calendar event if auto-create is enabled
        if (requirement.AutoCreateCalendarEvent)
        {
            await CreateCalendarEventForRequirement(requirement);
        }
    }

    private List<ConMonRequirement> GetRequirementTemplates()
    {
        return new List<ConMonRequirement>
        {
            // Assessment and Authorization
            new() {
                ControlId = "CA-2",
                CCINumber = "CCI-000054",
                RequirementName = "Security Control Assessment",
                RequirementDescription = "Develop and implement an assessment plan and conduct annual security control assessments per NIST 800-53A to determine the extent to which controls are implemented correctly, operating as intended, and producing the desired outcome. Assessments must include examination of documentation, interviews with personnel, and testing of security controls.",
                MonitoringType = MonitoringType.SecurityAssessment,
                AssessmentMethod = AssessmentMethod.Hybrid,
                Frequency = MonitoringFrequency.Annual,
                FrequencyIntervalDays = 365,
                RequiredEvidenceTypes = "Security Assessment Plan, Security Assessment Report (SAR), Test Results, Interview Documentation, POA&M Updates",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 2,
                ResponsibleRole = "ISSM"
            },

            new() {
                ControlId = "CA-5",
                CCINumber = "CCI-000070",
                RequirementName = "Plan of Action and Milestones (POA&M)",
                RequirementDescription = "Develop, update, and review POA&Ms monthly to track remediation of security weaknesses and deficiencies. POA&Ms must include identified weaknesses, resources required, milestones, scheduled completion dates, and risk acceptance decisions for items not yet remediated.",
                MonitoringType = MonitoringType.PlanReview,
                AssessmentMethod = AssessmentMethod.Examine,
                Frequency = MonitoringFrequency.Monthly,
                FrequencyIntervalDays = 30,
                RequiredEvidenceTypes = "POA&M Spreadsheet, Monthly Review Documentation, Risk Acceptance Letters",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSM"
            },

            new() {
                ControlId = "CA-7",
                CCINumber = "CCI-000073",
                RequirementName = "Continuous Monitoring Strategy Review",
                RequirementDescription = "Review and update the continuous monitoring strategy annually to ensure it remains effective. Assess monitoring metrics, frequencies, and response procedures. Update the strategy based on changes to the threat environment, organizational risk tolerance, or system modifications.",
                MonitoringType = MonitoringType.ComplianceAudit,
                AssessmentMethod = AssessmentMethod.Examine,
                Frequency = MonitoringFrequency.Annual,
                FrequencyIntervalDays = 365,
                RequiredEvidenceTypes = "Continuous Monitoring Strategy Document, Annual Review Report, Updated Strategy (if changes made)",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 2,
                ResponsibleRole = "ISSM"
            },

            // Risk Assessment
            new() {
                ControlId = "RA-3",
                CCINumber = "CCI-000058",
                RequirementName = "Risk Assessment",
                RequirementDescription = "Conduct annual risk assessments to identify threats, vulnerabilities, likelihood, and impact to organizational operations and assets. Document risk assessment results including identified risks and recommended mitigation strategies. Update assessments when significant changes occur to the system or environment.",
                MonitoringType = MonitoringType.ComplianceAudit,
                AssessmentMethod = AssessmentMethod.Examine,
                Frequency = MonitoringFrequency.Annual,
                FrequencyIntervalDays = 365,
                RequiredEvidenceTypes = "Risk Assessment Report, Threat Analysis, Vulnerability Assessment, Risk Register",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSM"
            },

            new() {
                ControlId = "RA-5",
                CCINumber = "CCI-000083",
                RequirementName = "Vulnerability Scanning",
                RequirementDescription = "Scan for vulnerabilities in organizational systems and hosted applications monthly and when new vulnerabilities potentially affecting the system are identified. Utilize automated scanning tools with current vulnerability databases. Remediate high-risk vulnerabilities within 30 days and moderate-risk within 90 days per organizational policy.",
                MonitoringType = MonitoringType.VulnerabilityScan,
                AssessmentMethod = AssessmentMethod.Automated,
                Frequency = MonitoringFrequency.Monthly,
                FrequencyIntervalDays = 30,
                RequiredEvidenceTypes = "Vulnerability Scan Report, Authenticated Scan Results, Remediation Tracking, False Positive Documentation",
                Priority = "Critical",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSO"
            },

            new() {
                ControlId = "RA-5(5)",
                CCINumber = "CCI-001238",
                RequirementName = "Privileged Access Vulnerability Scanning",
                RequirementDescription = "Conduct authenticated (privileged) vulnerability scans monthly to identify vulnerabilities requiring system-level access. Credentialed scans provide deeper insight into installed software, patches, and configuration issues not visible through network-only scans.",
                MonitoringType = MonitoringType.VulnerabilityScan,
                AssessmentMethod = AssessmentMethod.Automated,
                Frequency = MonitoringFrequency.Monthly,
                FrequencyIntervalDays = 30,
                RequiredEvidenceTypes = "Credentialed Scan Report, Scan Configuration Documentation, Credential Management Procedures",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSO"
            },

            // Access Control
            new() {
                ControlId = "AC-2",
                CCINumber = "CCI-000015",
                RequirementName = "Account Management Review",
                RequirementDescription = "Review information system accounts quarterly to ensure proper authorization and necessity. Verify privileged accounts are justified, inactive accounts are disabled within 35 days, and account privileges match current job responsibilities. Document review findings and remediation actions.",
                MonitoringType = MonitoringType.AccessReview,
                AssessmentMethod = AssessmentMethod.Examine,
                Frequency = MonitoringFrequency.Quarterly,
                FrequencyIntervalDays = 90,
                RequiredEvidenceTypes = "Account Listing, Privilege Review Documentation, Disabled Account Report, Access Approval Forms",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSO"
            },

            new() {
                ControlId = "AC-2(4)",
                CCINumber = "CCI-000017",
                RequirementName = "Automated Audit Actions",
                RequirementDescription = "Review automated audit records weekly for account creation, modification, enabling, disabling, and removal actions. Investigate unauthorized or suspicious account management activities. Ensure audit mechanisms are functioning properly and capturing required events.",
                MonitoringType = MonitoringType.LogReview,
                AssessmentMethod = AssessmentMethod.Automated,
                Frequency = MonitoringFrequency.Weekly,
                FrequencyIntervalDays = 7,
                RequiredEvidenceTypes = "Audit Log Extracts, Account Management Activity Report, Investigation Documentation",
                Priority = "Medium",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSO"
            },

            new() {
                ControlId = "AC-6(1)",
                CCINumber = "CCI-002234",
                RequirementName = "Least Privilege Review",
                RequirementDescription = "Review privileged functions and security-relevant information access quarterly to ensure users only have access necessary for assigned duties. Verify privilege escalation requires explicit authorization and privileged accounts use separate credentials from standard user accounts.",
                MonitoringType = MonitoringType.AccessReview,
                AssessmentMethod = AssessmentMethod.Examine,
                Frequency = MonitoringFrequency.Quarterly,
                FrequencyIntervalDays = 90,
                RequiredEvidenceTypes = "Privileged User List, Access Rights Matrix, Justification Documentation, Separation of Duties Analysis",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSM"
            },

            // Audit and Accountability
            new() {
                ControlId = "AU-6",
                CCINumber = "CCI-000154",
                RequirementName = "Audit Review and Analysis",
                RequirementDescription = "Review and analyze information system audit records weekly for indications of inappropriate or unusual activity, investigate suspicious activity, and report findings to appropriate organizational officials. Focus on failed login attempts, privilege escalation, unauthorized access attempts, and policy violations.",
                MonitoringType = MonitoringType.LogReview,
                AssessmentMethod = AssessmentMethod.Examine,
                Frequency = MonitoringFrequency.Weekly,
                FrequencyIntervalDays = 7,
                RequiredEvidenceTypes = "Audit Log Review Report, Investigation Reports, Security Alert Documentation, Incident Reports",
                Priority = "Medium",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSO"
            },

            new() {
                ControlId = "AU-9",
                CCINumber = "CCI-000164",
                RequirementDescription = "Verify quarterly that audit information and tools are protected from unauthorized access, modification, and deletion. Confirm audit logs are stored with appropriate access controls, backup procedures are effective, and log integrity mechanisms (e.g., write-once media, cryptographic hashing) are functioning.",
                RequirementName = "Protection of Audit Information",
                MonitoringType = MonitoringType.ConfigurationReview,
                AssessmentMethod = AssessmentMethod.Test,
                Frequency = MonitoringFrequency.Quarterly,
                FrequencyIntervalDays = 90,
                RequiredEvidenceTypes = "Audit Storage Configuration, Access Control Lists, Integrity Verification Results, Backup Logs",
                Priority = "Medium",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSO"
            },

            // Configuration Management
            new() {
                ControlId = "CM-2",
                CCINumber = "CCI-000363",
                RequirementName = "Baseline Configuration Review",
                RequirementDescription = "Review and update baseline configurations quarterly as an integral part of system updates and reviews. Verify current system configuration matches approved baseline. Document and approve deviations. Maintain configuration documentation current with system changes.",
                MonitoringType = MonitoringType.ConfigurationReview,
                AssessmentMethod = AssessmentMethod.Examine,
                Frequency = MonitoringFrequency.Quarterly,
                FrequencyIntervalDays = 90,
                RequiredEvidenceTypes = "Baseline Configuration Documentation, Configuration Comparison Report, Approved Deviations, Change Records",
                Priority = "Medium",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "Admin"
            },

            new() {
                ControlId = "CM-3",
                CCINumber = "CCI-000366",
                RequirementName = "Configuration Change Control",
                RequirementDescription = "Review configuration change control process and records monthly to ensure all changes are authorized, tested, documented, and reviewed. Verify emergency changes receive appropriate post-implementation review. Confirm rollback procedures are documented and tested.",
                MonitoringType = MonitoringType.ChangeControl,
                AssessmentMethod = AssessmentMethod.Examine,
                Frequency = MonitoringFrequency.Monthly,
                FrequencyIntervalDays = 30,
                RequiredEvidenceTypes = "Change Control Board Minutes, Change Requests, Test Results, Implementation Records, Security Impact Analysis",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "Admin"
            },

            new() {
                ControlId = "CM-6",
                CCINumber = "CCI-000366",
                RequirementName = "Configuration Settings Review",
                RequirementDescription = "Review system configuration settings quarterly against security configuration checklists (DISA STIGs, CIS Benchmarks, vendor guidance). Identify, document, and remediate configuration deviations. Verify configuration management tools are properly enforcing security settings.",
                MonitoringType = MonitoringType.ConfigurationReview,
                AssessmentMethod = AssessmentMethod.Automated,
                Frequency = MonitoringFrequency.Quarterly,
                FrequencyIntervalDays = 90,
                RequiredEvidenceTypes = "STIG/CIS Scan Results, Configuration Compliance Report, Deviation Documentation, Remediation Plan",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "Admin"
            },

            new() {
                ControlId = "CM-8",
                CCINumber = "CCI-000381",
                RequirementName = "Information System Inventory Review",
                RequirementDescription = "Review and update system component inventory monthly to ensure accuracy and completeness. Verify all hardware, software, and firmware components are documented with version information. Identify unauthorized components and remove or justify their presence.",
                MonitoringType = MonitoringType.ConfigurationReview,
                AssessmentMethod = AssessmentMethod.Automated,
                Frequency = MonitoringFrequency.Monthly,
                FrequencyIntervalDays = 30,
                RequiredEvidenceTypes = "Asset Inventory Report, Hardware/Software Listings, Unauthorized Component Report, Inventory Reconciliation",
                Priority = "Medium",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "Admin"
            },

            // Contingency Planning
            new() {
                ControlId = "CP-4",
                CCINumber = "CCI-000437",
                RequirementName = "Contingency Plan Testing",
                RequirementDescription = "Test contingency plan annually using functional exercises, tabletop exercises, or full recovery operations. Evaluate effectiveness of plan, identify weaknesses, and update procedures based on lessons learned. Document test results, participant feedback, and improvement opportunities.",
                MonitoringType = MonitoringType.ContingencyTest,
                AssessmentMethod = AssessmentMethod.Test,
                Frequency = MonitoringFrequency.Annual,
                FrequencyIntervalDays = 365,
                RequiredEvidenceTypes = "Test Plan, Test Results Report, Participant List, Lessons Learned, Updated Contingency Plan",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 2,
                ResponsibleRole = "ISSM"
            },

            new() {
                ControlId = "CP-9",
                CCINumber = "CCI-000537",
                RequirementName = "Information System Backup Verification",
                RequirementDescription = "Verify weekly that system-level, application-level, and user-level information backups are being conducted successfully. Test backup integrity and recoverability monthly. Verify backups are stored at an alternate location with appropriate environmental controls and access restrictions.",
                MonitoringType = MonitoringType.BackupVerification,
                AssessmentMethod = AssessmentMethod.Test,
                Frequency = MonitoringFrequency.Weekly,
                FrequencyIntervalDays = 7,
                RequiredEvidenceTypes = "Backup Success Logs, Restoration Test Results, Offsite Storage Documentation, Backup Integrity Reports",
                Priority = "Critical",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "Admin"
            },

            new() {
                ControlId = "CP-10",
                CCINumber = "CCI-001350",
                RequirementName = "Information System Recovery Testing",
                RequirementDescription = "Conduct recovery testing annually to ensure system can be restored from backup within Recovery Time Objective (RTO) and Recovery Point Objective (RPO) requirements. Perform full system restoration in recovery environment. Document recovery procedures, time to restore, and data loss.",
                MonitoringType = MonitoringType.ContingencyTest,
                AssessmentMethod = AssessmentMethod.Test,
                Frequency = MonitoringFrequency.Annual,
                FrequencyIntervalDays = 365,
                RequiredEvidenceTypes = "Recovery Test Plan, Restoration Results, RTO/RPO Achievement Documentation, Updated Recovery Procedures",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 2,
                ResponsibleRole = "Admin"
            },

            // Identification and Authentication
            new() {
                ControlId = "IA-5(1)",
                CCINumber = "CCI-000196",
                RequirementName = "Password Policy Compliance Review",
                RequirementDescription = "Review password policy enforcement quarterly to ensure minimum length, complexity, rotation, and history requirements are properly configured and enforced. Verify password storage uses approved cryptographic protection. Test password policy with sample accounts.",
                MonitoringType = MonitoringType.ConfigurationReview,
                AssessmentMethod = AssessmentMethod.Test,
                Frequency = MonitoringFrequency.Quarterly,
                FrequencyIntervalDays = 90,
                RequiredEvidenceTypes = "Password Policy Configuration, Compliance Test Results, Policy Documentation, Non-Compliance Report",
                Priority = "Medium",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSO"
            },

            // Incident Response
            new() {
                ControlId = "IR-4",
                CCINumber = "CCI-000664",
                RequirementName = "Incident Handling Review",
                RequirementDescription = "Review incident handling procedures and incident response activities quarterly. Analyze response times, effectiveness of procedures, and lessons learned from incidents. Update incident response plan based on review findings and emerging threats.",
                MonitoringType = MonitoringType.IncidentReview,
                AssessmentMethod = AssessmentMethod.Examine,
                Frequency = MonitoringFrequency.Quarterly,
                FrequencyIntervalDays = 90,
                RequiredEvidenceTypes = "Incident Reports, Response Time Analysis, Lessons Learned Documentation, Updated IR Plan",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSO"
            },

            new() {
                ControlId = "IR-5",
                CCINumber = "CCI-000670",
                RequirementName = "Incident Monitoring",
                RequirementDescription = "Track and document information system security incidents continuously using automated incident tracking tools. Monitor incident trends, attack patterns, and threat indicators. Generate monthly reports on incident metrics including number, type, impact, and resolution time.",
                MonitoringType = MonitoringType.PerformanceMonitoring,
                AssessmentMethod = AssessmentMethod.Automated,
                Frequency = MonitoringFrequency.Continuous,
                FrequencyIntervalDays = 1,
                RequiredEvidenceTypes = "Incident Tracking Database, Monthly Incident Metrics Report, Trend Analysis, SIEM Alerts",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSO"
            },

            // System and Information Integrity
            new() {
                ControlId = "SI-2",
                CCINumber = "CCI-001233",
                RequirementName = "Flaw Remediation - Patch Management",
                RequirementDescription = "Identify, report, and correct information system flaws through monthly patch management activities. Install security-relevant software and firmware updates within 30 days of release or per organizational policy. Test patches in non-production environment before deployment. Track patch compliance across all systems.",
                MonitoringType = MonitoringType.PatchManagement,
                AssessmentMethod = AssessmentMethod.Automated,
                Frequency = MonitoringFrequency.Monthly,
                FrequencyIntervalDays = 30,
                RequiredEvidenceTypes = "Patch Compliance Report, Missing Patch List, Testing Documentation, Deployment Records",
                Priority = "Critical",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "Admin"
            },

            new() {
                ControlId = "SI-4",
                CCINumber = "CCI-001263",
                RequirementName = "Information System Monitoring",
                RequirementDescription = "Monitor information system continuously to detect attacks, indicators of potential attacks, and unauthorized local, network, and remote connections. Deploy monitoring devices strategically to collect essential information. Analyze monitoring results and report findings to appropriate officials. Heighten monitoring based on threat intelligence.",
                MonitoringType = MonitoringType.PerformanceMonitoring,
                AssessmentMethod = AssessmentMethod.Automated,
                Frequency = MonitoringFrequency.Continuous,
                FrequencyIntervalDays = 1,
                RequiredEvidenceTypes = "SIEM Logs, IDS/IPS Alerts, Network Traffic Analysis, Monitoring Tool Configuration, Alert Triage Reports",
                Priority = "Critical",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSO"
            },

            new() {
                ControlId = "SI-4(2)",
                CCINumber = "CCI-001276",
                RequirementName = "Automated Tools for Real-Time Analysis",
                RequirementDescription = "Verify quarterly that automated mechanisms for near real-time analysis of events are operational and properly configured. Confirm SIEM, IDS/IPS, and security monitoring tools are receiving logs, correlation rules are current, and alerting mechanisms are functioning.",
                MonitoringType = MonitoringType.ConfigurationReview,
                AssessmentMethod = AssessmentMethod.Test,
                Frequency = MonitoringFrequency.Quarterly,
                FrequencyIntervalDays = 90,
                RequiredEvidenceTypes = "SIEM Health Check, Correlation Rule Effectiveness Report, Alert Testing Results, Log Source Verification",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSO"
            },

            new() {
                ControlId = "SI-5",
                CCINumber = "CCI-001290",
                RequirementName = "Security Alerts and Advisories",
                RequirementDescription = "Review security alerts, advisories, and directives weekly from US-CERT, vendors, and other trusted sources. Assess applicability to organizational systems and respond according to priority. Generate and disseminate internal security alerts to system administrators and users as appropriate.",
                MonitoringType = MonitoringType.LogReview,
                AssessmentMethod = AssessmentMethod.Examine,
                Frequency = MonitoringFrequency.Weekly,
                FrequencyIntervalDays = 7,
                RequiredEvidenceTypes = "Security Alert Log, Applicability Analysis, Response Actions Taken, Internal Communications",
                Priority = "Medium",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSO"
            },

            new() {
                ControlId = "SI-12",
                CCINumber = "CCI-002663",
                RequirementName = "Information Handling and Retention Review",
                RequirementDescription = "Review quarterly that information input, handling, output, retention, and disposal processes comply with federal laws, Executive Orders, directives, policies, regulations, and standards. Verify sensitive data is properly marked, stored, transmitted, and destroyed according to requirements.",
                MonitoringType = MonitoringType.ComplianceAudit,
                AssessmentMethod = AssessmentMethod.Examine,
                Frequency = MonitoringFrequency.Quarterly,
                FrequencyIntervalDays = 90,
                RequiredEvidenceTypes = "Data Handling Procedures, Retention Schedule Compliance Report, Disposal Records, Data Classification Review",
                Priority = "Medium",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSO"
            },

            // System and Communications Protection
            new() {
                ControlId = "SC-7",
                CCINumber = "CCI-001095",
                RequirementName = "Boundary Protection Review",
                RequirementDescription = "Review boundary protection mechanisms quarterly including firewalls, gateways, routers, and intrusion prevention systems. Verify rules and access control lists permit only authorized traffic. Review denied connection attempts and investigate anomalies. Test boundary protection effectiveness.",
                MonitoringType = MonitoringType.ConfigurationReview,
                AssessmentMethod = AssessmentMethod.Test,
                Frequency = MonitoringFrequency.Quarterly,
                FrequencyIntervalDays = 90,
                RequiredEvidenceTypes = "Firewall Rule Review, ACL Documentation, Denied Traffic Analysis, Boundary Testing Results",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "Admin"
            },

            // Personnel Security
            new() {
                ControlId = "PS-7",
                CCINumber = "CCI-000071",
                RequirementName = "Third-Party Personnel Security Review",
                RequirementDescription = "Review third-party personnel security requirements quarterly to ensure contractors and service providers meet organizational security policies. Verify appropriate background investigations, security training, and NDA agreements are in place. Monitor compliance with access restrictions and usage policies.",
                MonitoringType = MonitoringType.AccessReview,
                AssessmentMethod = AssessmentMethod.Examine,
                Frequency = MonitoringFrequency.Quarterly,
                FrequencyIntervalDays = 90,
                RequiredEvidenceTypes = "Contractor Personnel List, Background Investigation Records, Training Completion Certificates, NDA Documentation",
                Priority = "Medium",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSM"
            },

            // Security Awareness and Training
            new() {
                ControlId = "AT-2",
                CCINumber = "CCI-000050",
                RequirementName = "Security Awareness Training Verification",
                RequirementDescription = "Verify annually that all system users have completed required security awareness training and role-based training. Track training completion rates, identify non-compliant users, and ensure remedial training is provided. Review training content annually for currency with threat environment.",
                MonitoringType = MonitoringType.TrainingCompletion,
                AssessmentMethod = AssessmentMethod.Examine,
                Frequency = MonitoringFrequency.Annual,
                FrequencyIntervalDays = 365,
                RequiredEvidenceTypes = "Training Completion Report, Non-Compliance List, Training Content Review, User Attestations",
                Priority = "Medium",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "ISSM"
            },

            // Physical and Environmental Protection
            new() {
                ControlId = "PE-6",
                CCINumber = "CCI-001460",
                RequirementName = "Physical Access Monitoring",
                RequirementDescription = "Review physical access logs monthly for data center and server room access. Investigate after-hours access, unauthorized access attempts, and tailgating incidents. Verify badge reader logs match authorized personnel lists. Test physical access controls quarterly.",
                MonitoringType = MonitoringType.AccessReview,
                AssessmentMethod = AssessmentMethod.Examine,
                Frequency = MonitoringFrequency.Monthly,
                FrequencyIntervalDays = 30,
                RequiredEvidenceTypes = "Physical Access Logs, Badge Reader Reports, Investigation Documentation, Access Control Test Results",
                Priority = "Medium",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "Admin"
            },

            // Media Protection
            new() {
                ControlId = "MP-6",
                CCINumber = "CCI-001504",
                RequirementName = "Media Sanitization Verification",
                RequirementDescription = "Review media sanitization procedures and records quarterly to ensure sensitive data is properly sanitized before disposal, reuse, or release. Verify sanitization tools and techniques meet NIST SP 800-88 requirements. Audit chain of custody for media sent for destruction.",
                MonitoringType = MonitoringType.ComplianceAudit,
                AssessmentMethod = AssessmentMethod.Examine,
                Frequency = MonitoringFrequency.Quarterly,
                FrequencyIntervalDays = 90,
                RequiredEvidenceTypes = "Sanitization Records, Tool Certification, Destruction Certificates, Chain of Custody Documentation",
                Priority = "High",
                RequiresEvidence = true,
                MinimumEvidenceCount = 1,
                ResponsibleRole = "Admin"
            }
        };
    }
}
