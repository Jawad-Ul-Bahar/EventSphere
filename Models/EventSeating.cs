using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class EventSeating
    {
        [Key]
        [ForeignKey("Event")]
        public int EventId { get; set; }

        public virtual Event Event { get; set; } = null!;

        [Required]
        public int TotalSeats { get; set; }

        public int SeatsBooked { get; set; } = 0;

        public int SeatsAvailable => TotalSeats - SeatsBooked;

        public bool WaitlistEnabled { get; set; } = true;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
