using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class Photo
    {
        [Key]
        public int PhotoId { get; set; }

        [Required]
        [StringLength(255)]
        public string Title { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        [StringLength(500)]
        public string ImagePath { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string FileName { get; set; } = string.Empty;

        public long FileSize { get; set; }

        [Required]
        [StringLength(50)]
        public string ContentType { get; set; } = string.Empty;

        [Required]
        public int EventId { get; set; }

        [ForeignKey("EventId")]
        public virtual Event Event { get; set; } = null!;

        [Required]
        public int UploadedBy { get; set; }

        [ForeignKey("UploadedBy")]
        public virtual User Uploader { get; set; } = null!;

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        public bool IsApproved { get; set; } = false;

        public bool IsRejected { get; set; } = false;

        public DateTime? ApprovedAt { get; set; }

        public DateTime? RejectedAt { get; set; }

        public int? ApprovedBy { get; set; }

        [ForeignKey("ApprovedBy")]
        public virtual User? Approver { get; set; }

        public int? RejectedBy { get; set; }

        [ForeignKey("RejectedBy")]
        public virtual User? Rejector { get; set; }

        [StringLength(500)]
        public string? RejectionReason { get; set; }

        public bool IsActive { get; set; } = true;

        public int ViewCount { get; set; } = 0;

        public int BookmarkCount { get; set; } = 0;

        // Navigation property for bookmarks
        public virtual ICollection<PhotoBookmark> Bookmarks { get; set; } = new List<PhotoBookmark>();
    }
}
