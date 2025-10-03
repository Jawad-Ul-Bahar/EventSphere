using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace collage.Models
{
    public class UserNotificationPreferences
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual User? User { get; set; }

        // In-app notification preferences
        public bool InAppNotifications { get; set; } = true;
        public bool EmailNotifications { get; set; } = true;
        public bool PushNotifications { get; set; } = true;

        // Event-related notifications
        public bool EventCreated { get; set; } = true;
        public bool EventUpdated { get; set; } = true;
        public bool EventCancelled { get; set; } = true;
        public bool EventReminders { get; set; } = true;
        public bool EventCapacityFull { get; set; } = true;

        // Registration notifications removed as requested

        // System notifications
        public bool SystemAnnouncements { get; set; } = true;
        public bool CertificateAvailable { get; set; } = true;
        public bool FeedbackRequests { get; set; } = true;
        public bool AttendanceMarked { get; set; } = true;

        // Email frequency preferences
        public string EmailFrequency { get; set; } = "immediate"; // immediate, daily, weekly, never

        // Quiet hours and notification days removed as requested

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Helper methods
        public bool ShouldSendNotification(string notificationType)
        {
            if (!InAppNotifications && !EmailNotifications)
                return false;

            return notificationType switch
            {
                "event_created" => EventCreated,
                "event_updated" => EventUpdated,
                "event_cancelled" => EventCancelled,
                "event_reminder" => EventReminders,
                "event_capacity_full" => EventCapacityFull,
                "system_announcement" => SystemAnnouncements,
                "certificate_available" => CertificateAvailable,
                "feedback_request" => FeedbackRequests,
                "attendance_marked" => AttendanceMarked,
                _ => true
            };
        }
    }
}
