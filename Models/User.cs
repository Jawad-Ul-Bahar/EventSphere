using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace collage.Models
{
    public class User : IdentityUser<int>
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(15)]
        public string? Mobile { get; set; }

        [StringLength(100)]
        public string? Department { get; set; }

        [StringLength(50)]
        public string? EnrollmentNo { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string? TwoFactorSecret { get; set; }

        // User Status Management
        public bool IsActive { get; set; } = true;
        
        public DateTime? LastLoginAt { get; set; }
        
        public DateTime? LastRoleUpdateAt { get; set; }
        
        public string? LastRoleUpdatedBy { get; set; }

        // Navigation properties
        public virtual ICollection<Event> OrganizedEvents { get; set; } = [];
        public virtual ICollection<Registration> Registrations { get; set; } = [];
        public virtual ICollection<Attendance> Attendances { get; set; } = [];
        public virtual ICollection<Feedback> Feedbacks { get; set; } = [];
        public virtual ICollection<Certificate> Certificates { get; set; } = [];
        public virtual ICollection<MediaGallery> MediaUploads { get; set; } = [];
        public virtual ICollection<Photo> UploadedPhotos { get; set; } = [];
        public virtual ICollection<PhotoBookmark> PhotoBookmarks { get; set; } = [];
    }

}
