using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class ContentModeration
    {
        [Key]
        public int ModerationId { get; set; }

        [Required]
        public string ContentType { get; set; } = string.Empty; // Event, Feedback, Media, etc.

        public int ContentId { get; set; }

        [Required]
        public string Content { get; set; } = string.Empty;

        [Required]
        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected

        public string? ModerationNotes { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ModeratedAt { get; set; }

        [Required]
        public int SubmittedBy { get; set; }

        [ForeignKey("SubmittedBy")]
        public virtual User Submitter { get; set; } = null!;

        public int? ModeratedBy { get; set; }

        [ForeignKey("ModeratedBy")]
        public virtual User? Moderator { get; set; }

        public string? RejectionReason { get; set; }
    }
}
