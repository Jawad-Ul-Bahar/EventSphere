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
    public class RegistrationController(ApplicationDbContext context, UserManager<User> userManager, INotificationService notificationService) : Controller
    {
        private readonly ApplicationDbContext _context = context;
        private readonly UserManager<User> _userManager = userManager;
        private readonly INotificationService _notificationService = notificationService;

        // GET: Registration
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            var registrations = await _context.Registrations
                .Include(r => r.Event)
                    .ThenInclude(e => e.Organizer)
                .Include(r => r.Student)
                .Where(r => r.StudentId == user.Id)
                .OrderByDescending(r => r.RegisteredOn)
                .ToListAsync();

            return View(registrations);
        }

        // POST: Registration/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(int eventId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            var eventItem = await _context.Events
                .Include(e => e.EventSeating)
                .FirstOrDefaultAsync(e => e.EventId == eventId);

            if (eventItem == null)
            {
                return NotFound();
            }

            // Check if user is already registered
            var existingRegistration = await _context.Registrations
                .FirstOrDefaultAsync(r => r.EventId == eventId && r.StudentId == user.Id);

            if (existingRegistration != null)
            {
                TempData["Error"] = "You are already registered for this event.";
                return RedirectToAction("Details", "Events", new { id = eventId });
            }

            // Check if event is full
            var eventSeating = await _context.EventSeating
                .FirstOrDefaultAsync(es => es.EventId == eventId);

            if (eventSeating != null && eventSeating.SeatsAvailable <= 0)
            {
                if (eventSeating.WaitlistEnabled)
                {
                    // Add to waitlist
                    var waitlistEntry = new EventWaitlist
                    {
                        UserId = user.Id,
                        EventId = eventId,
                        Status = "waiting",
                        WaitlistTime = DateTime.UtcNow
                    };

                    _context.EventWaitlist.Add(waitlistEntry);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Event is full. You have been added to the waitlist.";
                }
                else
                {
                    TempData["Error"] = "Event is full and waitlist is not enabled.";
                }
                return RedirectToAction("Details", "Events", new { id = eventId });
            }

            // Register for the event
            var registration = new Registration
            {
                EventId = eventId,
                StudentId = user.Id,
                Status = "confirmed",
                RegisteredOn = DateTime.UtcNow
            };

            _context.Registrations.Add(registration);

            // Update seat count
            if (eventSeating != null)
            {
                eventSeating.SeatsBooked++;
                eventSeating.UpdatedAt = DateTime.UtcNow;
                _context.Update(eventSeating);
            }

            await _context.SaveChangesAsync();

            // Send registration confirmation notification
            await _notificationService.SendRegistrationConfirmationNotificationAsync(registration);

            TempData["Success"] = "Successfully registered for the event!";
            return RedirectToAction("Details", "Events", new { id = eventId });
        }

        // GET: Registration/Cancel
        public async Task<IActionResult> Cancel(int registrationId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            var registration = await _context.Registrations
                .Include(r => r.Event)
                .Include(r => r.Student)
                .FirstOrDefaultAsync(r => r.RegistrationId == registrationId && r.StudentId == user.Id);

            if (registration == null)
            {
                TempData["Error"] = "Registration not found or you don't have permission to cancel it.";
                return RedirectToAction("Index");
            }

            // Check if cancellation is allowed (before event date)
            if (registration.Event.Date <= DateTime.Now)
            {
                TempData["Error"] = "Cannot cancel registration after the event date.";
                return RedirectToAction("Index");
            }

            return View(registration);
        }

        // POST: Registration/Cancel
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Cancel")]
        public async Task<IActionResult> CancelConfirmed(int registrationId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            var registration = await _context.Registrations
                .Include(r => r.Event)
                .FirstOrDefaultAsync(r => r.RegistrationId == registrationId && r.StudentId == user.Id);

            if (registration == null)
            {
                return NotFound();
            }

            // Check if cancellation is allowed (before event date)
            if (registration.Event.Date <= DateTime.Now)
            {
                TempData["Error"] = "Cannot cancel registration after the event date.";
                return RedirectToAction("Index");
            }

            registration.Status = "cancelled";
            _context.Update(registration);

            // Update seat count
            var eventSeating = await _context.EventSeating
                .FirstOrDefaultAsync(es => es.EventId == registration.EventId);

            if (eventSeating != null)
            {
                eventSeating.SeatsBooked--;
                eventSeating.UpdatedAt = DateTime.UtcNow;
                _context.Update(eventSeating);

                // Move someone from waitlist if available
                if (eventSeating.WaitlistEnabled)
                {
                    var nextInWaitlist = await _context.EventWaitlist
                        .Where(w => w.EventId == registration.EventId && w.Status == "waiting")
                        .OrderBy(w => w.WaitlistTime)
                        .FirstOrDefaultAsync();

                    if (nextInWaitlist != null)
                    {
                        nextInWaitlist.Status = "confirmed";
                        _context.Update(nextInWaitlist);

                        // Create registration for waitlisted user
                        var newRegistration = new Registration
                        {
                            EventId = registration.EventId,
                            StudentId = nextInWaitlist.UserId,
                            Status = "confirmed",
                            RegisteredOn = DateTime.UtcNow
                        };

                        _context.Registrations.Add(newRegistration);
                        eventSeating.SeatsBooked++;
                    }
                }
            }

            await _context.SaveChangesAsync();

            // Send registration cancellation notification
            await _notificationService.SendRegistrationCancelledNotificationAsync(registration);

            TempData["Success"] = "Registration cancelled successfully.";
            return RedirectToAction("Index");
        }

        // GET: Registration/MyEvents
        public async Task<IActionResult> MyEvents()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            var isOrganizer = await _userManager.IsInRoleAsync(user, "Organizer");

            List<Registration> upcomingEvents;
            List<Registration> pastEvents;

            if (isOrganizer)
            {
                // For organizers, show events they created (not events they registered for)
                upcomingEvents = await _context.Events
                    .Include(e => e.Organizer)
                    .Where(e => e.OrganizerId == user.Id && e.Date >= DateTime.Now)
                    .Select(e => new Registration
                    {
                        RegistrationId = 0, // Dummy ID for organizer events
                        EventId = e.EventId,
                        StudentId = user.Id,
                        Status = "organizer",
                        RegisteredOn = e.CreatedAt,
                        Event = e,
                        Student = user
                    })
                    .OrderBy(r => r.Event.Date)
                    .ToListAsync();

                pastEvents = await _context.Events
                    .Include(e => e.Organizer)
                    .Where(e => e.OrganizerId == user.Id && e.Date < DateTime.Now)
                    .Select(e => new Registration
                    {
                        RegistrationId = 0, // Dummy ID for organizer events
                        EventId = e.EventId,
                        StudentId = user.Id,
                        Status = "organizer",
                        RegisteredOn = e.CreatedAt,
                        Event = e,
                        Student = user
                    })
                    .OrderByDescending(r => r.Event.Date)
                    .ToListAsync();
            }
            else
            {
                // For regular users, show events they registered for
                upcomingEvents = await _context.Registrations
                    .Include(r => r.Event)
                        .ThenInclude(e => e.Organizer)
                    .Where(r => r.StudentId == user.Id && r.Status == "confirmed" && r.Event.Date >= DateTime.Now)
                    .OrderBy(r => r.Event.Date)
                    .ToListAsync();

                pastEvents = await _context.Registrations
                    .Include(r => r.Event)
                        .ThenInclude(e => e.Organizer)
                    .Where(r => r.StudentId == user.Id && r.Status == "confirmed" && r.Event.Date < DateTime.Now)
                    .OrderByDescending(r => r.Event.Date)
                    .ToListAsync();
            }

            var model = new MyEventsViewModel
            {
                UpcomingEvents = upcomingEvents,
                PastEvents = pastEvents,
                IsOrganizer = isOrganizer
            };

            return View(model);
        }
    }

    public class MyEventsViewModel
    {
        public List<Registration> UpcomingEvents { get; set; } = [];
        public List<Registration> PastEvents { get; set; } = [];
        public bool IsOrganizer { get; set; } = false;
    }
}
