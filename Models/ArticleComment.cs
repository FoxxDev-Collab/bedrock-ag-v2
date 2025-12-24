using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models
{
    public class ArticleComment
    {
        public int Id { get; set; }

        public int ArticleId { get; set; } // FK to KnowledgeArticle
        public KnowledgeArticle? Article { get; set; }

        [Required]
        [StringLength(2000)]
        public string Content { get; set; } = string.Empty;

        [StringLength(256)]
        public string? UserId { get; set; } // FK to ApplicationUser
        public ApplicationUser? User { get; set; }

        public int? ParentCommentId { get; set; } // For threaded/nested comments
        public ArticleComment? ParentComment { get; set; }

        public bool IsDeleted { get; set; } = false;

        // Audit fields
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        [StringLength(256)]
        public string? ModifiedBy { get; set; }

        public DateTime? ModifiedDate { get; set; }

        [StringLength(256)]
        public string? DeletedBy { get; set; }

        public DateTime? DeletedDate { get; set; }

        // Navigation properties
        public ICollection<ArticleComment> Replies { get; set; } = new List<ArticleComment>();
    }
}
