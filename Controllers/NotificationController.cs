using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using collage.Data;
using collage.Models;
using System.ComponentModel.DataAnnotations;

namespace collage.Controllers
{
    [Authorize]
    public class NotificationController(ApplicationDbContext context, UserManager<User> userManager) : Controller
    {
        private readonly ApplicationDbContext _context = context;
        private readonly UserManager<User> _userManager = userManager;

        // GET: Notification/Index
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // Get user roles first
            var userRoles = await _userManager.GetRolesAsync(user);
            
            var notifications = await _context.UserNotifications
                .Include(n => n.Creator)
                .Include(n => n.TargetEvent)
                .Where(n => (n.TargetType == "all" || 
                            n.TargetUserId == user.Id || 
                            (n.TargetRole != null && userRoles.Contains(n.TargetRole)) ||
                            (n.TargetEventId != null && _context.Registrations.Any(r => r.StudentId == user.Id && r.EventId == n.TargetEventId))))
                .Where(n => n.IsActive && (n.ExpiresAt == null || n.ExpiresAt > DateTime.UtcNow))
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            return View(notifications);
        }

        // GET: Notification/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var notification = await _context.UserNotifications
                .Include(n => n.Creator)
                .Include(n => n.TargetEvent)
                .FirstOrDefaultAsync(n => n.NotificationId == id);

            if (notification == null)
            {
                return NotFound();
            }

            // Mark as read
            if (!notification.IsRead)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.UtcNow;
                _context.Update(notification);
                await _context.SaveChangesAsync();
            }

            return View(notification);
        }

        // POST: Notification/MarkAsRead
        [HttpPost]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            var notification = await _context.UserNotifications
                .FirstOrDefaultAsync(n => n.NotificationId == id);

            if (notification != null)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.UtcNow;
                _context.Update(notification);
                await _context.SaveChangesAsync();
            }

            return Json(new { success = true });
        }

        // POST: Notification/MarkAllAsRead
        [HttpPost]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // Get user roles first
            var userRoles = await _userManager.GetRolesAsync(user);
            
            var unreadNotifications = await _context.UserNotifications
                .Where(n => (n.TargetType == "all" || 
                            n.TargetUserId == user.Id || 
                            (n.TargetRole != null && userRoles.Contains(n.TargetRole)) ||
                            (n.TargetEventId != null && _context.Registrations.Any(r => r.StudentId == user.Id && r.EventId == n.TargetEventId))))
                .Where(n => n.IsActive && !n.IsRead)
                .ToListAsync();

            foreach (var notification in unreadNotifications)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.UtcNow;
            }

            _context.UpdateRange(unreadNotifications);
            await _context.SaveChangesAsync();

            return Json(new { success = true, count = unreadNotifications.Count });
        }

        // GET: Notification/UnreadCount
        [HttpGet]
        public async Task<IActionResult> UnreadCount()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // Get user roles first
            var userRoles = await _userManager.GetRolesAsync(user);
            
            var unreadCount = await _context.UserNotifications
                .Where(n => (n.TargetType == "all" || 
                            n.TargetUserId == user.Id || 
                            (n.TargetRole != null && userRoles.Contains(n.TargetRole)) ||
                            (n.TargetEventId != null && _context.Registrations.Any(r => r.StudentId == user.Id && r.EventId == n.TargetEventId))))
                .Where(n => n.IsActive && !n.IsRead && (n.ExpiresAt == null || n.ExpiresAt > DateTime.UtcNow))
                .CountAsync();

            return Json(new { count = unreadCount });
        }

        // GET: Notification/Manage (Admin/Organizer only)
        [Authorize(Roles = "Admin,Organizer")]
        public async Task<IActionResult> Manage()
        {
            var notifications = await _context.UserNotifications
                .Include(n => n.Creator)
                .Include(n => n.TargetUser)
                .Include(n => n.TargetEvent)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            return View(notifications);
        }

        // GET: Notification/Create
        [Authorize(Roles = "Admin,Organizer")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Notification/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Organizer")]
        public async Task<IActionResult> Create(CreateNotificationViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    TempData["Error"] = "User not found.";
                    return View(model);
                }

                var notification = new UserNotification
                {
                    Title = model.Title,
                    Message = model.Message,
                    Type = model.Type,
                    TargetType = model.TargetType,
                    TargetUserId = model.TargetUserId,
                    TargetRole = model.TargetRole,
                    TargetEventId = model.TargetEventId,
                    Priority = model.Priority,
                    ActionUrl = model.ActionUrl,
                    ActionText = model.ActionText,
                    IconClass = model.IconClass,
                    ExpiresAt = model.ExpiresAt,
                    CreatedBy = user.Id,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true,
                    IsSystemGenerated = false
                };

                _context.UserNotifications.Add(notification);
                await _context.SaveChangesAsync();

                // Send notifications to target users
                await SendNotificationToTargets(notification);

                TempData["Success"] = "Notification sent successfully!";
                return RedirectToAction("Manage");
            }

            return View(model);
        }

        // Helper method to send notifications to target users
        private async Task SendNotificationToTargets(UserNotification notification)
        {
            List<User> targetUsers = [];

            switch (notification.TargetType)
            {
                case "all":
                    targetUsers = await _context.Users.ToListAsync();
                    break;
                case "specific_user":
                    if (notification.TargetUserId.HasValue)
                    {
                        var user = await _userManager.FindByIdAsync(notification.TargetUserId.Value.ToString());
                        if (user != null) targetUsers.Add(user);
                    }
                    break;
                case "role":
                    if (!string.IsNullOrEmpty(notification.TargetRole))
                    {
                        targetUsers = (await _userManager.GetUsersInRoleAsync(notification.TargetRole)).ToList();
                    }
                    break;
                case "event_participants":
                    if (notification.TargetEventId.HasValue)
                    {
                        targetUsers = await _context.Registrations
                            .Include(r => r.Student)
                            .Where(r => r.EventId == notification.TargetEventId.Value)
                            .Select(r => r.Student)
                            .ToListAsync();
                    }
                    break;
            }

            // Create individual notifications for each target user
            foreach (var user in targetUsers)
            {
                var userNotification = new UserNotification
                {
                    Title = notification.Title,
                    Message = notification.Message,
                    Type = notification.Type,
                    TargetType = "specific_user",
                    //TargetUserId = user.Id,
                    Priority = notification.Priority,
                    ActionUrl = notification.ActionUrl,
                    ActionText = notification.ActionText,
                    IconClass = notification.IconClass,
                    ExpiresAt = notification.ExpiresAt,
                    CreatedBy = notification.CreatedBy,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true,
                    IsSystemGenerated = false
                };

                _context.UserNotifications.Add(userNotification);
            }

            await _context.SaveChangesAsync();
        }

        // GET: Notification/Delete/5
        [Authorize(Roles = "Admin,Organizer")]
        public async Task<IActionResult> Delete(int id)
        {
            var notification = await _context.UserNotifications
                .Include(n => n.Creator)
                .FirstOrDefaultAsync(n => n.NotificationId == id);

            if (notification == null)
            {
                return NotFound();
            }

            return View(notification);
        }

        // POST: Notification/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Organizer")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var notification = await _context.UserNotifications.FindAsync(id);
            if (notification != null)
            {
                _context.UserNotifications.Remove(notification);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Notification deleted successfully!";
            }

            return RedirectToAction("Manage");
        }
    }

    public class CreateNotificationViewModel
    {
        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Message { get; set; } = string.Empty;

        [Required]
        public string Type { get; set; } = "info";

        [Required]
        public string TargetType { get; set; } = "all";

        public int? TargetUserId { get; set; }

        public string? TargetRole { get; set; }

        public int? TargetEventId { get; set; }

        [Range(1, 3)]
        public int Priority { get; set; } = 1;

        public string? ActionUrl { get; set; }

        public string? ActionText { get; set; }

        public string? IconClass { get; set; } = "fas fa-bell";

        public DateTime? ExpiresAt { get; set; }
    }
}
