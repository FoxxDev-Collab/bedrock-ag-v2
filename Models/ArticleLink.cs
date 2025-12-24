using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models
{
    public class ArticleLink
    {
        public int Id { get; set; }

        public int ArticleId { get; set; } // FK to KnowledgeArticle
        public KnowledgeArticle? Article { get; set; }

        [Required]
        [StringLength(50)]
        public string EntityType { get; set; } = string.Empty; // "EvidenceFile", "Document", "POAM", "TestCase", "WorkItem", "Milestone", etc.

        public int EntityId { get; set; } // ID of the linked entity

        [StringLength(200)]
        public string? DisplayText { get; set; } // Optional custom display text

        [StringLength(500)]
        public string? Description { get; set; } // Why this link is relevant

        public int DisplayOrder { get; set; } = 0; // For ordering links

        // Audit fields
        [Required]
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    }
}
