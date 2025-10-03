using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using collage.Data;
using collage.Models;
using collage.Services;
using System.ComponentModel.DataAnnotations;

namespace collage.Controllers
{
    [Authorize(Roles = "Participant")]
    public class DashboardController(ApplicationDbContext context, UserManager<User> userManager, IEmailService emailService) : Controller
    {
        private readonly ApplicationDbContext _context = context;
        private readonly UserManager<User> _userManager = userManager;
        private readonly IEmailService _emailService = emailService;

        // GET: Dashboard
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return NotFound();

            var dashboard = new UserDashboardViewModel
            {
                User = user,
                UpcomingRegistrations = await _context.Registrations
                    .Include(r => r.Event)
                        .ThenInclude(e => e.Organizer)
                    .Where(r => r.StudentId == user.Id && r.Status == "confirmed" && r.Event.Date >= DateTime.Now)
                    .OrderBy(r => r.Event.Date)
                    .Take(5)
                    .ToListAsync(),
                RecentActivity = await _context.Attendances
                    .Include(a => a.Event)
                    .Where(a => a.StudentId == user.Id)
                    .OrderByDescending(a => a.MarkedOn)
                    .Take(5)
                    .ToListAsync(),
                MyFeedback = await _context.Feedbacks
                    .Include(f => f.Event)
                    .Where(f => f.StudentId == user.Id)
                    .OrderByDescending(f => f.SubmittedOn)
                    .Take(5)
                    .ToListAsync(),
                Certificates = await _context.Certificates
                    .Include(c => c.Event)
                    .Where(c => c.StudentId == user.Id)
                    .OrderByDescending(c => c.IssuedOn)
                    .Take(5)
                    .ToListAsync(),
                TotalEventsRegistered = await _context.Registrations
                    .CountAsync(r => r.StudentId == user.Id),
                TotalEventsAttended = await _context.Attendances
                    .CountAsync(a => a.StudentId == user.Id && a.Attended),
                TotalCertificates = await _context.Certificates
                    .CountAsync(c => c.StudentId == user.Id),
                TotalFeedback = await _context.Feedbacks
                    .CountAsync(f => f.StudentId == user.Id)
            };

            return View(dashboard);
        }

        // GET: Dashboard/Profile
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return NotFound();

            return View(user);
        }

        // POST: Dashboard/UpdateProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(UpdateProfileViewModel model)
        {
            if (ModelState.IsValid)
            {
var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

                if (user == null)
                    return NotFound();

                user.FullName = model.FullName;
                user.Mobile = model.Mobile;
                user.Department = model.Department;
                user.EnrollmentNo = model.EnrollmentNo;

                var result = await _userManager.UpdateAsync(user);
                if (result.Succeeded)
                {
                    TempData["Success"] = "Profile updated successfully!";
                    return RedirectToAction("Profile");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View("Profile", model);
        }

        // GET: Dashboard/SavedMedia
        public async Task<IActionResult> SavedMedia()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            // For now, we'll show all media from events the user attended
            var savedMedia = await _context.MediaGallery
                .Include(m => m.Event)
                .Include(m => m.Uploader)
                .Where(m => _context.Attendances
                    .Any(a => a.StudentId == user.Id && a.EventId == m.EventId && a.Attended))
                .OrderByDescending(m => m.UploadedOn)
                .ToListAsync();

            return View(savedMedia);
        }

        // GET: Dashboard/Notifications
        public async Task<IActionResult> Notifications()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            // Get user roles for proper targeting
            var userRoles = await _userManager.GetRolesAsync(user);
            
            var notifications = new List<NotificationViewModel>();

            // Get actual UserNotifications from database with proper targeting
            var userNotifications = await _context.UserNotifications
                .Include(n => n.Creator)
                .Include(n => n.TargetEvent)
                .Where(n => n.IsActive && (n.ExpiresAt == null || n.ExpiresAt > DateTime.UtcNow))
                .Where(n => 
                    // Show notifications targeted to all users
                    n.TargetType == "all" ||
                    // Show notifications targeted to this specific user
                    n.TargetUserId == user.Id ||
                    // Show notifications targeted to user's roles
                    (n.TargetRole != null && userRoles.Contains(n.TargetRole)) ||
                    // Show notifications targeted to event participants (if user is registered for that event)
                    (n.TargetEventId != null && _context.Registrations.Any(r => r.StudentId == user.Id && r.EventId == n.TargetEventId)) ||
                    // Show notifications targeted to organizers (if user is an organizer)
                    (n.TargetRole == "Organizer" && userRoles.Contains("Organizer")) ||
                    // Show notifications targeted to admins (if user is an admin)
                    (n.TargetRole == "Admin" && userRoles.Contains("Admin")) ||
                    // Show notifications targeted to participants (if user is a participant)
                    (n.TargetRole == "Participant" && userRoles.Contains("Participant"))
                )
                .OrderByDescending(n => n.CreatedAt)
                .Take(20)
                .ToListAsync();

            // Convert UserNotifications to NotificationViewModel
            foreach (var notification in userNotifications)
            {
                notifications.Add(new NotificationViewModel
                {
                    Title = notification.Title,
                    Message = notification.Message,
                    Type = notification.Type,
                    CreatedAt = notification.CreatedAt,
                    IsRead = notification.IsRead,
                    ActionUrl = notification.ActionUrl,
                    ActionText = notification.ActionText
                });
            }

            // Add announcements as notifications (keep this for backward compatibility)
            var announcements = await _context.Announcements
                .Include(a => a.Creator)
                .Where(a => a.IsActive && (a.ExpiresAt == null || a.ExpiresAt > DateTime.UtcNow) && 
                           (a.TargetAudience == "All" || 
                            a.TargetAudience == "Participants" ||
                            a.TargetAudience == "Organizers" ||
                            a.TargetAudience == "Admins" ||
                            (a.TargetAudience == "Organizers" && userRoles.Contains("Organizer")) ||
                            (a.TargetAudience == "Admins" && userRoles.Contains("Admin")) ||
                            (a.TargetAudience == "Participants" && userRoles.Contains("Participant"))))
                .OrderByDescending(a => a.Priority)
                .ThenByDescending(a => a.CreatedAt)
                .Take(10)
                .ToListAsync();

            foreach (var announcement in announcements)
            {
                // Check if user has read this announcement
                var hasRead = await _context.AnnouncementReads
                    .AnyAsync(ar => ar.AnnouncementId == announcement.AnnouncementId && ar.UserId == user.Id);

                notifications.Add(new NotificationViewModel
                {
                    Title = announcement.Title,
                    Message = announcement.Message,
                    Type = announcement.Priority == 3 ? "danger" : announcement.Priority == 2 ? "warning" : "info",
                    CreatedAt = announcement.CreatedAt,
                    IsRead = hasRead,
                    AnnouncementId = announcement.AnnouncementId,
                    ActionUrl = announcement.ActionUrl,
                    ActionText = announcement.ActionText
                });
            }

            // Remove duplicates based on title and message
            var distinctNotifications = notifications
                .GroupBy(n => new { n.Title, n.Message })
                .Select(g => g.First())
                .OrderByDescending(n => n.CreatedAt)
                .ToList();

            return View(distinctNotifications);
        }

        // POST: Dashboard/MarkAnnouncementAsRead
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAnnouncementAsRead(int announcementId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            // Check if already read
            var existingRead = await _context.AnnouncementReads
                .FirstOrDefaultAsync(ar => ar.AnnouncementId == announcementId && ar.UserId == user.Id);

            if (existingRead == null)
            {
                var announcementRead = new AnnouncementRead
                {
                    AnnouncementId = announcementId,
                    UserId = user.Id,
                    ReadAt = DateTime.UtcNow
                };

                _context.AnnouncementReads.Add(announcementRead);
                await _context.SaveChangesAsync();
            }

            return Json(new { success = true });
        }

        // GET: Dashboard/CreateTestNotification (for testing)
        [HttpGet]
        public async Task<IActionResult> CreateTestNotification()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            // Check if test notifications already exist to prevent duplicates
            var existingTestNotifications = await _context.UserNotifications
                .Where(n => n.Title.Contains("Welcome to EventSphere") || 
                           n.Title.Contains("New Event Available") ||
                           n.Title.Contains("Organizer Notice") ||
                           n.Title.Contains("Admin Alert") ||
                           n.Title.Contains("Participant Update"))
                .CountAsync();

            if (existingTestNotifications > 0)
            {
                return Json(new { success = false, message = "Test notifications already exist. Clear existing notifications first." });
            }

            var userRoles = await _userManager.GetRolesAsync(user);
            var notifications = new List<UserNotification>();

            // Create test notifications for all user types
            var testNotifications = new List<TestNotificationData>
            {
                new TestNotificationData { Title = "Welcome to EventSphere!", Message = "Welcome to our event management system. Explore upcoming events and register to participate.", Type = "info", TargetType = "all", Priority = 1, TargetRole = null },
                new TestNotificationData { Title = "New Event Available", Message = "TechFest 2024 is now open for registration. Don't miss out on this exciting technical festival!", Type = "event", TargetType = "all", Priority = 2, TargetRole = null },
                new TestNotificationData { Title = "Organizer Notice", Message = "As an organizer, you can create and manage events. Check out the organizer dashboard for more features.", Type = "info", TargetType = "role", TargetRole = "Organizer", Priority = 1 },
                new TestNotificationData { Title = "Admin Alert", Message = "System maintenance scheduled for tonight. Please inform users about potential downtime.", Type = "warning", TargetType = "role", TargetRole = "Admin", Priority = 3 },
                new TestNotificationData { Title = "Participant Update", Message = "New features available for participants! Check out the improved event registration process.", Type = "success", TargetType = "role", TargetRole = "Participant", Priority = 1 }
            };

            foreach (var test in testNotifications)
            {
                var notification = new UserNotification
                {
                    Title = test.Title,
                    Message = test.Message,
                    Type = test.Type,
                    TargetType = test.TargetType,
                    TargetRole = test.TargetRole,
                    Priority = test.Priority,
                    ActionUrl = "/Dashboard/Notifications",
                    ActionText = "View Notifications",
                    IconClass = "fas fa-bell",
                    CreatedBy = null,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true,
                    IsSystemGenerated = true,
                    ExpiresAt = DateTime.UtcNow.AddDays(7)
                };

                notifications.Add(notification);
            }

            _context.UserNotifications.AddRange(notifications);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"Created {notifications.Count} test notifications for all user types!" });
        }

        // GET: Dashboard/ClearDuplicateNotifications (for debugging)
        [HttpGet]
        public async Task<IActionResult> ClearDuplicateNotifications()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            // Find and remove duplicate notifications based on title, message, and target type
            var duplicates = await _context.UserNotifications
                .GroupBy(n => new { n.Title, n.Message, n.TargetType, n.TargetRole })
                .Where(g => g.Count() > 1)
                .SelectMany(g => g.Skip(1)) // Keep the first one, remove the rest
                .ToListAsync();

            if (duplicates.Any())
            {
                _context.UserNotifications.RemoveRange(duplicates);
                await _context.SaveChangesAsync();
                return Json(new { success = true, message = $"Removed {duplicates.Count} duplicate notifications." });
            }
            else
            {
                return Json(new { success = true, message = "No duplicate notifications found." });
            }
        }

        // GET: Dashboard/TestEmail (for testing email functionality)
        [HttpGet]
        public async Task<IActionResult> TestEmail()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            try
            {
                // Test email service
                await _emailService.SendNotificationEmailAsync(
                    user.Email!,
                    "Test Email Notification",
                    "This is a test email to verify that the SMTP email service is working correctly. If you receive this email, the notification system is properly configured!",
                    "info",
                    "/Dashboard/Notifications",
                    "View Notifications"
                );

                return Json(new { success = true, message = $"Test email sent to {user.Email}" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Failed to send test email: {ex.Message}" });
            }
        }

        // GET: Dashboard/DebugNotifications (for debugging)
        [HttpGet]
        public async Task<IActionResult> DebugNotifications()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            var userRoles = await _userManager.GetRolesAsync(user);
            
            // Get all notifications in database
            var allNotifications = await _context.UserNotifications
                .Where(n => n.IsActive)
                .OrderByDescending(n => n.CreatedAt)
                .Take(10)
                .Select(n => new {
                    n.NotificationId,
                    n.Title,
                    n.TargetType,
                    n.TargetRole,
                    n.TargetUserId,
                    n.TargetEventId,
                    n.CreatedAt,
                    n.IsActive
                })
                .ToListAsync();

            return Json(new { 
                success = true, 
                userRoles = userRoles.ToArray(),
                userId = user.Id,
                notifications = allNotifications,
                message = $"Found {allNotifications.Count} notifications in database" 
            });
        }

        // GET: Dashboard/GetProfile (for modal)
        public async Task<IActionResult> GetProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            if (user == null)
                return PartialView("_ProfileError", "User not found");

            // Get user statistics
            var stats = new
            {
                TotalEventsRegistered = await _context.Registrations.CountAsync(r => r.StudentId == user.Id),
                TotalEventsAttended = await _context.Attendances.CountAsync(a => a.StudentId == user.Id && a.Attended),
                TotalCertificates = await _context.Certificates.CountAsync(c => c.StudentId == user.Id),
                TotalFeedback = await _context.Feedbacks.CountAsync(f => f.StudentId == user.Id)
            };

            ViewBag.Stats = stats;
            return PartialView("_ProfileModal", user);
        }

        // POST: Dashboard/UpdateProfileModal
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfileModal(UpdateProfileViewModel model)
        {
            if (ModelState.IsValid)
            {
var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

                if (user == null)
                    return Json(new { success = false, message = "User not found" });

                user.FullName = model.FullName;
                user.Mobile = model.Mobile;
                user.Department = model.Department;
                user.EnrollmentNo = model.EnrollmentNo;

                var result = await _userManager.UpdateAsync(user);
                if (result.Succeeded)
                {
                    return Json(new { success = true, message = "Profile updated successfully!" });
                }

                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                return Json(new { success = false, message = errors });
            }

            var modelErrors = string.Join(", ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return Json(new { success = false, message = modelErrors });
        }

        // GET: Dashboard/Certificates
        public async Task<IActionResult> Certificates()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // Get all certificates for this user
            var certificates = await _context.Certificates
                .Include(c => c.Event)
                    .ThenInclude(e => e.Organizer)
                .Where(c => c.StudentId == user.Id)
                .OrderByDescending(c => c.IssuedOn)
                .ToListAsync();

            // Get attendance records for events where user attended but doesn't have certificate yet
            var attendedEvents = await _context.Attendances
                .Include(a => a.Event)
                    .ThenInclude(e => e.Organizer)
                .Where(a => a.StudentId == user.Id && a.Attended)
                .ToListAsync();

            // Find events where user attended but doesn't have certificate
            var eventsWithoutCertificates = attendedEvents
                .Where(a => !certificates.Any(c => c.EventId == a.EventId))
                .Select(a => new UserCertificateViewModel
                {
                    EventId = a.EventId,
                    EventTitle = a.Event.Title,
                    EventDate = a.Event.Date,
                    OrganizerName = a.Event.Organizer.FullName,
                    AttendedAt = a.MarkedOn,
                    HasCertificate = false,
                    CertificateFee = "Unpaid", // Default for events without certificate record
                    CertificateUrl = null
                })
                .ToList();

            // Convert existing certificates to view model
            var certificateViewModels = certificates.Select(c => new UserCertificateViewModel
            {
                EventId = c.EventId,
                EventTitle = c.Event.Title,
                EventDate = c.Event.Date,
                OrganizerName = c.Event.Organizer.FullName,
                AttendedAt = c.IssuedOn, // Use issued date as attended date for certificates
                HasCertificate = !string.IsNullOrEmpty(c.CertificateUrl),
                CertificateFee = c.Fee,
                CertificateUrl = c.CertificateUrl,
                IssuedOn = c.IssuedOn,
                DownloadedOn = c.DownloadedOn
            }).ToList();

            // Combine both lists
            var allCertificates = certificateViewModels.Concat(eventsWithoutCertificates)
                .OrderByDescending(c => c.EventDate)
                .ToList();

            return View(allCertificates);
        }

        // POST: Dashboard/DownloadCertificate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DownloadCertificate(int certificateId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            var certificate = await _context.Certificates
                .FirstOrDefaultAsync(c => c.CertificateId == certificateId && c.StudentId == user.Id);

            if (certificate == null)
            {
                TempData["Error"] = "Certificate not found or you don't have permission to access it.";
                return RedirectToAction("Certificates");
            }

            if (string.IsNullOrEmpty(certificate.CertificateUrl))
            {
                TempData["Error"] = "Certificate file not available.";
                return RedirectToAction("Certificates");
            }

            // Update download tracking
            certificate.IsDownloaded = true;
            certificate.DownloadedOn = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // Return file for download
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", certificate.CertificateUrl.TrimStart('/'));
            
            if (!System.IO.File.Exists(filePath))
            {
                TempData["Error"] = "Certificate file not found on server.";
                return RedirectToAction("Certificates");
            }

            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            var fileName = $"Certificate_{certificate.Event.Title}_{certificate.IssuedOn:yyyyMMdd}.pdf";

            return File(fileBytes, "application/pdf", fileName);
        }
    }

    public class UserDashboardViewModel
    {
        public User User { get; set; } = null!;
        public List<Registration> UpcomingRegistrations { get; set; } = [];
        public List<Attendance> RecentActivity { get; set; } = [];
        public List<Feedback> MyFeedback { get; set; } = [];
        public List<Certificate> Certificates { get; set; } = [];
        public int TotalEventsRegistered { get; set; }
        public int TotalEventsAttended { get; set; }
        public int TotalCertificates { get; set; }
        public int TotalFeedback { get; set; }
    }

    public class UpdateProfileViewModel
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Phone]
        [StringLength(15)]
        public string? Mobile { get; set; }

        [StringLength(100)]
        public string? Department { get; set; }

        [StringLength(50)]
        public string? EnrollmentNo { get; set; }
    }

    public class NotificationViewModel
    {
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // info, warning, success, danger
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; } = false;
        public int? AnnouncementId { get; set; }
        public string? ActionUrl { get; set; }
        public string? ActionText { get; set; }
    }

    public class TestNotificationData
    {
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string TargetType { get; set; } = string.Empty;
        public string? TargetRole { get; set; }
        public int Priority { get; set; }
    }

    public class UserCertificateViewModel
    {
        public int EventId { get; set; }
        public string EventTitle { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public string OrganizerName { get; set; } = string.Empty;
        public DateTime AttendedAt { get; set; }
        public bool HasCertificate { get; set; }
        public string CertificateFee { get; set; } = "Unpaid";
        public string? CertificateUrl { get; set; }
        public DateTime? IssuedOn { get; set; }
        public DateTime? DownloadedOn { get; set; }
    }
}
