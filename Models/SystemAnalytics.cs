using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class SystemAnalytics
    {
        [Key]
        public int AnalyticsId { get; set; }

        [Required]
        public string MetricName { get; set; } = string.Empty;

        [Required]
        public string MetricValue { get; set; } = string.Empty;

        public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

        public string? Category { get; set; }

        public string? Description { get; set; }

        public int? EventId { get; set; }

        [ForeignKey("EventId")]
        public virtual Event? Event { get; set; }

        public int? UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual User? User { get; set; }
    }

    public class UserActivity
    {
        [Key]
        public int ActivityId { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual User User { get; set; } = null!;

        [Required]
        public string Action { get; set; } = string.Empty; // Login, Register, ViewEvent, etc.

        [Required]
        public string Description { get; set; } = string.Empty;

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        public string? IpAddress { get; set; }

        public string? UserAgent { get; set; }

        public int? EventId { get; set; }

        [ForeignKey("EventId")]
        public virtual Event? Event { get; set; }
    }
}
