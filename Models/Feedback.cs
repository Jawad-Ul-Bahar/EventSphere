using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class Feedback
    {
        [Key]
        public int FeedbackId { get; set; }

        [Required]
        public int EventId { get; set; }

        [ForeignKey("EventId")]
        public virtual Event Event { get; set; } = null!;

        [Required]
        public int StudentId { get; set; }

        [ForeignKey("StudentId")]
        public virtual User Student { get; set; } = null!;

        [Required]
        [Range(1, 5)]
        public int Rating { get; set; }

        public string? Comments { get; set; }

        public DateTime SubmittedOn { get; set; } = DateTime.UtcNow;

        // Additional rating components
        [Range(1, 5)]
        public int? VenueRating { get; set; }

        [Range(1, 5)]
        public int? CoordinationRating { get; set; }

        [Range(1, 5)]
        public int? TechnicalRating { get; set; }

        [Range(1, 5)]
        public int? HospitalityRating { get; set; }

        // Moderation fields
        public bool IsApproved { get; set; } = true;
        public bool IsModerated { get; set; } = false;
        public string? ModeratorNotes { get; set; }
        public DateTime? ModeratedAt { get; set; }
        public string? ModeratedBy { get; set; }
        public bool IsAnonymous { get; set; } = false;
    }
}
