using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class CalendarSync
    {
        [Key]
        public int SyncId { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual User User { get; set; } = null!;

        [Required]
        public int EventId { get; set; }

        [ForeignKey("EventId")]
        public virtual Event Event { get; set; } = null!;

        [Required]
        [StringLength(50)]
        public string CalendarType { get; set; } = string.Empty; // Google, Outlook, Apple

        public DateTime SyncTimestamp { get; set; } = DateTime.UtcNow;

        [StringLength(500)]
        public string? CalendarUrl { get; set; }
    }
}
