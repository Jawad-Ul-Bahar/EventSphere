using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class EventShareLog
    {
        [Key]
        public int ShareId { get; set; }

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
        public string Platform { get; set; } = string.Empty; // Facebook, WhatsApp, Twitter, etc.

        public DateTime ShareTimestamp { get; set; } = DateTime.UtcNow;

        public string? ShareMessage { get; set; }
    }
}
