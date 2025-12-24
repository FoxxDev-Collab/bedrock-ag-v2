namespace Compliance_Tracker.Models;

/// <summary>
/// Unified DTO for displaying all types of assignable work items on the Task Board
/// Represents WorkItems, POAMs, Milestones, and STP Test Cases in a common format
/// </summary>
public class TaskBoardItem
{
    public string ItemType { get; set; } = string.Empty; // "WorkItem", "POAM", "Milestone", "STPTestCase"
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = string.Empty; // Mapped to Kanban status
    public string OriginalStatus { get; set; } = string.Empty; // Original status from source entity
    public string Priority { get; set; } = string.Empty; // Critical, High, Medium, Low
    public DateTime? DueDate { get; set; }

    // Assignment info
    public string? AssignedToUserId { get; set; }
    public string? AssignedToUserName { get; set; }
    public int? AssignedToTeamId { get; set; }
    public string? AssignedToTeamName { get; set; }

    // Navigation
    public string DetailsUrl { get; set; } = string.Empty; // Link to view/edit
    public string? SiteName { get; set; }
    public string? AssetName { get; set; }

    // Visual indicators
    public bool IsOverdue { get; set; }
    public string? Badge { get; set; } // Additional context (e.g., "POAM-2024-001", "Milestone #5")
}
