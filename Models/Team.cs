using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models
{
    public class Team
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [StringLength(256)]
        public string? TeamLeadId { get; set; } // FK to ApplicationUser

        public ApplicationUser? TeamLead { get; set; }

        public bool IsActive { get; set; } = true;

        [StringLength(50)]
        public string? Color { get; set; } // For visual identification in UI (e.g., "#1e9df1")

        // Audit fields
        [Required]
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        [StringLength(256)]
        public string? ModifiedBy { get; set; }

        public DateTime? ModifiedDate { get; set; }

        // Navigation properties
        public ICollection<UserTeamMembership> TeamMembers { get; set; } = new List<UserTeamMembership>();
        public ICollection<WorkItem> WorkItems { get; set; } = new List<WorkItem>();
    }
}
