using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Compliance_Tracker.Models
{
    /// <summary>
    /// Message importance levels for team communication
    /// </summary>
    public enum MessageType
    {
        Normal = 0,      // Standard message
        Important = 1,   // Important - shown with info indicator
        Urgent = 2,      // Urgent - shown with warning indicator
        Critical = 3     // Critical - shown with alert indicator
    }

    public class TeamMessage
    {
        public int Id { get; set; }

        [Required]
        public int TeamId { get; set; }

        [Required]
        public int ChannelId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(2000, MinimumLength = 1)]
        public string Content { get; set; } = string.Empty;

        public MessageType Type { get; set; } = MessageType.Normal;

        public DateTime CreatedDate { get; set; }

        public DateTime? ModifiedDate { get; set; }

        public bool IsEdited { get; set; }

        public bool IsDeleted { get; set; }

        // Optional: For referencing other entities (POAMs, WorkItems, Assets)
        public string? ReferencedEntityType { get; set; }

        public int? ReferencedEntityId { get; set; }

        // Navigation properties
        [ForeignKey("TeamId")]
        public virtual Team? Team { get; set; }

        [ForeignKey("ChannelId")]
        public virtual TeamChannel? Channel { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }
    }
}
