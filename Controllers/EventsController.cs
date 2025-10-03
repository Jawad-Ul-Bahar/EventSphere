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
    public class EventsController(ApplicationDbContext context, UserManager<User> userManager, INotificationService notificationService) : Controller
    {
        private readonly ApplicationDbContext _context = context;
        private readonly UserManager<User> _userManager = userManager;
        private readonly INotificationService _notificationService = notificationService;

        // GET: Events
        public async Task<IActionResult> Index(string? category, string? search, DateTime? startDate, DateTime? endDate)
        {
            var events = _context.Events
                .Include(e => e.Organizer)
                .Include(e => e.EventSeating)
                .Where(e => e.IsActive && e.IsApproved);

            if (!string.IsNullOrEmpty(category))
            {
                events = events.Where(e => e.Category == category);
            }

            if (!string.IsNullOrEmpty(search))
            {
                events = events.Where(e => e.Title.Contains(search) || e.Description.Contains(search));
            }

            if (startDate.HasValue)
            {
                events = events.Where(e => e.Date >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                events = events.Where(e => e.Date <= endDate.Value);
            }

            var eventList = await events.OrderBy(e => e.Date).ToListAsync();

            ViewBag.Categories = await _context.Events
                .Where(e => e.IsActive && e.IsApproved)
                .Select(e => e.Category)
                .Distinct()
                .ToListAsync();

            return View(eventList);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var eventItem = await _context.Events
                .Include(e => e.Organizer)
                .Include(e => e.EventSeating)
                .Include(e => e.MediaGallery)
                .Include(e => e.Feedbacks)
                    .ThenInclude(f => f.Student)
                .FirstOrDefaultAsync(m => m.EventId == id);

            if (eventItem == null)
            {
                return NotFound();
            }

            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    var registration = await _context.Registrations
                        .FirstOrDefaultAsync(r => r.EventId == id && r.StudentId == user.Id);
                    ViewBag.IsRegistered = registration != null && registration.Status == "confirmed";
                    ViewBag.RegistrationStatus = registration?.Status;
                    ViewBag.UserRegistrationId = registration?.RegistrationId;
                }
            }

            var approvedFeedbacks = eventItem.Feedbacks.Where(f => f.IsApproved).ToList();
            ViewBag.AverageRating = approvedFeedbacks.Any() ? approvedFeedbacks.Average(f => f.Rating) : 0;
            ViewBag.TotalReviews = approvedFeedbacks.Count;
            ViewBag.RatingDistribution = GetRatingDistribution(approvedFeedbacks);
            ViewBag.RecentReviews = approvedFeedbacks.OrderByDescending(f => f.SubmittedOn).Take(5).ToList();

            return View(eventItem);
        }

        private Dictionary<int, int> GetRatingDistribution(List<Feedback> feedbacks)
        {
            var distribution = new Dictionary<int, int>();
            for (int i = 1; i <= 5; i++)
            {
                distribution[i] = feedbacks.Count(f => f.Rating == i);
            }
            return distribution;
        }

        [Authorize(Roles = "Organizer,Admin")]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> Create(EventViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return NotFound();
                var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");

                var eventItem = new Event
                {
                    Title = model.Title,
                    Description = model.Description,
                    Category = model.Category,
                    Date = model.Date,
                    Time = model.Time,
                    Venue = model.Venue,
                    MaxParticipants = model.MaxParticipants,
                    IsFree = model.IsFree,
                    RegistrationFee = model.RegistrationFee,
                    CertificateFee = model.CertificateFee,
                    CertificateFeeRequired = model.CertificateFeeRequired,
                    OrganizerId = user.Id,
                    IsApproved = false,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                if (model.ImageFile != null && model.ImageFile.Length > 0)
                {
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "events");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(model.ImageFile.FileName)}";
                    var filePath = Path.Combine(uploadsFolder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.ImageFile.CopyToAsync(stream);
                    }

                    eventItem.ImageUrl = $"/images/events/{fileName}";
                }

                _context.Add(eventItem);
                await _context.SaveChangesAsync();

                // Create event seating
                _context.EventSeating.Add(new EventSeating
                {
                    EventId = eventItem.EventId,
                    TotalSeats = model.MaxParticipants,
                    SeatsBooked = 0,
                    WaitlistEnabled = true,
                    UpdatedAt = DateTime.UtcNow
                });

                await _context.SaveChangesAsync();

                // Send notification for event creation
                await _notificationService.SendEventCreatedNotificationAsync(eventItem);

                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        // GET: Events/Edit/5
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var eventItem = await _context.Events.FindAsync(id);
            if (eventItem == null)
            {
                return NotFound();
            }

            // Check if user is authorized to edit this event
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
            
            if (!isAdmin && eventItem.OrganizerId != user.Id)
            {
                return Forbid();
            }

            var model = new EventViewModel
            {
                EventId = eventItem.EventId,
                Title = eventItem.Title,
                Description = eventItem.Description,
                Category = eventItem.Category,
                Date = eventItem.Date,
                Time = eventItem.Time,
                Venue = eventItem.Venue,
                MaxParticipants = eventItem.MaxParticipants,
                IsFree = eventItem.IsFree,
                RegistrationFee = eventItem.RegistrationFee,
                CertificateFee = eventItem.CertificateFee,
                CertificateFeeRequired = eventItem.CertificateFeeRequired
            };

            return View(model);
        }

        // POST: Events/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> Edit(int id, EventViewModel model)
        {
            if (id != model.EventId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var eventItem = await _context.Events.FindAsync(id);
                if (eventItem == null)
                {
                    return NotFound();
                }

                // Check authorization
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return NotFound();
                var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
                
                if (!isAdmin && eventItem.OrganizerId != user.Id)
                {
                    return Forbid();
                }

                eventItem.Title = model.Title;
                eventItem.Description = model.Description;
                eventItem.Category = model.Category;
                eventItem.Date = model.Date;
                eventItem.Time = model.Time;
                eventItem.Venue = model.Venue;
                eventItem.MaxParticipants = model.MaxParticipants;
                eventItem.IsFree = model.IsFree;
                eventItem.RegistrationFee = model.RegistrationFee;
                eventItem.CertificateFee = model.CertificateFee;
                eventItem.CertificateFeeRequired = model.CertificateFeeRequired;

                try
                {
                    _context.Update(eventItem);
                    await _context.SaveChangesAsync();

                    // Send notification for event update
                    await _notificationService.SendEventUpdatedNotificationAsync(eventItem);
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EventExists(eventItem.EventId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }

                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        // GET: Events/Delete/5
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var eventItem = await _context.Events
                .Include(e => e.Organizer)
                .FirstOrDefaultAsync(m => m.EventId == id);

            if (eventItem == null)
            {
                return NotFound();
            }

            // Check authorization
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
            
            if (!isAdmin && eventItem.OrganizerId != user.Id)
            {
                return Forbid();
            }

            return View(eventItem);
        }

        // POST: Events/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var eventItem = await _context.Events.FindAsync(id);
            if (eventItem != null)
            {
                // Check authorization
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return NotFound();
                var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
                
                if (!isAdmin && eventItem.OrganizerId != user.Id)
                {
                    return Forbid();
                }

                // Soft delete - just mark as inactive
                eventItem.IsActive = false;
                _context.Update(eventItem);
                await _context.SaveChangesAsync();

                // Send notification for event cancellation
                await _notificationService.SendEventCancelledNotificationAsync(eventItem);
            }

            return RedirectToAction(nameof(Index));
        }

        private bool EventExists(int id)
        {
            return _context.Events.Any(e => e.EventId == id);
        }
    }

    public class EventViewModel
    {
        public int EventId { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Category { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime Date { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeSpan Time { get; set; }

        [Required]
        [StringLength(100)]
        public string Venue { get; set; } = string.Empty;

        [Range(1, 1000)]
        public int MaxParticipants { get; set; } = 100;

        public bool IsFree { get; set; } = true;

        [Range(0, double.MaxValue, ErrorMessage = "Registration fee must be a positive number")]
        public decimal? RegistrationFee { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Certificate fee must be a positive number")]
        public decimal? CertificateFee { get; set; }

        public bool CertificateFeeRequired { get; set; } = false;

        [Display(Name = "Event Image")]
        public IFormFile? ImageFile { get; set; }
    }
}
