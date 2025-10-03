using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class Registration
    {
        [Key]
        public int RegistrationId { get; set; }

        [Required]
        public int EventId { get; set; }

        [ForeignKey("EventId")]
        public virtual Event Event { get; set; } = null!;

        [Required]
        public int StudentId { get; set; }

        [ForeignKey("StudentId")]
        public virtual User Student { get; set; } = null!;

        public DateTime RegisteredOn { get; set; } = DateTime.UtcNow;

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "confirmed"; // confirmed, cancelled, waitlist

        public bool CertificateRequested { get; set; } = false;

        public decimal? CertificateFee { get; set; }

        public bool CertificateFeePaid { get; set; } = false;

        public DateTime? CertificateFeePaidOn { get; set; }

        public string? PaymentReference { get; set; }
    }
}
