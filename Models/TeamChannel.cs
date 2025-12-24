using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Compliance_Tracker.Models
{
    public class TeamChannel
    {
        public int Id { get; set; }

        [Required]
        public int TeamId { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        // True if this is the default "General" channel
        public bool IsDefault { get; set; }

        public DateTime CreatedDate { get; set; }

        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;

        public DateTime? ModifiedDate { get; set; }

        [StringLength(256)]
        public string? ModifiedBy { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation properties
        [ForeignKey("TeamId")]
        public virtual Team? Team { get; set; }

        public virtual ICollection<TeamMessage> Messages { get; set; } = new List<TeamMessage>();
    }
}
