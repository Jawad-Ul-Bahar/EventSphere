using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using collage.Data;
using collage.Models;

namespace collage.Controllers
{
    [Authorize]
    public class MediaController(ApplicationDbContext context, UserManager<User> userManager, IWebHostEnvironment webHostEnvironment) : Controller
    {
        private readonly ApplicationDbContext _context = context;
        private readonly UserManager<User> _userManager = userManager;
        private readonly IWebHostEnvironment _webHostEnvironment = webHostEnvironment;

        // GET: Media/Gallery
        public async Task<IActionResult> Gallery(string? category, string? year, string? eventType)
        {
            var photoQuery = _context.Photos
                .Include(p => p.Event)
                .Include(p => p.Uploader)
                .Where(p => p.IsApproved && p.IsActive);

            // Apply filters
            if (!string.IsNullOrEmpty(category))
            {
                photoQuery = photoQuery.Where(p => p.Event.Category == category);
            }

            if (!string.IsNullOrEmpty(year))
            {
                var yearInt = int.Parse(year);
                photoQuery = photoQuery.Where(p => p.UploadedAt.Year == yearInt);
            }

            if (!string.IsNullOrEmpty(eventType))
            {
                photoQuery = photoQuery.Where(p => p.Event.Category == eventType);
            }

            var photos = await photoQuery.OrderByDescending(p => p.UploadedAt).ToListAsync();

            // Get user's bookmarked photos if logged in
            var user = await _userManager.GetUserAsync(User);
            var userBookmarks = new List<int>();
            if (user != null)
            {
                userBookmarks = await _context.PhotoBookmarks
                    .Where(pb => pb.UserId == user.Id)
                    .Select(pb => pb.PhotoId)
                    .ToListAsync();
            }

            ViewBag.UserBookmarks = userBookmarks;

            // Get filter options
            ViewBag.Categories = await _context.Events
                .Where(e => e.IsActive && e.IsApproved)
                .Select(e => e.Category)
                .Distinct()
                .ToListAsync();

            ViewBag.Years = await _context.Photos
                .Where(p => p.IsApproved)
                .Select(p => p.UploadedAt.Year)
                .Distinct()
                .OrderByDescending(y => y)
                .ToListAsync();

            return View(photos);
        }

        // GET: Media/Upload
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> Upload()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
            
            // Get events that the user can upload photos for
            var eventsQuery = _context.Events
                .Where(e => e.IsActive && e.IsApproved);

            if (!isAdmin)
            {
                eventsQuery = eventsQuery.Where(e => e.OrganizerId == user.Id);
            }

            var events = await eventsQuery
                .OrderByDescending(e => e.Date)
                .Select(e => new { e.EventId, e.Title, e.Date, e.Venue })
                .ToListAsync();

            ViewBag.Events = events;
            return View();
        }

        // POST: Media/Upload
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> Upload(int eventId, IFormFile file, string title, string? description)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Please select a file to upload.";
                return RedirectToAction("Upload");
            }

            // Validate file type (images only)
            var allowedTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
            if (!allowedTypes.Contains(file.ContentType))
            {
                TempData["Error"] = "Invalid file type. Only images (JPEG, PNG, GIF, WebP) are allowed.";
                return RedirectToAction("Upload");
            }

            // Validate file size (5MB max for photos)
            if (file.Length > 5 * 1024 * 1024)
            {
                TempData["Error"] = "File size too large. Maximum size is 5MB.";
                return RedirectToAction("Upload");
            }

            // Validate event access
            var eventItem = await _context.Events.FindAsync(eventId);
            if (eventItem == null)
            {
                TempData["Error"] = "Event not found.";
                return RedirectToAction("Upload");
            }

            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
            if (!isAdmin && eventItem.OrganizerId != user.Id)
            {
                TempData["Error"] = "You can only upload photos for your own events.";
                return RedirectToAction("Upload");
            }

            try
            {
                // Create uploads directory if it doesn't exist
                var uploadsDir = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "photos");
                if (!Directory.Exists(uploadsDir))
                {
                    Directory.CreateDirectory(uploadsDir);
                }

                // Generate unique filename
                var fileExtension = Path.GetExtension(file.FileName);
                var fileName = $"{Guid.NewGuid()}{fileExtension}";
                var filePath = Path.Combine(uploadsDir, fileName);

                // Save file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // Save to database (pending approval)
                var photo = new Photo
                {
                    EventId = eventId,
                    Title = title,
                    Description = description,
                    ImagePath = $"/uploads/photos/{fileName}",
                    FileName = file.FileName,
                    FileSize = file.Length,
                    ContentType = file.ContentType,
                    UploadedBy = user.Id,
                    UploadedAt = DateTime.UtcNow,
                    IsApproved = false, // Requires admin approval
                    IsActive = true
                };

                _context.Photos.Add(photo);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Photo uploaded successfully! It will be visible in the gallery after admin approval.";
                return RedirectToAction("Upload");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "An error occurred while uploading the photo.";
                return RedirectToAction("Upload");
            }
        }

        // GET: Media/EventPhotos/{eventId}
        public async Task<IActionResult> EventPhotos(int eventId)
        {
            var eventItem = await _context.Events
                .Include(e => e.Organizer)
                .FirstOrDefaultAsync(e => e.EventId == eventId);

            if (eventItem == null)
            {
                return NotFound();
            }

            var photos = await _context.Photos
                .Include(p => p.Uploader)
                .Where(p => p.EventId == eventId && p.IsApproved && p.IsActive)
                .OrderByDescending(p => p.UploadedAt)
                .ToListAsync();

            // Get user's bookmarked photos if logged in
            var user = await _userManager.GetUserAsync(User);
            var userBookmarks = new List<int>();
            if (user != null)
            {
                userBookmarks = await _context.PhotoBookmarks
                    .Where(pb => pb.UserId == user.Id && pb.Photo.EventId == eventId)
                    .Select(pb => pb.PhotoId)
                    .ToListAsync();
            }

            ViewBag.Event = eventItem;
            ViewBag.UserBookmarks = userBookmarks;
            return View(photos);
        }

        // GET: Media/ApprovePhotos (Admin only)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ApprovePhotos()
        {
            var pendingPhotos = await _context.Photos
                .Include(p => p.Event)
                .Include(p => p.Uploader)
                .Where(p => !p.IsApproved && !p.IsRejected && p.IsActive)
                .OrderByDescending(p => p.UploadedAt)
                .ToListAsync();

            return View(pendingPhotos);
        }

        // POST: Media/ApprovePhoto/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ApprovePhoto(int id)
        {
            var photo = await _context.Photos.FindAsync(id);
            if (photo == null)
            {
                return Json(new { success = false, message = "Photo not found" });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            photo.IsApproved = true;
            photo.ApprovedAt = DateTime.UtcNow;
            photo.ApprovedBy = user.Id;
            photo.IsRejected = false;
            photo.RejectedAt = null;
            photo.RejectedBy = null;
            photo.RejectionReason = null;

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Photo approved successfully" });
        }

        // POST: Media/RejectPhoto/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RejectPhoto(int id, string reason)
        {
            var photo = await _context.Photos.FindAsync(id);
            if (photo == null)
            {
                return Json(new { success = false, message = "Photo not found" });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            photo.IsRejected = true;
            photo.RejectedAt = DateTime.UtcNow;
            photo.RejectedBy = user.Id;
            photo.RejectionReason = reason;
            photo.IsApproved = false;
            photo.ApprovedAt = null;
            photo.ApprovedBy = null;

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Photo rejected successfully" });
        }

        // POST: Media/BookmarkPhoto/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BookmarkPhoto(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            var photo = await _context.Photos.FindAsync(id);
            if (photo == null)
            {
                return Json(new { success = false, message = "Photo not found" });
            }

            // Check if already bookmarked
            var existingBookmark = await _context.PhotoBookmarks
                .FirstOrDefaultAsync(pb => pb.PhotoId == id && pb.UserId == user.Id);

            if (existingBookmark != null)
            {
                // Remove bookmark
                _context.PhotoBookmarks.Remove(existingBookmark);
                photo.BookmarkCount = Math.Max(0, photo.BookmarkCount - 1);
                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "Bookmark removed", bookmarked = false });
            }
            else
            {
                // Add bookmark
                var bookmark = new PhotoBookmark
                {
                    PhotoId = id,
                    UserId = user.Id,
                    BookmarkedAt = DateTime.UtcNow
                };

                _context.PhotoBookmarks.Add(bookmark);
                photo.BookmarkCount++;
                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "Photo bookmarked", bookmarked = true });
            }
        }

        // GET: Media/MyBookmarks
        public async Task<IActionResult> MyBookmarks()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            var bookmarkedPhotos = await _context.PhotoBookmarks
                .Include(pb => pb.Photo)
                .ThenInclude(p => p.Event)
                .Include(pb => pb.Photo)
                .ThenInclude(p => p.Uploader)
                .Where(pb => pb.UserId == user.Id && pb.Photo.IsApproved && pb.Photo.IsActive)
                .OrderByDescending(pb => pb.BookmarkedAt)
                .Select(pb => pb.Photo)
                .ToListAsync();

            return View(bookmarkedPhotos);
        }

        // POST: Media/DeletePhoto/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> DeletePhoto(int id)
        {
            var photo = await _context.Photos
                .Include(p => p.Event)
                .FirstOrDefaultAsync(p => p.PhotoId == id);

            if (photo == null)
            {
                return Json(new { success = false, message = "Photo not found" });
            }

            // Check authorization
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });
            
            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
            if (!isAdmin && photo.UploadedBy != user.Id)
            {
                return Json(new { success = false, message = "You can only delete your own photos" });
            }

            try
            {
                // Delete physical file
                var filePath = Path.Combine(_webHostEnvironment.WebRootPath, photo.ImagePath.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                // Delete from database
                _context.Photos.Remove(photo);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Photo deleted successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred while deleting the photo" });
            }
        }
    }
}
