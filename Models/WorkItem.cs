using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models
{
    public class WorkItem
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "To Do"; // To Do, In Progress, In Review, Done, Blocked, Cancelled

        [Required]
        [StringLength(50)]
        public string Priority { get; set; } = "Medium"; // Low, Medium, High, Critical

        [StringLength(50)]
        public string? WorkItemType { get; set; } = "Task"; // Task, Bug, Story, Epic, Spike

        // Assignment - can be assigned to individual or team
        [StringLength(256)]
        public string? AssignedToUserId { get; set; }

        public ApplicationUser? AssignedToUser { get; set; }

        public int? AssignedToTeamId { get; set; }

        public Team? AssignedToTeam { get; set; }

        // Optional: Link to related entities
        public int? RelatedPOAMId { get; set; }
        public POAM? RelatedPOAM { get; set; }

        public int? RelatedMilestoneId { get; set; }
        public Milestone? RelatedMilestone { get; set; }

        public int? RelatedSiteId { get; set; }
        public Site? RelatedSite { get; set; }

        // Dates
        public DateTime? StartDate { get; set; }

        public DateTime? DueDate { get; set; }

        public DateTime? CompletedDate { get; set; }

        // Effort tracking
        public int? EstimatedHours { get; set; }

        public int? ActualHours { get; set; }

        // Additional metadata
        [StringLength(2000)]
        public string? AcceptanceCriteria { get; set; }

        [StringLength(2000)]
        public string? Notes { get; set; }

        [StringLength(500)]
        public string? Tags { get; set; } // Comma-separated tags

        public bool IsArchived { get; set; } = false;

        // Audit fields
        [Required]
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        [StringLength(256)]
        public string? ModifiedBy { get; set; }

        public DateTime? ModifiedDate { get; set; }

        // Navigation properties
        public ICollection<WorkItemComment> Comments { get; set; } = new List<WorkItemComment>();
        public ICollection<WorkItemAttachment> Attachments { get; set; } = new List<WorkItemAttachment>();
    }

    // Supporting models for work item collaboration
    public class WorkItemComment
    {
        public int Id { get; set; }

        [Required]
        public int WorkItemId { get; set; }

        public WorkItem WorkItem { get; set; } = null!;

        [Required]
        public string Comment { get; set; } = string.Empty;

        [Required]
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        [StringLength(256)]
        public string? ModifiedBy { get; set; }

        public DateTime? ModifiedDate { get; set; }
    }

    public class WorkItemAttachment
    {
        public int Id { get; set; }

        [Required]
        public int WorkItemId { get; set; }

        public WorkItem WorkItem { get; set; } = null!;

        [Required]
        [StringLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string FilePath { get; set; } = string.Empty;

        [StringLength(100)]
        public string? FileType { get; set; }

        public long FileSize { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        [StringLength(256)]
        public string UploadedBy { get; set; } = string.Empty;

        public DateTime UploadedDate { get; set; } = DateTime.UtcNow;
    }
}
