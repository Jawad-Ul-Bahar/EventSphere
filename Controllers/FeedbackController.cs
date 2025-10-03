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
    public class FeedbackController(ApplicationDbContext context, UserManager<User> userManager) : Controller
    {
        private readonly ApplicationDbContext _context = context;
        private readonly UserManager<User> _userManager = userManager;

        // GET: Feedback/Create
        public async Task<IActionResult> Create(int eventId)
        {
            var eventItem = await _context.Events
                .Include(e => e.Organizer)
                .FirstOrDefaultAsync(e => e.EventId == eventId);

            if (eventItem == null)
            {
                return NotFound();
            }

            // Check if user attended the event
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            var attendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.EventId == eventId && a.StudentId == user.Id && a.Attended);

            if (attendance == null)
            {
                TempData["Error"] = "You can only provide feedback for events you attended.";
                return RedirectToAction("Details", "Events", new { id = eventId });
            }

            // Check if feedback already exists
            var existingFeedback = await _context.Feedbacks
                .FirstOrDefaultAsync(f => f.EventId == eventId && f.StudentId == user.Id);

            if (existingFeedback != null)
            {
                TempData["Info"] = "You have already provided feedback for this event.";
                return RedirectToAction("Details", "Events", new { id = eventId });
            }

            var model = new FeedbackViewModel
            {
                EventId = eventId,
                EventTitle = eventItem.Title
            };

            return View(model);
        }

        // POST: Feedback/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(FeedbackViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return NotFound();

                // Check if feedback already exists
                var existingFeedback = await _context.Feedbacks
                    .FirstOrDefaultAsync(f => f.EventId == model.EventId && f.StudentId == user.Id);

                if (existingFeedback != null)
                {
                    TempData["Error"] = "You have already provided feedback for this event.";
                    return RedirectToAction("Details", "Events", new { id = model.EventId });
                }

                var feedback = new Feedback
                {
                    EventId = model.EventId,
                    StudentId = user.Id,
                    Rating = model.Rating,
                    Comments = model.Comments,
                    VenueRating = model.VenueRating,
                    CoordinationRating = model.CoordinationRating,
                    TechnicalRating = model.TechnicalRating,
                    HospitalityRating = model.HospitalityRating,
                    SubmittedOn = DateTime.UtcNow
                };

                _context.Feedbacks.Add(feedback);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Thank you for your feedback!";
                return RedirectToAction("Details", "Events", new { id = model.EventId });
            }

            return View(model);
        }

        // GET: Feedback/Edit
        public async Task<IActionResult> Edit(int eventId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            var feedback = await _context.Feedbacks
                .Include(f => f.Event)
                .FirstOrDefaultAsync(f => f.EventId == eventId && f.StudentId == user.Id);

            if (feedback == null)
            {
                return NotFound();
            }

            var model = new FeedbackViewModel
            {
                EventId = feedback.EventId,
                EventTitle = feedback.Event.Title,
                Rating = feedback.Rating,
                Comments = feedback.Comments,
                VenueRating = feedback.VenueRating,
                CoordinationRating = feedback.CoordinationRating,
                TechnicalRating = feedback.TechnicalRating,
                HospitalityRating = feedback.HospitalityRating
            };

            return View(model);
        }

        // POST: Feedback/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(FeedbackViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return NotFound();
                var feedback = await _context.Feedbacks
                    .FirstOrDefaultAsync(f => f.EventId == model.EventId && f.StudentId == user.Id);

                if (feedback == null)
                {
                    return NotFound();
                }

                feedback.Rating = model.Rating;
                feedback.Comments = model.Comments;
                feedback.VenueRating = model.VenueRating;
                feedback.CoordinationRating = model.CoordinationRating;
                feedback.TechnicalRating = model.TechnicalRating;
                feedback.HospitalityRating = model.HospitalityRating;

                _context.Update(feedback);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Feedback updated successfully!";
                return RedirectToAction("Details", "Events", new { id = model.EventId });
            }

            return View(model);
        }

        // GET: Feedback/MyFeedback
        public async Task<IActionResult> MyFeedback()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            var feedbacks = await _context.Feedbacks
                .Include(f => f.Event)
                .Where(f => f.StudentId == user.Id)
                .OrderByDescending(f => f.SubmittedOn)
                .ToListAsync();

            return View(feedbacks);
        }

        // GET: Feedback/EventFeedback
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> EventFeedback(int eventId)
        {
            var eventItem = await _context.Events
                .Include(e => e.Organizer)
                .FirstOrDefaultAsync(e => e.EventId == eventId);

            if (eventItem == null)
            {
                return NotFound();
            }

            // Check if user is authorized to view feedback for this event
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
            
            if (!isAdmin && eventItem.OrganizerId != user.Id)
            {
                return Forbid();
            }

            var feedbacks = await _context.Feedbacks
                .Include(f => f.Student)
                .Where(f => f.EventId == eventId)
                .OrderByDescending(f => f.SubmittedOn)
                .ToListAsync();

            // Calculate detailed statistics
            var approvedFeedbacks = feedbacks.ToList(); // Temporarily show all feedback until moderation columns are added
            var model = new EventFeedbackViewModel
            {
                Event = eventItem,
                Feedbacks = approvedFeedbacks,
                AverageRating = approvedFeedbacks.Any() ? approvedFeedbacks.Average(f => f.Rating) : 0,
                TotalFeedbacks = approvedFeedbacks.Count,
                AverageVenueRating = approvedFeedbacks.Where(f => f.VenueRating.HasValue).Any() ? 
                    approvedFeedbacks.Where(f => f.VenueRating.HasValue).Average(f => f.VenueRating!.Value) : 0,
                AverageCoordinationRating = approvedFeedbacks.Where(f => f.CoordinationRating.HasValue).Any() ? 
                    approvedFeedbacks.Where(f => f.CoordinationRating.HasValue).Average(f => f.CoordinationRating!.Value) : 0,
                AverageTechnicalRating = approvedFeedbacks.Where(f => f.TechnicalRating.HasValue).Any() ? 
                    approvedFeedbacks.Where(f => f.TechnicalRating.HasValue).Average(f => f.TechnicalRating!.Value) : 0,
                AverageHospitalityRating = approvedFeedbacks.Where(f => f.HospitalityRating.HasValue).Any() ? 
                    approvedFeedbacks.Where(f => f.HospitalityRating.HasValue).Average(f => f.HospitalityRating!.Value) : 0,
                RatingDistribution = GetRatingDistribution(approvedFeedbacks)
            };

            return View(model);
        }

        // GET: Feedback/MyEventsFeedback (for Organizers)
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> MyEventsFeedback()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // Get all events created by this organizer (with additional security check)
            var myEvents = await _context.Events
                .Where(e => e.OrganizerId == user.Id)
                .OrderByDescending(e => e.Date)
                .ToListAsync();

            // Log for debugging (can be removed in production)
            Console.WriteLine($"Organizer {user.FullName} (ID: {user.Id}) has {myEvents.Count} events");

            // Get feedback for all these events (only for organizer's events)
            var eventIds = myEvents.Select(e => e.EventId).ToList();
            var allFeedbacks = await _context.Feedbacks
                .Include(f => f.Student)
                .Include(f => f.Event)
                .Where(f => eventIds.Contains(f.EventId))
                .OrderByDescending(f => f.SubmittedOn)
                .ToListAsync();

            // Additional security: Double-check that all feedback belongs to organizer's events
            var verifiedFeedbacks = allFeedbacks.Where(f => myEvents.Any(e => e.EventId == f.EventId)).ToList();

            // Group feedback by event (using verified feedback)
            var eventFeedbackGroups = verifiedFeedbacks
                .GroupBy(f => f.Event)
                .Select(g => new EventFeedbackSummary
                {
                    Event = g.Key,
                    Feedbacks = g.ToList(),
                    AverageRating = g.Average(f => f.Rating),
                    TotalFeedbacks = g.Count()
                })
                .OrderByDescending(ef => ef.Event.Date)
                .ToList();

            var model = new OrganizerFeedbackViewModel
            {
                MyEvents = myEvents,
                EventFeedbackGroups = eventFeedbackGroups,
                TotalEvents = myEvents.Count,
                TotalFeedbacks = verifiedFeedbacks.Count,
                OverallAverageRating = verifiedFeedbacks.Any() ? verifiedFeedbacks.Average(f => f.Rating) : 0
            };

            return View(model);
        }

        // GET: Feedback/Moderate (Admin only)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Moderate(int? page = 1)
        {
            var pageSize = 10;
            var pageNumber = page ?? 1;

            var feedbacks = await _context.Feedbacks
                .Include(f => f.Student)
                .Include(f => f.Event)
                .OrderByDescending(f => f.SubmittedOn)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var totalCount = await _context.Feedbacks.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

            var model = new FeedbackModerationViewModel
            {
                Feedbacks = feedbacks,
                CurrentPage = pageNumber,
                TotalPages = totalPages,
                TotalCount = totalCount
            };

            return View(model);
        }

        // POST: Feedback/Approve
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int feedbackId, string? moderatorNotes = null)
        {
            // Temporarily disabled until moderation columns are added to database
            TempData["Info"] = "Moderation features will be available after database update.";
            return RedirectToAction("Moderate");
        }

        // POST: Feedback/Reject
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int feedbackId, string? moderatorNotes = null)
        {
            // Temporarily disabled until moderation columns are added to database
            TempData["Info"] = "Moderation features will be available after database update.";
            return RedirectToAction("Moderate");
        }

        // GET: Feedback/Reports (Admin only)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Reports()
        {
            var allFeedbacks = await _context.Feedbacks
                .Include(f => f.Event)
                .Include(f => f.Student)
                .ToListAsync();

            var model = new FeedbackReportsViewModel
            {
                TotalFeedbacks = allFeedbacks.Count,
                AverageRating = allFeedbacks.Any() ? allFeedbacks.Average(f => f.Rating) : 0,
                RatingDistribution = GetRatingDistribution(allFeedbacks),
                RecentFeedbacks = allFeedbacks.OrderByDescending(f => f.SubmittedOn).Take(10).ToList(),
                TopRatedEvents = allFeedbacks
                    .GroupBy(f => f.Event)
                    .Select(g => new EventRatingSummary
                    {
                        Event = g.Key,
                        AverageRating = g.Average(f => f.Rating),
                        TotalFeedbacks = g.Count()
                    })
                    .OrderByDescending(e => e.AverageRating)
                    .Take(10)
                    .ToList(),
                MonthlyStats = GetMonthlyStats(allFeedbacks)
            };

            return View(model);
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

        private List<MonthlyStat> GetMonthlyStats(List<Feedback> feedbacks)
        {
            return feedbacks
                .GroupBy(f => new { f.SubmittedOn.Year, f.SubmittedOn.Month })
                .Select(g => new MonthlyStat
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Count = g.Count(),
                    AverageRating = g.Average(f => f.Rating)
                })
                .OrderByDescending(m => m.Year)
                .ThenByDescending(m => m.Month)
                .Take(12)
                .ToList();
        }
    }

    public class FeedbackViewModel
    {
        public int EventId { get; set; }
        public string EventTitle { get; set; } = string.Empty;

        [Required]
        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
        public int Rating { get; set; }

        public string? Comments { get; set; }

        [Range(1, 5)]
        public int? VenueRating { get; set; }

        [Range(1, 5)]
        public int? CoordinationRating { get; set; }

        [Range(1, 5)]
        public int? TechnicalRating { get; set; }

        [Range(1, 5)]
        public int? HospitalityRating { get; set; }
    }

    public class EventFeedbackViewModel
    {
        public Event Event { get; set; } = null!;
        public List<Feedback> Feedbacks { get; set; } = [];
        public double AverageRating { get; set; }
        public int TotalFeedbacks { get; set; }
        public double AverageVenueRating { get; set; }
        public double AverageCoordinationRating { get; set; }
        public double AverageTechnicalRating { get; set; }
        public double AverageHospitalityRating { get; set; }
        public Dictionary<int, int> RatingDistribution { get; set; } = [];
    }

    public class FeedbackModerationViewModel
    {
        public List<Feedback> Feedbacks { get; set; } = [];
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int TotalCount { get; set; }
    }

    public class FeedbackReportsViewModel
    {
        public int TotalFeedbacks { get; set; }
        public double AverageRating { get; set; }
        public Dictionary<int, int> RatingDistribution { get; set; } = [];
        public List<Feedback> RecentFeedbacks { get; set; } = [];
        public List<EventRatingSummary> TopRatedEvents { get; set; } = [];
        public List<MonthlyStat> MonthlyStats { get; set; } = [];
    }

    public class EventRatingSummary
    {
        public Event Event { get; set; } = null!;
        public double AverageRating { get; set; }
        public int TotalFeedbacks { get; set; }
    }

    public class MonthlyStat
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int Count { get; set; }
        public double AverageRating { get; set; }
    }

    public class EventFeedbackSummary
    {
        public Event Event { get; set; } = null!;
        public List<Feedback> Feedbacks { get; set; } = [];
        public double AverageRating { get; set; }
        public int TotalFeedbacks { get; set; }
    }

    public class OrganizerFeedbackViewModel
    {
        public List<Event> MyEvents { get; set; } = [];
        public List<EventFeedbackSummary> EventFeedbackGroups { get; set; } = [];
        public int TotalEvents { get; set; }
        public int TotalFeedbacks { get; set; }
        public double OverallAverageRating { get; set; }
    }
}
