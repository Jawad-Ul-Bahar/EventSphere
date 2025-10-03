using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class PhotoBookmark
    {
        [Key]
        public int BookmarkId { get; set; }

        [Required]
        public int PhotoId { get; set; }

        [ForeignKey("PhotoId")]
        public virtual Photo Photo { get; set; } = null!;

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual User User { get; set; } = null!;

        public DateTime BookmarkedAt { get; set; } = DateTime.UtcNow;
    }
}
