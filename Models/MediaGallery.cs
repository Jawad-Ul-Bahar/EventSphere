using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class MediaGallery
    {
        [Key]
        public int MediaId { get; set; }

        [Required]
        public int EventId { get; set; }

        [ForeignKey("EventId")]
        public virtual Event Event { get; set; } = null!;

        [Required]
        [StringLength(20)]
        public string FileType { get; set; } = string.Empty; // image, video

        [Required]
        [StringLength(255)]
        public string FileUrl { get; set; } = string.Empty;

        [Required]
        public int UploadedBy { get; set; }

        [ForeignKey("UploadedBy")]
        public virtual User Uploader { get; set; } = null!;

        [StringLength(150)]
        public string? Caption { get; set; }

        public DateTime UploadedOn { get; set; } = DateTime.UtcNow;

        public bool IsApproved { get; set; } = true;
    }
}
