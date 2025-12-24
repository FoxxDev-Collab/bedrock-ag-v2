using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models
{
    public class KnowledgeCategory
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        public int TeamId { get; set; } // FK to Team (team-scoped categories)
        public Team? Team { get; set; }

        public int? ParentCategoryId { get; set; } // For nested categories/sub-categories
        public KnowledgeCategory? ParentCategory { get; set; }

        [StringLength(50)]
        public string? Color { get; set; } // For visual identification (e.g., "#1e9df1")

        [StringLength(50)]
        public string? Icon { get; set; } // Bootstrap icon class (e.g., "bi-book")

        public int DisplayOrder { get; set; } = 0; // For custom ordering

        public bool IsActive { get; set; } = true;

        // Audit fields
        [Required]
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        [StringLength(256)]
        public string? ModifiedBy { get; set; }

        public DateTime? ModifiedDate { get; set; }

        // Navigation properties
        public ICollection<KnowledgeArticle> Articles { get; set; } = new List<KnowledgeArticle>();
        public ICollection<KnowledgeCategory> SubCategories { get; set; } = new List<KnowledgeCategory>();
    }
}
