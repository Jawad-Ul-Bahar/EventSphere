using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class Announcement
    {
        [Key]
        public int AnnouncementId { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Message { get; set; } = string.Empty;

        [Required]
        public string TargetAudience { get; set; } = "All"; // All, Participants, Organizers, Admins

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ExpiresAt { get; set; }

        [Required]
        public int CreatedBy { get; set; } 

        [ForeignKey("CreatedBy")]
        public virtual User? Creator { get; set; }

        public int Priority { get; set; } = 1; // 1 = Normal, 2 = High, 3 = Urgent

        public string? ActionUrl { get; set; }

        public string? ActionText { get; set; }
    }
}
