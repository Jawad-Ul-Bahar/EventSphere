using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using collage.Data;
using collage.Models;
using collage.Services;

namespace collage.Controllers
{
    [Authorize]
    public class SmtpController(ApplicationDbContext context, UserManager<User> userManager, IEmailService emailService) : Controller
    {
        private readonly ApplicationDbContext _context = context;
        private readonly UserManager<User> _userManager = userManager;
        private readonly IEmailService _emailService = emailService;

        // GET: Smtp/Index
        public IActionResult Index()
        {
            return View();
        }

        // GET: Smtp/TestEmail
        [HttpGet]
        public async Task<IActionResult> TestEmail()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            try
            {
                await _emailService.SendNotificationEmailAsync(
                    user.Email!,
                    "SMTP Test Email",
                    "This is a test email to verify that the SMTP service is working correctly. If you receive this email, the SMTP configuration is properly set up!",
                    "info",
                    "/Smtp/Index",
                    "View SMTP Dashboard"
                );

                return Json(new { success = true, message = $"Test email sent successfully to {user.Email}" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Failed to send test email: {ex.Message}" });
            }
        }

        // POST: Smtp/SendBulkEmail
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendBulkEmail(string title, string message, string type, string targetType, string? targetRole = null)
        {
            try
            {
                List<string> recipients = [];

                switch (targetType.ToLower())
                {
                    case "all":
                        recipients = await _context.Users
                            .Where(u => u.IsActive && !string.IsNullOrEmpty(u.Email))
                            .Select(u => u.Email!)
                            .ToListAsync();
                        break;

                    case "role":
                        if (!string.IsNullOrEmpty(targetRole))
                        {
                            var usersInRole = await _userManager.GetUsersInRoleAsync(targetRole);
                            recipients = usersInRole
                                .Where(u => u.IsActive && !string.IsNullOrEmpty(u.Email))
                                .Select(u => u.Email!)
                                .ToList();
                        }
                        break;

                    case "organizers":
                        var organizers = await _userManager.GetUsersInRoleAsync("Organizer");
                        recipients = organizers
                            .Where(u => u.IsActive && !string.IsNullOrEmpty(u.Email))
                            .Select(u => u.Email!)
                            .ToList();
                        break;

                    case "participants":
                        var participants = await _userManager.GetUsersInRoleAsync("Participant");
                        recipients = participants
                            .Where(u => u.IsActive && !string.IsNullOrEmpty(u.Email))
                            .Select(u => u.Email!)
                            .ToList();
                        break;

                    case "admins":
                        var admins = await _userManager.GetUsersInRoleAsync("Admin");
                        recipients = admins
                            .Where(u => u.IsActive && !string.IsNullOrEmpty(u.Email))
                            .Select(u => u.Email!)
                            .ToList();
                        break;

                    default:
                        return Json(new { success = false, message = "Invalid target type" });
                }

                if (!recipients.Any())
                {
                    return Json(new { success = false, message = "No recipients found for the specified criteria" });
                }

                await _emailService.SendBulkNotificationEmailAsync(recipients, title, message, type);

                return Json(new { 
                    success = true, 
                    message = $"Bulk email sent successfully to {recipients.Count} recipients",
                    recipientCount = recipients.Count
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Failed to send bulk email: {ex.Message}" });
            }
        }

        // POST: Smtp/SendEventEmail
        [HttpPost]
        [Authorize(Roles = "Admin,Organizer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendEventEmail(int eventId, string emailType, string? customMessage = null)
        {
            try
            {
                var eventItem = await _context.Events
                    .Include(e => e.Organizer)
                    .FirstOrDefaultAsync(e => e.EventId == eventId);

                if (eventItem == null)
                {
                    return Json(new { success = false, message = "Event not found" });
                }

                // Check if user is admin or the event organizer
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                var userRoles = await _userManager.GetRolesAsync(user);
                if (!userRoles.Contains("Admin") && eventItem.OrganizerId != user.Id)
                {
                    return Json(new { success = false, message = "You can only send emails for your own events" });
                }

                // Get event participants
                var participants = await _context.Registrations
                    .Include(r => r.Student)
                    .Where(r => r.EventId == eventId)
                    .Select(r => r.Student.Email!)
                    .Where(email => !string.IsNullOrEmpty(email))
                    .ToListAsync();

                if (!participants.Any())
                {
                    return Json(new { success = false, message = "No participants found for this event" });
                }

                string title, message;
                switch (emailType.ToLower())
                {
                    case "reminder":
                        title = $"Event Reminder: {eventItem.Title}";
                        message = customMessage ?? $"Don't forget! '{eventItem.Title}' is happening on {eventItem.Date:MMMM dd, yyyy} at {eventItem.Time:HH:mm} in {eventItem.Venue}.";
                        break;

                    case "update":
                        title = $"Event Update: {eventItem.Title}";
                        message = customMessage ?? $"There has been an update to '{eventItem.Title}'. Please check the event details for more information.";
                        break;

                    case "cancellation":
                        title = $"Event Cancelled: {eventItem.Title}";
                        message = customMessage ?? $"We regret to inform you that '{eventItem.Title}' has been cancelled. We apologize for any inconvenience.";
                        break;

                    case "confirmation":
                        title = $"Event Confirmation: {eventItem.Title}";
                        message = customMessage ?? $"Your registration for '{eventItem.Title}' has been confirmed. We look forward to seeing you at the event!";
                        break;

                    default:
                        return Json(new { success = false, message = "Invalid email type" });
                }

                await _emailService.SendBulkNotificationEmailAsync(participants, title, message, "event", $"/Events/Details/{eventId}", "View Event");

                return Json(new { 
                    success = true, 
                    message = $"Event email sent successfully to {participants.Count} participants",
                    recipientCount = participants.Count
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Failed to send event email: {ex.Message}" });
            }
        }

        // GET: Smtp/EmailStats
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> EmailStats()
        {
            try
            {
                var totalUsers = await _context.Users
                    .Where(u => u.IsActive && !string.IsNullOrEmpty(u.Email))
                    .CountAsync();

                var organizers = await _userManager.GetUsersInRoleAsync("Organizer");
                var organizerCount = organizers.Count(u => u.IsActive && !string.IsNullOrEmpty(u.Email));

                var participants = await _userManager.GetUsersInRoleAsync("Participant");
                var participantCount = participants.Count(u => u.IsActive && !string.IsNullOrEmpty(u.Email));

                var admins = await _userManager.GetUsersInRoleAsync("Admin");
                var adminCount = admins.Count(u => u.IsActive && !string.IsNullOrEmpty(u.Email));

                var totalEvents = await _context.Events.CountAsync();
                var activeEvents = await _context.Events.CountAsync(e => e.IsActive);

                var stats = new
                {
                    totalUsers,
                    organizerCount,
                    participantCount,
                    adminCount,
                    totalEvents,
                    activeEvents,
                    usersWithoutEmail = await _context.Users.CountAsync(u => u.IsActive && string.IsNullOrEmpty(u.Email))
                };

                return Json(new { success = true, data = stats });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Failed to get email stats: {ex.Message}" });
            }
        }

        // POST: Smtp/SendSystemAnnouncement
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendSystemAnnouncement(string title, string message, string targetType)
        {
            try
            {
                List<string> recipients = [];

                switch (targetType.ToLower())
                {
                    case "all":
                        recipients = await _context.Users
                            .Where(u => u.IsActive && !string.IsNullOrEmpty(u.Email))
                            .Select(u => u.Email!)
                            .ToListAsync();
                        break;

                    case "organizers":
                        var organizers = await _userManager.GetUsersInRoleAsync("Organizer");
                        recipients = organizers
                            .Where(u => u.IsActive && !string.IsNullOrEmpty(u.Email))
                            .Select(u => u.Email!)
                            .ToList();
                        break;

                    case "participants":
                        var participants = await _userManager.GetUsersInRoleAsync("Participant");
                        recipients = participants
                            .Where(u => u.IsActive && !string.IsNullOrEmpty(u.Email))
                            .Select(u => u.Email!)
                            .ToList();
                        break;

                    case "admins":
                        var admins = await _userManager.GetUsersInRoleAsync("Admin");
                        recipients = admins
                            .Where(u => u.IsActive && !string.IsNullOrEmpty(u.Email))
                            .Select(u => u.Email!)
                            .ToList();
                        break;

                    default:
                        return Json(new { success = false, message = "Invalid target type" });
                }

                if (!recipients.Any())
                {
                    return Json(new { success = false, message = "No recipients found" });
                }

                await _emailService.SendBulkNotificationEmailAsync(recipients, title, message, "system");

                return Json(new { 
                    success = true, 
                    message = $"System announcement sent to {recipients.Count} recipients",
                    recipientCount = recipients.Count
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Failed to send system announcement: {ex.Message}" });
            }
        }

        // GET: Smtp/TestSmtpConnection
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> TestSmtpConnection()
        {
            try
            {
                // Try to send a test email to verify SMTP connection
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                await _emailService.SendEmailAsync(
                    user.Email!,
                    "SMTP Connection Test",
                    "This is a test email to verify SMTP connection. If you receive this email, the SMTP server is properly configured.",
                    false // Send as plain text for testing
                );

                return Json(new { success = true, message = "SMTP connection test successful" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"SMTP connection test failed: {ex.Message}" });
            }
        }

        // GET: Smtp/GetEvents
        [HttpGet]
        [Authorize(Roles = "Admin,Organizer")]
        public async Task<IActionResult> GetEvents()
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Json(new { success = false, message = "User not found" });

                var userRoles = await _userManager.GetRolesAsync(user);
                
                var events = await _context.Events
                    .Where(e => e.IsActive && (userRoles.Contains("Admin") || e.OrganizerId == user.Id))
                    .Select(e => new { e.EventId, e.Title, e.Date, e.Venue })
                    .OrderByDescending(e => e.Date)
                    .ToListAsync();

                return Json(new { success = true, data = events });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Failed to load events: {ex.Message}" });
            }
        }
    }
}
