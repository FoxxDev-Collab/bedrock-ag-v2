using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models
{
    public class KnowledgeArticle
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty; // Rich text HTML content

        [StringLength(500)]
        public string? Summary { get; set; } // Brief summary for article cards

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Draft"; // Draft, Published, Archived

        public int? CategoryId { get; set; } // FK to KnowledgeCategory
        public KnowledgeCategory? Category { get; set; }

        public int TeamId { get; set; } // FK to Team (required - team-scoped)
        public Team? Team { get; set; }

        [StringLength(256)]
        public string? AuthorId { get; set; } // FK to ApplicationUser
        public ApplicationUser? Author { get; set; }

        public int ViewCount { get; set; } = 0;

        [StringLength(500)]
        public string? Tags { get; set; } // Comma-separated tags

        public int CurrentVersionNumber { get; set; } = 1;

        public bool IsPinned { get; set; } = false; // Featured/pinned articles

        // Audit fields
        [Required]
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        [StringLength(256)]
        public string? ModifiedBy { get; set; }

        public DateTime? ModifiedDate { get; set; }

        public bool IsDeleted { get; set; } = false;

        [StringLength(256)]
        public string? DeletedBy { get; set; }

        public DateTime? DeletedDate { get; set; }

        // Navigation properties
        public ICollection<ArticleVersion> Versions { get; set; } = new List<ArticleVersion>();
        public ICollection<ArticlePermission> Permissions { get; set; } = new List<ArticlePermission>();
        public ICollection<ArticleComment> Comments { get; set; } = new List<ArticleComment>();
        public ICollection<ArticleLink> Links { get; set; } = new List<ArticleLink>();
    }
}
