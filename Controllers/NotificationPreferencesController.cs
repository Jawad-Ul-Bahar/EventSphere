using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using collage.Data;
using collage.Models;

namespace collage.Controllers
{
    [Authorize]
    public class NotificationPreferencesController(ApplicationDbContext context, UserManager<User> userManager) : Controller
    {
        private readonly ApplicationDbContext _context = context;
        private readonly UserManager<User> _userManager = userManager;

        // GET: NotificationPreferences
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            var preferences = await _context.UserNotificationPreferences
                .FirstOrDefaultAsync(p => p.UserId == user.Id);

            if (preferences == null)
            {
                // Create default preferences
                preferences = new UserNotificationPreferences
                {
                    UserId = user.Id,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _context.UserNotificationPreferences.Add(preferences);
                await _context.SaveChangesAsync();
            }

            return View(preferences);
        }

        // POST: NotificationPreferences
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(UserNotificationPreferences model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            if (ModelState.IsValid)
            {
                var preferences = await _context.UserNotificationPreferences
                    .FirstOrDefaultAsync(p => p.UserId == user.Id);

                if (preferences == null)
                {
                    preferences = new UserNotificationPreferences
                    {
                        UserId = user.Id,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.UserNotificationPreferences.Add(preferences);
                }

                // Update preferences
                preferences.InAppNotifications = model.InAppNotifications;
                preferences.EmailNotifications = model.EmailNotifications;
                preferences.PushNotifications = model.PushNotifications;
                preferences.EventCreated = model.EventCreated;
                preferences.EventUpdated = model.EventUpdated;
                preferences.EventCancelled = model.EventCancelled;
                preferences.EventReminders = model.EventReminders;
                preferences.EventCapacityFull = model.EventCapacityFull;
                preferences.SystemAnnouncements = model.SystemAnnouncements;
                preferences.CertificateAvailable = model.CertificateAvailable;
                preferences.FeedbackRequests = model.FeedbackRequests;
                preferences.AttendanceMarked = model.AttendanceMarked;
                preferences.EmailFrequency = model.EmailFrequency;
                preferences.UpdatedAt = DateTime.UtcNow;

                _context.Update(preferences);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Notification preferences updated successfully!";
                return RedirectToAction("Index");
            }

            return View(model);
        }

        // POST: NotificationPreferences/Reset
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reset()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            var preferences = await _context.UserNotificationPreferences
                .FirstOrDefaultAsync(p => p.UserId == user.Id);

            if (preferences != null)
            {
                // Reset to default values
                preferences.InAppNotifications = true;
                preferences.EmailNotifications = true;
                preferences.PushNotifications = true;
                preferences.EventCreated = true;
                preferences.EventUpdated = true;
                preferences.EventCancelled = true;
                preferences.EventReminders = true;
                preferences.EventCapacityFull = true;
                preferences.SystemAnnouncements = true;
                preferences.CertificateAvailable = true;
                preferences.FeedbackRequests = true;
                preferences.AttendanceMarked = true;
                preferences.EmailFrequency = "immediate";
                preferences.UpdatedAt = DateTime.UtcNow;

                _context.Update(preferences);
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Notification preferences reset to default settings!";
            return RedirectToAction("Index");
        }
    }
}
