using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models
{
    public class ArticleVersion
    {
        public int Id { get; set; }

        public int ArticleId { get; set; } // FK to KnowledgeArticle
        public KnowledgeArticle? Article { get; set; }

        public int VersionNumber { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty; // Snapshot of title at this version

        [Required]
        public string Content { get; set; } = string.Empty; // Snapshot of content at this version

        [StringLength(500)]
        public string? Summary { get; set; } // Snapshot of summary at this version

        [StringLength(500)]
        public string? ChangeNotes { get; set; } // What changed in this version

        [StringLength(256)]
        public string? CreatedBy { get; set; } // Who created this version
        public ApplicationUser? CreatedByUser { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public bool IsCurrentVersion { get; set; } = true; // Only one version should be current
    }
}
