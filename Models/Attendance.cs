using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class Attendance
    {
        [Key]
        public int AttendanceId { get; set; }

        [Required]
        public int EventId { get; set; }

        [ForeignKey("EventId")]
        public virtual Event Event { get; set; } = null!;

        [Required]
        public int StudentId { get; set; }

        [ForeignKey("StudentId")]
        public virtual User Student { get; set; } = null!;

        public bool Attended { get; set; } = false;

        public DateTime MarkedOn { get; set; } = DateTime.UtcNow;

        [StringLength(255)]
        public string? QRCode { get; set; }
    }
}
