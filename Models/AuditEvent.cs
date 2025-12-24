namespace Compliance_Tracker.Models;

/// <summary>
/// Audit Event - NIST 800-53 AU Family Compliance
/// Manual logbook for tracking auditable events from external systems (SIEM, Splunk, Syslogs)
/// Supports all required NIST audit event categories for continuous monitoring
/// </summary>
public class AuditEvent
{
    public int Id { get; set; }

    // Event Classification
    /// <summary>
    /// NIST Audit Event Category
    /// </summary>
    public AuditEventCategory Category { get; set; }

    // Event Details
    public DateTime EventDate { get; set; } = DateTime.UtcNow;
    public string Source { get; set; } = string.Empty; // e.g., "Splunk", "SIEM", "Syslog", "Manual Entry"
    public string Description { get; set; } = string.Empty; // What happened
    public string User { get; set; } = string.Empty; // User who performed the action (from external system)
    public string? Resource { get; set; } // System/file/resource affected

    // Event Outcome
    public bool IsSuccess { get; set; } = true; // Success or Failure
    public EventSeverity Severity { get; set; } = EventSeverity.Low;

    // Additional Context (Optional fields based on event type)
    public string? IpAddress { get; set; }
    public string? HostName { get; set; }
    public string? Command { get; set; } // For administrative actions
    public string? OldValue { get; set; } // For configuration changes
    public string? NewValue { get; set; } // For configuration changes

    // Analysis and Response
    public string? ImpactNotes { get; set; } // Analysis of the event's impact
    public string? RemediationNotes { get; set; } // Actions taken or required
    public string? FollowUpRequired { get; set; } // Any follow-up actions needed

    // Audit Trail (Standard pattern)
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty; // Who logged this event in the system
    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    public string ModifiedBy { get; set; } = string.Empty;
}

/// <summary>
/// NIST 800-53 Audit Event Categories
/// Based on AU family controls for continuous monitoring
/// </summary>
public enum AuditEventCategory
{
    NoEvents = 0,              // No Events - Scheduled audits that found nothing
    Authentication = 1,         // Logins, password changes, MFA, lockouts
    AdministrativeActions = 2,  // Policy changes, configs, privileged commands
    AccountManagement = 3,      // Account lifecycle events (create, modify, delete, disable)
    SystemNetwork = 4,          // System events, firewall, network activity
    AccessControl = 5,          // File access, permission denials, ACL changes
    AuditLogActivity = 6,       // Log management and audit system events
    IncidentResponse = 7        // Security incidents and response actions
}

/// <summary>
/// Event Severity Levels for risk assessment and prioritization
/// </summary>
public enum EventSeverity
{
    Low = 0,       // Informational, routine events
    Medium = 1,    // Notable events requiring awareness
    High = 2,      // Significant events requiring attention
    Critical = 3   // Critical events requiring immediate action
}
