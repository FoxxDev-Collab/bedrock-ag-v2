namespace Compliance_Tracker.Models;

/// <summary>
/// Dashboard view model for Audit Center
/// Provides statistics and overview data for all audit event categories
/// </summary>
public class AuditCenterDashboardViewModel
{
    // Overall Statistics
    public int TotalEvents { get; set; }
    public int CriticalEvents { get; set; }
    public int HighEvents { get; set; }
    public int MediumEvents { get; set; }
    public int LowEvents { get; set; }
    public int SuccessfulEvents { get; set; }
    public int FailedEvents { get; set; }
    public DateTime? LastEntryDate { get; set; }

    // Success Rate Calculation
    public double SuccessRate
    {
        get
        {
            if (TotalEvents == 0) return 0;
            return Math.Round((double)SuccessfulEvents / TotalEvents * 100, 1);
        }
    }

    // Category-specific statistics
    public List<CategoryStatistics> CategoryStats { get; set; } = new();
}

/// <summary>
/// Statistics for a single audit event category
/// </summary>
public class CategoryStatistics
{
    public AuditEventCategory Category { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int EventCount { get; set; }
    public int CriticalCount { get; set; }
    public int HighCount { get; set; }
    public DateTime? LastEntryDate { get; set; }
    public string IconName { get; set; } = string.Empty; // Icon to display

    // Calculated fields
    public int HighPriorityCount => CriticalCount + HighCount;
    public bool HasEvents => EventCount > 0;
}

/// <summary>
/// View model for category sheet view with filtering and pagination
/// </summary>
public class AuditCategoryViewModel
{
    public AuditEventCategory Category { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string CategoryDescription { get; set; } = string.Empty;

    // Events data
    public List<AuditEvent> Events { get; set; } = new();
    public int TotalCount { get; set; }

    // Filtering
    public string? SearchTerm { get; set; }
    public EventSeverity? SeverityFilter { get; set; }
    public bool? SuccessFilter { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }

    // Pagination
    public int CurrentPage { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);

    // Statistics for this category
    public int CriticalCount { get; set; }
    public int HighCount { get; set; }
    public int MediumCount { get; set; }
    public int LowCount { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
}

/// <summary>
/// Helper class for category display information
/// </summary>
public static class AuditCategoryHelper
{
    public static string GetCategoryDisplayName(AuditEventCategory category)
    {
        return category switch
        {
            AuditEventCategory.NoEvents => "No Events",
            AuditEventCategory.Authentication => "Authentication",
            AuditEventCategory.AdministrativeActions => "Administrative Actions",
            AuditEventCategory.AccountManagement => "Account Management",
            AuditEventCategory.SystemNetwork => "System & Network Events",
            AuditEventCategory.AccessControl => "Access Control",
            AuditEventCategory.AuditLogActivity => "Audit Log Activity",
            AuditEventCategory.IncidentResponse => "Incident Response",
            _ => "Unknown"
        };
    }

    public static string GetCategoryDescription(AuditEventCategory category)
    {
        return category switch
        {
            AuditEventCategory.NoEvents => "Document when scheduled audits find nothing (important for Con-Mon!)",
            AuditEventCategory.Authentication => "Logins, password changes, MFA, lockouts",
            AuditEventCategory.AdministrativeActions => "Policy changes, configs, privileged commands",
            AuditEventCategory.AccountManagement => "Account lifecycle events",
            AuditEventCategory.SystemNetwork => "System events, firewall, network activity",
            AuditEventCategory.AccessControl => "File access, permission denials, ACL changes",
            AuditEventCategory.AuditLogActivity => "Log management and audit system events",
            AuditEventCategory.IncidentResponse => "Security incidents and response actions",
            _ => ""
        };
    }

    public static string GetCategoryIcon(AuditEventCategory category)
    {
        return category switch
        {
            AuditEventCategory.NoEvents => "check",
            AuditEventCategory.Authentication => "user",
            AuditEventCategory.AdministrativeActions => "settings",
            AuditEventCategory.AccountManagement => "users",
            AuditEventCategory.SystemNetwork => "server",
            AuditEventCategory.AccessControl => "eye",
            AuditEventCategory.AuditLogActivity => "file-text",
            AuditEventCategory.IncidentResponse => "alert-triangle",
            _ => "file"
        };
    }
}
