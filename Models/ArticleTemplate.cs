using System.ComponentModel.DataAnnotations;

namespace Compliance_Tracker.Models
{
    public class ArticleTemplate
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        public string Content { get; set; } = string.Empty; // Template content with placeholders

        public int? TeamId { get; set; } // FK to Team (null = global template, accessible to all)
        public Team? Team { get; set; }

        public int? CategoryId { get; set; } // Suggested category for articles using this template
        public KnowledgeCategory? Category { get; set; }

        [StringLength(50)]
        public string? Icon { get; set; } // Bootstrap icon class (e.g., "bi-file-text")

        public bool IsActive { get; set; } = true;

        public int UsageCount { get; set; } = 0; // Track how many articles use this template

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
