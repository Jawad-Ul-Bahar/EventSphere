using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class Certificate
    {
        [Key]
        public int CertificateId { get; set; }

        [Required]
        public int EventId { get; set; }

        [ForeignKey("EventId")]
        public virtual Event Event { get; set; } = null!;

        [Required]
        public int StudentId { get; set; }

        [ForeignKey("StudentId")]
        public virtual User Student { get; set; } = null!;

        [Required]
        [StringLength(255)]
        public string CertificateUrl { get; set; } = string.Empty;

        public DateTime IssuedOn { get; set; } = DateTime.UtcNow;

        public bool IsDownloaded { get; set; } = false;

        public DateTime? DownloadedOn { get; set; }

        public decimal? CertificateFee { get; set; }

        public bool FeePaid { get; set; } = false;

        public DateTime? FeePaidOn { get; set; }

        [Required]
        [StringLength(20)]
        public string Fee { get; set; } = "Unpaid"; // Possible values: "Paid" / "Unpaid"
    }
}
