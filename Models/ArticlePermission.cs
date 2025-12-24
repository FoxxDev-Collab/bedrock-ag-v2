using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models
{
    public class ArticlePermission
    {
        public int Id { get; set; }

        public int ArticleId { get; set; } // FK to KnowledgeArticle
        public KnowledgeArticle? Article { get; set; }

        [StringLength(256)]
        public string? UserId { get; set; } // FK to ApplicationUser (null if team-based)
        public ApplicationUser? User { get; set; }

        public int? TeamId { get; set; } // FK to Team (null if user-based)
        public Team? Team { get; set; }

        [Required]
        [StringLength(50)]
        public string PermissionLevel { get; set; } = "View"; // None, View, Edit, Admin

        // Audit fields
        [Required]
        [StringLength(256)]
        public string GrantedBy { get; set; } = string.Empty;

        public DateTime GrantedDate { get; set; } = DateTime.UtcNow;

        [StringLength(256)]
        public string? ModifiedBy { get; set; }

        public DateTime? ModifiedDate { get; set; }
    }
}
