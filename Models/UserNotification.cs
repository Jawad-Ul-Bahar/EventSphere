using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class UserNotification
    {
        [Key]
        public int NotificationId { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Message { get; set; } = string.Empty;

        [Required]
        public string Type { get; set; } = "info"; // info, success, warning, error, event, system

        [Required]
        public string TargetType { get; set; } = "all"; // all, specific_user, role, event_participants

        public int? TargetUserId { get; set; }

        [ForeignKey("TargetUserId")]
        public virtual User? TargetUser { get; set; }

        public string? TargetRole { get; set; }

        public int? TargetEventId { get; set; }

        [ForeignKey("TargetEventId")]
        public virtual Event? TargetEvent { get; set; }

        public bool IsRead { get; set; } = false;

        public DateTime ReadAt { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ExpiresAt { get; set; }

        public int? CreatedBy { get; set; }

        [ForeignKey("CreatedBy")]
        public virtual User? Creator { get; set; }

        public int Priority { get; set; } = 1; // 1 = Normal, 2 = High, 3 = Urgent

        public string? ActionUrl { get; set; }

        public string? ActionText { get; set; }

        public string? IconClass { get; set; } = "fas fa-bell";

        public bool IsSystemGenerated { get; set; } = false;
    }
}
