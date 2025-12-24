using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models
{
    public class UserTeamMembership
    {
        public int Id { get; set; }

        [Required]
        [StringLength(256)]
        public string UserId { get; set; } = string.Empty;

        public ApplicationUser User { get; set; } = null!;

        [Required]
        public int TeamId { get; set; }

        public Team Team { get; set; } = null!;

        [StringLength(50)]
        public string? Role { get; set; } // Optional role within team (e.g., "Lead", "Member", "Contributor")

        public DateTime JoinedDate { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        // Audit fields
        [Required]
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        [StringLength(256)]
        public string? ModifiedBy { get; set; }

        public DateTime? ModifiedDate { get; set; }
    }
}
