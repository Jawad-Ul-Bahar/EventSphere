using System.Net;
using System.Net.Mail;
using System.Text;

namespace collage.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string to, string subject, string body, bool isHtml = true);
        Task SendEventNotificationEmailAsync(string to, string eventTitle, string eventDate, string eventVenue, string message);
        Task SendRegistrationConfirmationEmailAsync(string to, string eventTitle, string eventDate, string eventVenue);
        Task SendEventReminderEmailAsync(string to, string eventTitle, string eventDate, string eventVenue, int daysBefore);
        Task SendSystemAnnouncementEmailAsync(string to, string title, string message);
        Task SendNotificationEmailAsync(string to, string title, string message, string type, string? actionUrl = null, string? actionText = null);
        Task SendBulkNotificationEmailAsync(List<string> recipients, string title, string message, string type, string? actionUrl = null, string? actionText = null);
        Task SendEventApprovalEmailAsync(string to, string eventTitle, bool isApproved, string? reason = null);
        Task SendFeedbackNotificationEmailAsync(string to, string eventTitle, string feedbackMessage, int rating);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(string to, string subject, string body, bool isHtml = true)
        {
            try
            {
                var smtpHost = _configuration["EmailSettings:SmtpHost"] ?? "smtp.gmail.com";
                var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
                var smtpUsername = _configuration["EmailSettings:SmtpUsername"];
                var smtpPassword = _configuration["EmailSettings:SmtpPassword"];
                var fromEmail = _configuration["EmailSettings:FromEmail"] ?? "noreply@eventsphere.com";
                var fromName = _configuration["EmailSettings:FromName"] ?? "EventSphere";

                if (string.IsNullOrEmpty(smtpUsername) || string.IsNullOrEmpty(smtpPassword))
                {
                    _logger.LogWarning("Email configuration is missing. Email will not be sent.");
                    return;
                }

                using var client = new SmtpClient(smtpHost, smtpPort);
                client.EnableSsl = true;
                client.Credentials = new NetworkCredential(smtpUsername, smtpPassword);

                using var message = new MailMessage();
                message.From = new MailAddress(fromEmail, fromName);
                message.To.Add(to);
                message.Subject = subject;
                message.Body = body;
                message.IsBodyHtml = isHtml;
                message.BodyEncoding = Encoding.UTF8;
                message.SubjectEncoding = Encoding.UTF8;

                await client.SendMailAsync(message);
                _logger.LogInformation($"Email sent successfully to {to}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send email to {to}");
                throw;
            }
        }

        public async Task SendEventNotificationEmailAsync(string to, string eventTitle, string eventDate, string eventVenue, string message)
        {
            var subject = $"EventSphere: {eventTitle}";
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
                    <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                        <div style='background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0;'>
                            <h1 style='margin: 0; font-size: 28px;'>EventSphere</h1>
                            <p style='margin: 10px 0 0 0; opacity: 0.9;'>Your Gateway to College Events</p>
                        </div>
                        <div style='background: #f8f9fa; padding: 30px; border-radius: 0 0 10px 10px;'>
                            <h2 style='color: #667eea; margin-top: 0;'>{eventTitle}</h2>
                            <div style='background: white; padding: 20px; border-radius: 8px; margin: 20px 0; box-shadow: 0 2px 4px rgba(0,0,0,0.1);'>
                                <p style='margin: 0 0 15px 0; font-size: 16px;'>{message}</p>
                                <div style='border-top: 1px solid #eee; padding-top: 15px; margin-top: 15px;'>
                                    <p style='margin: 5px 0;'><strong>📅 Date:</strong> {eventDate}</p>
                                    <p style='margin: 5px 0;'><strong>📍 Venue:</strong> {eventVenue}</p>
                                </div>
                            </div>
                            <div style='text-align: center; margin-top: 30px;'>
                                <a href='{_configuration["AppSettings:BaseUrl"]}/Events' style='background: #667eea; color: white; padding: 12px 30px; text-decoration: none; border-radius: 25px; display: inline-block; font-weight: bold;'>View All Events</a>
                            </div>
                        </div>
                        <div style='text-align: center; margin-top: 20px; color: #666; font-size: 12px;'>
                            <p>This email was sent by EventSphere. If you no longer wish to receive these emails, please contact support.</p>
                        </div>
                    </div>
                </body>
                </html>";

            await SendEmailAsync(to, subject, body);
        }

        public async Task SendRegistrationConfirmationEmailAsync(string to, string eventTitle, string eventDate, string eventVenue)
        {
            var subject = $"Registration Confirmed: {eventTitle}";
            var message = $"Your registration for '{eventTitle}' has been confirmed. We look forward to seeing you at the event!";
            
            await SendEventNotificationEmailAsync(to, eventTitle, eventDate, eventVenue, message);
        }

        public async Task SendEventReminderEmailAsync(string to, string eventTitle, string eventDate, string eventVenue, int daysBefore)
        {
            var subject = $"Event Reminder: {eventTitle}";
            var message = daysBefore == 0 
                ? $"Don't forget! '{eventTitle}' is happening today. We can't wait to see you there!"
                : $"Just a friendly reminder that '{eventTitle}' is coming up in {daysBefore} day(s).";
            
            await SendEventNotificationEmailAsync(to, eventTitle, eventDate, eventVenue, message);
        }

        public async Task SendSystemAnnouncementEmailAsync(string to, string title, string message)
        {
            var subject = $"EventSphere Announcement: {title}";
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
                    <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                        <div style='background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0;'>
                            <h1 style='margin: 0; font-size: 28px;'>EventSphere</h1>
                            <p style='margin: 10px 0 0 0; opacity: 0.9;'>Important Announcement</p>
                        </div>
                        <div style='background: #f8f9fa; padding: 30px; border-radius: 0 0 10px 10px;'>
                            <h2 style='color: #667eea; margin-top: 0;'>{title}</h2>
                            <div style='background: white; padding: 20px; border-radius: 8px; margin: 20px 0; box-shadow: 0 2px 4px rgba(0,0,0,0.1);'>
                                <p style='margin: 0; font-size: 16px;'>{message}</p>
                            </div>
                            <div style='text-align: center; margin-top: 30px;'>
                                <a href='{_configuration["AppSettings:BaseUrl"]}' style='background: #667eea; color: white; padding: 12px 30px; text-decoration: none; border-radius: 25px; display: inline-block; font-weight: bold;'>Visit EventSphere</a>
                            </div>
                        </div>
                        <div style='text-align: center; margin-top: 20px; color: #666; font-size: 12px;'>
                            <p>This email was sent by EventSphere. If you no longer wish to receive these emails, please contact support.</p>
                        </div>
                    </div>
                </body>
                </html>";

            await SendEmailAsync(to, subject, body);
        }

        public async Task SendNotificationEmailAsync(string to, string title, string message, string type, string? actionUrl = null, string? actionText = null)
        {
            var subject = $"EventSphere Notification: {title}";
            var icon = GetIconForType(type);
            var color = GetColorForType(type);
            
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
                    <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                        <div style='background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0;'>
                            <h1 style='margin: 0; font-size: 28px;'>EventSphere</h1>
                            <p style='margin: 10px 0 0 0; opacity: 0.9;'>Notification Center</p>
                        </div>
                        <div style='background: #f8f9fa; padding: 30px; border-radius: 0 0 10px 10px;'>
                            <div style='background: white; padding: 20px; border-radius: 8px; margin: 20px 0; box-shadow: 0 2px 4px rgba(0,0,0,0.1); border-left: 4px solid {color};'>
                                <div style='display: flex; align-items: center; margin-bottom: 15px;'>
                                    <span style='font-size: 24px; margin-right: 10px;'>{icon}</span>
                                    <h2 style='color: {color}; margin: 0;'>{title}</h2>
                                </div>
                                <p style='margin: 0; font-size: 16px;'>{message}</p>
                            </div>
                            {(actionUrl != null && actionText != null ? $@"
                            <div style='text-align: center; margin-top: 30px;'>
                                <a href='{_configuration["AppSettings:BaseUrl"]}{actionUrl}' style='background: {color}; color: white; padding: 12px 30px; text-decoration: none; border-radius: 25px; display: inline-block; font-weight: bold;'>{actionText}</a>
                            </div>" : "")}
                        </div>
                        <div style='text-align: center; margin-top: 20px; color: #666; font-size: 12px;'>
                            <p>This email was sent by EventSphere. If you no longer wish to receive these emails, please contact support.</p>
                        </div>
                    </div>
                </body>
                </html>";

            await SendEmailAsync(to, subject, body);
        }

        public async Task SendBulkNotificationEmailAsync(List<string> recipients, string title, string message, string type, string? actionUrl = null, string? actionText = null)
        {
            var tasks = recipients.Select(recipient => 
                SendNotificationEmailAsync(recipient, title, message, type, actionUrl, actionText));
            
            await Task.WhenAll(tasks);
            _logger.LogInformation($"Bulk notification email sent to {recipients.Count} recipients");
        }

        public async Task SendEventApprovalEmailAsync(string to, string eventTitle, bool isApproved, string? reason = null)
        {
            var subject = $"EventSphere: Event {(isApproved ? "Approved" : "Rejected")} - {eventTitle}";
            var icon = isApproved ? "✅" : "❌";
            var color = isApproved ? "#28a745" : "#dc3545";
            var statusText = isApproved ? "approved" : "rejected";
            
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
                    <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                        <div style='background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0;'>
                            <h1 style='margin: 0; font-size: 28px;'>EventSphere</h1>
                            <p style='margin: 10px 0 0 0; opacity: 0.9;'>Event Status Update</p>
                        </div>
                        <div style='background: #f8f9fa; padding: 30px; border-radius: 0 0 10px 10px;'>
                            <div style='background: white; padding: 20px; border-radius: 8px; margin: 20px 0; box-shadow: 0 2px 4px rgba(0,0,0,0.1); border-left: 4px solid {color};'>
                                <div style='display: flex; align-items: center; margin-bottom: 15px;'>
                                    <span style='font-size: 24px; margin-right: 10px;'>{icon}</span>
                                    <h2 style='color: {color}; margin: 0;'>Event {statusText.ToUpper()}</h2>
                                </div>
                                <h3 style='color: #333; margin: 0 0 15px 0;'>{eventTitle}</h3>
                                <p style='margin: 0; font-size: 16px;'>
                                    Your event '{eventTitle}' has been {statusText} by the admin.
                                    {(reason != null ? $"<br><br><strong>Reason:</strong> {reason}" : "")}
                                </p>
                            </div>
                            <div style='text-align: center; margin-top: 30px;'>
                                <a href='{_configuration["AppSettings:BaseUrl"]}/Organization' style='background: {color}; color: white; padding: 12px 30px; text-decoration: none; border-radius: 25px; display: inline-block; font-weight: bold;'>View Organizer Panel</a>
                            </div>
                        </div>
                        <div style='text-align: center; margin-top: 20px; color: #666; font-size: 12px;'>
                            <p>This email was sent by EventSphere. If you no longer wish to receive these emails, please contact support.</p>
                        </div>
                    </div>
                </body>
                </html>";

            await SendEmailAsync(to, subject, body);
        }

        public async Task SendFeedbackNotificationEmailAsync(string to, string eventTitle, string feedbackMessage, int rating)
        {
            var subject = $"EventSphere: New Feedback Received - {eventTitle}";
            var stars = new string('⭐', rating);
            
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
                    <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                        <div style='background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0;'>
                            <h1 style='margin: 0; font-size: 28px;'>EventSphere</h1>
                            <p style='margin: 10px 0 0 0; opacity: 0.9;'>New Feedback Received</p>
                        </div>
                        <div style='background: #f8f9fa; padding: 30px; border-radius: 0 0 10px 10px;'>
                            <div style='background: white; padding: 20px; border-radius: 8px; margin: 20px 0; box-shadow: 0 2px 4px rgba(0,0,0,0.1);'>
                                <h2 style='color: #667eea; margin-top: 0;'>📝 New Feedback</h2>
                                <h3 style='color: #333; margin: 0 0 15px 0;'>{eventTitle}</h3>
                                <div style='margin: 15px 0;'>
                                    <strong>Rating:</strong> {stars} ({rating}/5)
                                </div>
                                <div style='background: #f8f9fa; padding: 15px; border-radius: 5px; margin: 15px 0;'>
                                    <strong>Feedback:</strong><br>
                                    {feedbackMessage}
                                </div>
                            </div>
                            <div style='text-align: center; margin-top: 30px;'>
                                <a href='{_configuration["AppSettings:BaseUrl"]}/Organization' style='background: #667eea; color: white; padding: 12px 30px; text-decoration: none; border-radius: 25px; display: inline-block; font-weight: bold;'>View Organizer Panel</a>
                            </div>
                        </div>
                        <div style='text-align: center; margin-top: 20px; color: #666; font-size: 12px;'>
                            <p>This email was sent by EventSphere. If you no longer wish to receive these emails, please contact support.</p>
                        </div>
                    </div>
                </body>
                </html>";

            await SendEmailAsync(to, subject, body);
        }

        private string GetIconForType(string type)
        {
            return type.ToLower() switch
            {
                "success" => "✅",
                "warning" => "⚠️",
                "error" => "❌",
                "info" => "ℹ️",
                "event" => "📅",
                "system" => "🔔",
                "registration" => "📝",
                "feedback" => "💬",
                "approval" => "✅",
                _ => "🔔"
            };
        }

        private string GetColorForType(string type)
        {
            return type.ToLower() switch
            {
                "success" => "#28a745",
                "warning" => "#ffc107",
                "error" => "#dc3545",
                "info" => "#17a2b8",
                "event" => "#667eea",
                "system" => "#6c757d",
                "registration" => "#28a745",
                "feedback" => "#17a2b8",
                "approval" => "#28a745",
                _ => "#667eea"
            };
        }
    }
}
