using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class Event
    {
        [Key]
        public int EventId { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Category { get; set; } = string.Empty;

        [Required]
        public DateTime Date { get; set; }

        [Required]
        public TimeSpan Time { get; set; }

        [Required]
        [StringLength(100)]
        public string Venue { get; set; } = string.Empty;

        [StringLength(255)]
        public string? BannerImage { get; set; }

        [StringLength(255)]
        public string? ImageUrl { get; set; }

        [StringLength(255)]
        public string? Rulebook { get; set; }

        public int MaxParticipants { get; set; } = 100;

        public bool IsApproved { get; set; } = false;

        public bool IsActive { get; set; } = true;

        public bool IsFree { get; set; } = true;

        public decimal? RegistrationFee { get; set; }

        public decimal? CertificateFee { get; set; }

        public bool CertificateFeeRequired { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public int OrganizerId { get; set; }

        [ForeignKey("OrganizerId")]
        public virtual User Organizer { get; set; } = null!;

        // Navigation properties
        public virtual ICollection<Registration> Registrations { get; set; } = [];
        public virtual ICollection<Attendance> Attendances { get; set; } = [];
        public virtual ICollection<Feedback> Feedbacks { get; set; } = [];
        public virtual ICollection<Certificate> Certificates { get; set; } = [];
        public virtual ICollection<MediaGallery> MediaGallery { get; set; } = [];
        public virtual ICollection<Photo> Photos { get; set; } = [];
        public virtual EventSeating? EventSeating { get; set; }
        public virtual ICollection<EventWaitlist> Waitlist { get; set; } = [];
    }
}
