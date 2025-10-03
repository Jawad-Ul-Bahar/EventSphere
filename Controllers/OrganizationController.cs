using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using collage.Data;
using collage.Models;

namespace collage.Controllers
{
    [Authorize(Roles = "Organizer")]
    public class OrganizationController(ApplicationDbContext context, UserManager<User> userManager) : Controller
    {
        private readonly ApplicationDbContext _context = context;
        private readonly UserManager<User> _userManager = userManager;

        // GET: Organization
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            var dashboard = new OrganizationDashboardViewModel
            {
                // Organization-specific data
                TotalEvents = await _context.Events.CountAsync(e => e.OrganizerId == user.Id),
                PendingEvents = await _context.Events.CountAsync(e => e.OrganizerId == user.Id && !e.IsApproved),
                TotalRegistrations = await _context.Registrations
                    .CountAsync(r => r.Event.OrganizerId == user.Id),
                TotalParticipants = await _context.Registrations
                    .Where(r => r.Event.OrganizerId == user.Id)
                    .Select(r => r.StudentId)
                    .Distinct()
                    .CountAsync(),
                RecentEvents = await _context.Events
                    .Include(e => e.Organizer)
                    .Where(e => e.OrganizerId == user.Id)
                    .OrderByDescending(e => e.CreatedAt)
                    .Take(5)
                    .ToListAsync(),
                RecentRegistrations = await _context.Registrations
                    .Include(r => r.Event)
                    .Include(r => r.Student)
                    .Where(r => r.Event.OrganizerId == user.Id)
                    .OrderByDescending(r => r.RegisteredOn)
                    .Take(5)
                    .ToListAsync(),
                OrganizationName = user.FullName
            };

            return View(dashboard);
        }

        // GET: Organization/Users
        public async Task<IActionResult> Users()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            // Get participants who registered for organization's events
            var participants = await _context.Registrations
                .Include(r => r.Student)
                .Where(r => r.Event.OrganizerId == user.Id)
                .Select(r => r.Student)
                .Distinct()
                .OrderBy(u => u.FullName)
                .ToListAsync();

            List<UserWithRolesViewModel> userRoles = [];

            foreach (var participant in participants)
            {
                var roles = await _userManager.GetRolesAsync(participant);
                userRoles.Add(new UserWithRolesViewModel
                {
                    User = participant,
                    Roles = roles.ToList()
                });
            }

            return View(userRoles);
        }

        // GET: Organization/Events
        public async Task<IActionResult> Events()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            var events = await _context.Events
                .Include(e => e.Organizer)
                .Include(e => e.EventSeating)
                .Where(e => e.OrganizerId == user.Id)
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            return View(events);
        }

        // POST: Organization/ApproveEvent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveEvent(int eventId)
        {
            var eventItem = await _context.Events.FindAsync(eventId);
            if (eventItem != null)
            {
                eventItem.IsApproved = true;
                _context.Update(eventItem);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Event approved successfully.";
            }

            return RedirectToAction("Events");
        }

        // POST: Organization/RejectEvent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectEvent(int eventId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            var eventItem = await _context.Events.FindAsync(eventId);
            
            if (eventItem != null && eventItem.OrganizerId == user.Id)
            {
                eventItem.IsActive = false;
                _context.Update(eventItem);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Event rejected successfully.";
            }

            return RedirectToAction("Events");
        }

        // GET: Organization/CreateEvent
        public IActionResult CreateEvent()
        {
            return View();
        }

        // POST: Organization/CreateEvent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEvent(Event eventModel)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
                eventModel.OrganizerId = user.Id;
                eventModel.CreatedAt = DateTime.UtcNow;
                eventModel.IsActive = true;
                eventModel.IsApproved = false; // Needs admin approval

                _context.Events.Add(eventModel);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Event created successfully! It will be reviewed by administrators.";
                return RedirectToAction("Events");
            }

            return View(eventModel);
        }

        // GET: Organization/EditEvent
        public async Task<IActionResult> EditEvent(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            var eventItem = await _context.Events.FindAsync(id);
            
            if (eventItem == null || eventItem.OrganizerId != user.Id)
            {
                return NotFound();
            }

            return View(eventItem);
        }

        // POST: Organization/EditEvent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditEvent(int id, Event eventModel)
        {
            if (id != eventModel.EventId)
            {
                return NotFound();
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            var existingEvent = await _context.Events.FindAsync(id);
            
            if (existingEvent == null || existingEvent.OrganizerId != user.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                existingEvent.Title = eventModel.Title;
                existingEvent.Description = eventModel.Description;
                existingEvent.Date = eventModel.Date;
                existingEvent.Time = eventModel.Time;
                existingEvent.Venue = eventModel.Venue;
                existingEvent.Category = eventModel.Category;
                existingEvent.MaxParticipants = eventModel.MaxParticipants;
                existingEvent.BannerImage = eventModel.BannerImage;
                existingEvent.IsApproved = false; // Needs re-approval after edit

                _context.Update(existingEvent);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Event updated successfully! It will be reviewed by administrators.";
                return RedirectToAction("Events");
            }

            return View(eventModel);
        }

        // POST: Organization/DeleteEvent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            var eventItem = await _context.Events.FindAsync(id);
            
            if (eventItem != null && eventItem.OrganizerId == user.Id)
            {
                _context.Events.Remove(eventItem);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Event deleted successfully.";
            }

            return RedirectToAction("Events");
        }

        // GET: Organization/AssignRole
        public async Task<IActionResult> AssignRole(int userId)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                return NotFound();
            }

            var userRoles = await _userManager.GetRolesAsync(user);
            var allRoles = new[] { "Admin", "Organizer", "Participant" };

            var model = new AssignRoleViewModel
            {
                User = user,
                CurrentRoles = userRoles.ToList(),
                AvailableRoles = allRoles.Except(userRoles).ToList()
            };

            return View(model);
        }

        // POST: Organization/AssignRole
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignRole(int userId, string role)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                return NotFound();
            }

            var result = await _userManager.AddToRoleAsync(user, role);
            if (result.Succeeded)
            {
                TempData["Success"] = $"Role '{role}' assigned successfully.";
            }
            else
            {
                TempData["Error"] = "Failed to assign role.";
            }

            return RedirectToAction("Users");
        }

        // POST: Organization/RemoveRole
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveRole(int userId, string role)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                return NotFound();
            }

            var result = await _userManager.RemoveFromRoleAsync(user, role);
            if (result.Succeeded)
            {
                TempData["Success"] = $"Role '{role}' removed successfully.";
            }
            else
            {
                TempData["Error"] = "Failed to remove role.";
            }

            return RedirectToAction("Users");
        }

        // GET: Organization/Reports
        public async Task<IActionResult> Reports()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // Get event participation data for this organizer's events only
            var events = await _context.Events
                .Include(e => e.Registrations)
                .Where(e => e.OrganizerId == user.Id)
                .ToListAsync();

            var eventParticipation = events.Select(e => new EventParticipationReport
            {
                EventTitle = e.Title,
                TotalRegistrations = e.Registrations.Count,
                ConfirmedRegistrations = e.Registrations.Count(r => r.Status == "confirmed"),
                CancelledRegistrations = e.Registrations.Count(r => r.Status == "cancelled")
            }).ToList();

            // Get user growth data for participants in this organizer's events
            var participantIds = await _context.Registrations
                .Where(r => r.Event.OrganizerId == user.Id)
                .Select(r => r.StudentId)
                .Distinct()
                .ToListAsync();

            var userGrowth = await _context.Users
                .Where(u => participantIds.Contains(u.Id))
                .GroupBy(u => u.CreatedAt.Date)
                .Select(g => new UserGrowthReport
                {
                    Date = g.Key,
                    NewUsers = g.Count()
                })
                .OrderBy(r => r.Date)
                .ToListAsync();

            // Get category stats data for this organizer's events only
            var categoryStats = await _context.Events
                .Where(e => e.OrganizerId == user.Id)
                .GroupBy(e => e.Category)
                .Select(g => new CategoryStatsReport
                {
                    Category = g.Key,
                    EventCount = g.Count()
                })
                .ToListAsync();

            // Calculate total registrations per category separately for this organizer's events
            foreach (var category in categoryStats)
            {
                category.TotalRegistrations = await _context.Registrations
                    .Where(r => r.Event.Category == category.Category && r.Event.OrganizerId == user.Id)
                    .CountAsync();
            }

            var reports = new ReportsViewModel
            {
                EventParticipation = eventParticipation,
                UserGrowth = userGrowth,
                CategoryStats = categoryStats
            };

            return View(reports);
        }

        // GET: Organization/ExportReports
        public async Task<IActionResult> ExportReports(string format = "csv")
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // Get the same data as the Reports action but for this organizer only
            var events = await _context.Events
                .Include(e => e.Registrations)
                .Where(e => e.OrganizerId == user.Id)
                .ToListAsync();

            var eventParticipation = events.Select(e => new EventParticipationReport
            {
                EventTitle = e.Title,
                TotalRegistrations = e.Registrations.Count,
                ConfirmedRegistrations = e.Registrations.Count(r => r.Status == "confirmed"),
                CancelledRegistrations = e.Registrations.Count(r => r.Status == "cancelled")
            }).ToList();

            var participantIds = await _context.Registrations
                .Where(r => r.Event.OrganizerId == user.Id)
                .Select(r => r.StudentId)
                .Distinct()
                .ToListAsync();

            var userGrowth = await _context.Users
                .Where(u => participantIds.Contains(u.Id))
                .GroupBy(u => u.CreatedAt.Date)
                .Select(g => new UserGrowthReport
                {
                    Date = g.Key,
                    NewUsers = g.Count()
                })
                .OrderBy(r => r.Date)
                .ToListAsync();

            var categoryStats = await _context.Events
                .Where(e => e.OrganizerId == user.Id)
                .GroupBy(e => e.Category)
                .Select(g => new CategoryStatsReport
                {
                    Category = g.Key,
                    EventCount = g.Count()
                })
                .ToListAsync();

            foreach (var category in categoryStats)
            {
                category.TotalRegistrations = await _context.Registrations
                    .Where(r => r.Event.Category == category.Category && r.Event.OrganizerId == user.Id)
                    .CountAsync();
            }

            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

            return format.ToLower() switch
            {
                "csv" => await ExportToCsv(eventParticipation, userGrowth, categoryStats, timestamp, user.FullName),
                "excel" => await ExportToExcel(eventParticipation, userGrowth, categoryStats, timestamp, user.FullName),
                "pdf" => await ExportToPdf(eventParticipation, userGrowth, categoryStats, timestamp, user.FullName),
                _ => await ExportToCsv(eventParticipation, userGrowth, categoryStats, timestamp, user.FullName)
            };
        }

        private async Task<IActionResult> ExportToCsv(List<EventParticipationReport> eventParticipation, List<UserGrowthReport> userGrowth, List<CategoryStatsReport> categoryStats, string timestamp, string organizerName)
        {
            var csv = new System.Text.StringBuilder();

            // Header with organizer info
            csv.AppendLine($"=== ORGANIZATION REPORTS - {organizerName.ToUpper()} ===");
            csv.AppendLine($"Generated on: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            csv.AppendLine();

            // Event Participation Report
            csv.AppendLine("=== EVENT PARTICIPATION REPORT ===");
            csv.AppendLine("Event Title,Total Registrations,Confirmed Registrations,Cancelled Registrations,Participation Rate");
            
            foreach (var report in eventParticipation)
            {
                var participationRate = report.TotalRegistrations > 0 
                    ? (double)report.ConfirmedRegistrations / report.TotalRegistrations * 100 
                    : 0;
                csv.AppendLine($"\"{report.EventTitle}\",{report.TotalRegistrations},{report.ConfirmedRegistrations},{report.CancelledRegistrations},{participationRate:F2}%");
            }

            csv.AppendLine();
            csv.AppendLine("=== CATEGORY STATISTICS ===");
            csv.AppendLine("Category,Event Count,Total Registrations");
            
            foreach (var category in categoryStats)
            {
                csv.AppendLine($"\"{category.Category}\",{category.EventCount},{category.TotalRegistrations}");
            }

            csv.AppendLine();
            csv.AppendLine("=== PARTICIPANT GROWTH REPORT ===");
            csv.AppendLine("Date,New Participants");
            
            foreach (var growth in userGrowth)
            {
                csv.AppendLine($"{growth.Date:yyyy-MM-dd},{growth.NewUsers}");
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"organization_reports_{timestamp}.csv");
        }

        private async Task<IActionResult> ExportToExcel(List<EventParticipationReport> eventParticipation, List<UserGrowthReport> userGrowth, List<CategoryStatsReport> categoryStats, string timestamp, string organizerName)
        {
            // For now, we'll export as CSV with Excel-friendly formatting
            var csv = new System.Text.StringBuilder();

            // Event Participation Report
            csv.AppendLine($"Organization Reports - {organizerName}");
            csv.AppendLine($"Generated on: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            csv.AppendLine();
            csv.AppendLine("Event Participation Report");
            csv.AppendLine("Event Title\tTotal Registrations\tConfirmed Registrations\tCancelled Registrations\tParticipation Rate");
            
            foreach (var report in eventParticipation)
            {
                var participationRate = report.TotalRegistrations > 0 
                    ? (double)report.ConfirmedRegistrations / report.TotalRegistrations * 100 
                    : 0;
                csv.AppendLine($"{report.EventTitle}\t{report.TotalRegistrations}\t{report.ConfirmedRegistrations}\t{report.CancelledRegistrations}\t{participationRate:F2}%");
            }

            csv.AppendLine();
            csv.AppendLine("Category Statistics");
            csv.AppendLine("Category\tEvent Count\tTotal Registrations");
            
            foreach (var category in categoryStats)
            {
                csv.AppendLine($"{category.Category}\t{category.EventCount}\t{category.TotalRegistrations}");
            }

            csv.AppendLine();
            csv.AppendLine("Participant Growth Report");
            csv.AppendLine("Date\tNew Participants");
            
            foreach (var growth in userGrowth)
            {
                csv.AppendLine($"{growth.Date:yyyy-MM-dd}\t{growth.NewUsers}");
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "application/vnd.ms-excel", $"organization_reports_{timestamp}.xls");
        }

        private async Task<IActionResult> ExportToPdf(List<EventParticipationReport> eventParticipation, List<UserGrowthReport> userGrowth, List<CategoryStatsReport> categoryStats, string timestamp, string organizerName)
        {
            // For now, we'll create a simple HTML report that can be printed as PDF
            var html = $@"
<!DOCTYPE html>
<html>
<head>
    <title>Organization Reports - {organizerName}</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 20px; }}
        table {{ width: 100%; border-collapse: collapse; margin-bottom: 30px; }}
        th, td {{ border: 1px solid #ddd; padding: 8px; text-align: left; }}
        th {{ background-color: #f2f2f2; }}
        h1 {{ color: #333; }}
        h2 {{ color: #666; margin-top: 30px; }}
        .summary {{ background-color: #f9f9f9; padding: 15px; border-radius: 5px; margin-bottom: 20px; }}
        .organizer-info {{ background-color: #e7f3ff; padding: 15px; border-radius: 5px; margin-bottom: 20px; border-left: 4px solid #007bff; }}
    </style>
</head>
<body>
    <div class='organizer-info'>
        <h1>Organization Reports</h1>
        <h2>Organizer: {organizerName}</h2>
        <p>Generated on: {DateTime.Now:yyyy-MM-dd HH:mm:ss}</p>
    </div>
    
    <div class='summary'>
        <h3>Summary</h3>
        <p>Total Events: {eventParticipation.Count}</p>
        <p>Total Categories: {categoryStats.Count}</p>
        <p>Total Participant Growth Records: {userGrowth.Count}</p>
    </div>

    <h2>Event Participation Report</h2>
    <table>
        <thead>
            <tr>
                <th>Event Title</th>
                <th>Total Registrations</th>
                <th>Confirmed</th>
                <th>Cancelled</th>
                <th>Participation Rate</th>
            </tr>
        </thead>
        <tbody>";

            foreach (var report in eventParticipation)
            {
                var participationRate = report.TotalRegistrations > 0 
                    ? (double)report.ConfirmedRegistrations / report.TotalRegistrations * 100 
                    : 0;
                html += $@"
            <tr>
                <td>{report.EventTitle}</td>
                <td>{report.TotalRegistrations}</td>
                <td>{report.ConfirmedRegistrations}</td>
                <td>{report.CancelledRegistrations}</td>
                <td>{participationRate:F2}%</td>
            </tr>";
            }

            html += @"
        </tbody>
    </table>

    <h2>Category Statistics</h2>
    <table>
        <thead>
            <tr>
                <th>Category</th>
                <th>Event Count</th>
                <th>Total Registrations</th>
            </tr>
        </thead>
        <tbody>";

            foreach (var category in categoryStats)
            {
                html += $@"
            <tr>
                <td>{category.Category}</td>
                <td>{category.EventCount}</td>
                <td>{category.TotalRegistrations}</td>
            </tr>";
            }

            html += @"
        </tbody>
    </table>

    <h2>Participant Growth Report</h2>
    <table>
        <thead>
            <tr>
                <th>Date</th>
                <th>New Participants</th>
            </tr>
        </thead>
        <tbody>";

            foreach (var growth in userGrowth)
            {
                html += $@"
            <tr>
                <td>{growth.Date:yyyy-MM-dd}</td>
                <td>{growth.NewUsers}</td>
            </tr>";
            }

            html += @"
        </tbody>
    </table>
</body>
</html>";

            var bytes = System.Text.Encoding.UTF8.GetBytes(html);
            return File(bytes, "text/html", $"organization_reports_{timestamp}.html");
        }

        // GET: Organization/Announcements
        public async Task<IActionResult> Announcements()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            var announcements = await _context.Announcements
                .Include(a => a.Creator)
                .Where(a => a.CreatedBy == user.Id)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            return View(announcements);
        }

        // GET: Organization/CreateAnnouncement
        public IActionResult CreateAnnouncement()
        {
            var announcement = new Announcement();
            return View(announcement);
        }

        // POST: Organization/CreateAnnouncement
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAnnouncement(Announcement announcement)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return NotFound();
                
                // Set CreatedBy before validation
                announcement.CreatedBy = user.Id;
                announcement.CreatedAt = DateTime.UtcNow;
                
                if (ModelState.IsValid)
                {

                    _context.Announcements.Add(announcement);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Announcement created successfully!";
                    return RedirectToAction("Announcements");
                }
                else
                {
                    // Log validation errors for debugging
                    var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                    TempData["Error"] = $"Validation failed: {string.Join(", ", errors)}";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error creating announcement: {ex.Message}";
            }

            return View(announcement);
        }

        // GET: Organization/Moderation
        public async Task<IActionResult> Moderation()
        {
            var pendingModerations = await _context.ContentModerations
                .Include(m => m.Submitter)
                .Include(m => m.Moderator)
                .Where(m => m.Status == "Pending")
                .OrderByDescending(m => m.SubmittedAt)
                .ToListAsync();

            return View(pendingModerations);
        }

        // POST: Organization/ModerateContent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ModerateContent(int moderationId, string status, string notes)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            var moderation = await _context.ContentModerations.FindAsync(moderationId);
            if (moderation == null)
            {
                return NotFound();
            }

            moderation.Status = status;
            moderation.ModeratedBy = user.Id;
            moderation.ModeratedAt = DateTime.UtcNow;
            moderation.ModerationNotes = notes;

            if (status == "Rejected")
            {
                moderation.RejectionReason = notes;
            }

            _context.Update(moderation);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Content moderation updated successfully!";
            return RedirectToAction("Moderation");
        }

        // GET: Organization/Analytics
        public async Task<IActionResult> Analytics()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            var analytics = new
            {
                // Organization-specific statistics
                TotalEvents = await _context.Events.CountAsync(e => e.OrganizerId == user.Id),
                EventsThisMonth = await _context.Events.CountAsync(e => e.OrganizerId == user.Id && e.CreatedAt >= DateTime.UtcNow.AddMonths(-1)),
                PendingApproval = await _context.Events.CountAsync(e => e.OrganizerId == user.Id && !e.IsApproved),

                // Registration statistics
                TotalRegistrations = await _context.Registrations.CountAsync(r => r.Event.OrganizerId == user.Id),
                RegistrationsThisMonth = await _context.Registrations.CountAsync(r => r.Event.OrganizerId == user.Id && r.RegisteredOn >= DateTime.UtcNow.AddMonths(-1)),

                // Attendance statistics
                TotalAttendance = await _context.Attendances.CountAsync(a => a.Event.OrganizerId == user.Id && a.Attended),
                AttendanceRate = await _context.Registrations.AnyAsync(r => r.Event.OrganizerId == user.Id)
                    ? (double)await _context.Attendances.CountAsync(a => a.Event.OrganizerId == user.Id && a.Attended) / await _context.Registrations.CountAsync(r => r.Event.OrganizerId == user.Id) * 100 
                    : 0,

                // Feedback statistics
                TotalFeedback = await _context.Feedbacks.CountAsync(f => f.Event.OrganizerId == user.Id),
                AverageRating = await _context.Feedbacks.Where(f => f.Event.OrganizerId == user.Id).AverageAsync(f => (double?)f.Rating) ?? 0,

                // Certificate statistics
                TotalCertificates = await _context.Certificates.CountAsync(c => c.Event.OrganizerId == user.Id),
                CertificatesThisMonth = await _context.Certificates.CountAsync(c => c.Event.OrganizerId == user.Id && c.IssuedOn >= DateTime.UtcNow.AddMonths(-1))
            };

            return View(analytics);
        }

        // GET: Organization/Certificates
        public async Task<IActionResult> Certificates()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // Get events organized by this user
            var myEvents = await _context.Events
                .Where(e => e.OrganizerId == user.Id)
                .Select(e => e.EventId)
                .ToListAsync();

            // Get attendees for these events
            var attendees = await _context.Attendances
                .Include(a => a.Student)
                .Include(a => a.Event)
                .Where(a => myEvents.Contains(a.EventId) && a.Attended)
                .OrderByDescending(a => a.MarkedOn)
                .ToListAsync();

            // Get existing certificates
            var certificates = await _context.Certificates
                .Include(c => c.Event)
                .Include(c => c.Student)
                .Where(c => myEvents.Contains(c.EventId))
                .ToListAsync();

            // Create view model with attendees and their certificate status
            var viewModel = attendees.Select(a => new CertificateManagementViewModel
            {
                EventId = a.EventId,
                EventTitle = a.Event.Title,
                EventDate = a.Event.Date,
                StudentId = a.StudentId,
                StudentName = a.Student.FullName,
                StudentEmail = a.Student.Email,
                AttendedAt = a.MarkedOn,
                HasCertificate = certificates.Any(c => c.EventId == a.EventId && c.StudentId == a.StudentId),
                CertificateFee = certificates.FirstOrDefault(c => c.EventId == a.EventId && c.StudentId == a.StudentId)?.Fee ?? "Unpaid",
                CertificateUrl = certificates.FirstOrDefault(c => c.EventId == a.EventId && c.StudentId == a.StudentId)?.CertificateUrl
            }).ToList();

            return View(viewModel);
        }

        // GET: Organization/UploadCertificate
        public async Task<IActionResult> UploadCertificate(int eventId, int studentId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            // Verify the event belongs to this organization
            var eventItem = await _context.Events.FindAsync(eventId);
            if (eventItem == null || eventItem.OrganizerId != user.Id)
            {
                return NotFound();
            }

            // Check if student attended the event
            var attendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.EventId == eventId && a.StudentId == studentId && a.Attended);
            
            if (attendance == null)
            {
                TempData["Error"] = "Student did not attend this event.";
                return RedirectToAction("Events");
            }

            // Check if certificate fee is paid (you can implement this based on your payment system)
            var hasPaidFee = await CheckCertificateFeePaid(studentId, eventId);
            if (!hasPaidFee)
            {
                TempData["Error"] = "Certificate fee must be paid before uploading certificate.";
                return RedirectToAction("Events");
            }

            var student = await _userManager.FindByIdAsync(studentId.ToString());
            var model = new UploadCertificateViewModel
            {
                EventId = eventId,
                StudentId = studentId,
                EventTitle = eventItem.Title,
                StudentName = student?.FullName ?? "Unknown",
                EventDate = eventItem.Date
            };

            return View(model);
        }

        // POST: Organization/UploadCertificate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadCertificate(UploadCertificateViewModel model, IFormFile certificateFile)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            // Verify the event belongs to this organization
            var eventItem = await _context.Events.FindAsync(model.EventId);
            if (eventItem == null || eventItem.OrganizerId != user.Id)
            {
                return NotFound();
            }

            // Check if student attended the event
            var attendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.EventId == model.EventId && a.StudentId == model.StudentId && a.Attended);
            
            if (attendance == null)
            {
                TempData["Error"] = "Student did not attend this event.";
                return RedirectToAction("Certificates");
            }

            if (ModelState.IsValid && certificateFile != null && certificateFile.Length > 0)
            {
                // Save certificate file
                var fileName = $"{model.StudentId}_{model.EventId}_{DateTime.UtcNow:yyyyMMddHHmmss}.pdf";
                var filePath = Path.Combine("wwwroot", "certificates", fileName);
                
                // Ensure directory exists
                Directory.CreateDirectory(Path.GetDirectoryName(filePath));

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await certificateFile.CopyToAsync(stream);
                }

                // Create certificate record
                var certificate = new Certificate
                {
                    StudentId = model.StudentId,
                    EventId = model.EventId,
                    CertificateUrl = $"/certificates/{fileName}",
                    IssuedOn = DateTime.UtcNow,
                    FeePaid = true,
                    FeePaidOn = DateTime.UtcNow,
                    Fee = "Paid"
                };

                _context.Certificates.Add(certificate);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Certificate uploaded successfully!";
                return RedirectToAction("Certificates");
            }

            return View(model);
        }

        // POST: Organization/UpdateCertificateFee
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCertificateFee(int eventId, int studentId, string feeStatus)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // Verify the event belongs to this organization
            var eventItem = await _context.Events.FindAsync(eventId);
            if (eventItem == null || eventItem.OrganizerId != user.Id)
            {
                return NotFound();
            }

            // Check if student attended the event
            var attendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.EventId == eventId && a.StudentId == studentId && a.Attended);
            
            if (attendance == null)
            {
                TempData["Error"] = "Student did not attend this event.";
                return RedirectToAction("Certificates");
            }

            // Update or create certificate record
            var certificate = await _context.Certificates
                .FirstOrDefaultAsync(c => c.EventId == eventId && c.StudentId == studentId);

            if (certificate == null)
            {
                // Create new certificate record
                certificate = new Certificate
                {
                    StudentId = studentId,
                    EventId = eventId,
                    CertificateUrl = "", // Will be set when certificate is uploaded
                    IssuedOn = DateTime.UtcNow,
                    FeePaid = feeStatus == "Paid",
                    FeePaidOn = feeStatus == "Paid" ? DateTime.UtcNow : null,
                    Fee = feeStatus
                };
                _context.Certificates.Add(certificate);
            }
            else
            {
                // Update existing certificate
                certificate.FeePaid = feeStatus == "Paid";
                certificate.FeePaidOn = feeStatus == "Paid" ? DateTime.UtcNow : null;
                certificate.Fee = feeStatus;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Certificate fee status updated to {feeStatus}.";
            return RedirectToAction("Certificates");
        }

        // Helper method to check if certificate fee is paid
        private async Task<bool> CheckCertificateFeePaid(int studentId, int eventId)
        {
            // This is a placeholder implementation
            // You should implement this based on your payment system
            // For now, we'll assume fee is paid if student attended the event
            var attendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.EventId == eventId && a.StudentId == studentId && a.Attended);
            
            return attendance != null;
        }

        // GET: Organization/ScanAttendance
        public async Task<IActionResult> ScanAttendance()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            var events = await _context.Events
                .Where(e => e.OrganizerId == user.Id && e.IsActive && e.IsApproved)
                .OrderByDescending(e => e.Date)
                .ToListAsync();

            return View(events);
        }

        // GET: Organization/EventAttendance/{eventId}
        public async Task<IActionResult> EventAttendance(int eventId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            var eventItem = await _context.Events
                .Include(e => e.Organizer)
                .FirstOrDefaultAsync(e => e.EventId == eventId && e.OrganizerId == user.Id);

            if (eventItem == null)
            {
                return NotFound();
            }

            var attendances = await _context.Attendances
                .Include(a => a.Student)
                .Where(a => a.EventId == eventId)
                .OrderByDescending(a => a.MarkedOn)
                .ToListAsync();

            ViewBag.Event = eventItem;
            return View(attendances);
        }

        // GET: Organization/Gallery
        public async Task<IActionResult> Gallery()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            var photos = await _context.Photos
                .Include(p => p.Event)
                .Include(p => p.Uploader)
                .Where(p => p.Event.OrganizerId == user.Id && p.IsApproved && p.IsActive)
                .OrderByDescending(p => p.UploadedAt)
                .ToListAsync();

            return View(photos);
        }

        // GET: Organization/UploadPhoto
        public async Task<IActionResult> UploadPhoto()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // Debug: Log user ID
            System.Diagnostics.Debug.WriteLine($"UploadPhoto - User ID: {user.Id}");

            // First, let's check all events for this organizer
            var allEvents = await _context.Events
                .Where(e => e.OrganizerId == user.Id)
                .Select(e => new { e.EventId, e.Title, e.Date, e.Venue, e.IsApproved, e.IsActive })
                .ToListAsync();

            System.Diagnostics.Debug.WriteLine($"All events for organizer {user.Id}: {allEvents.Count}");
            foreach (var evt in allEvents)
            {
                System.Diagnostics.Debug.WriteLine($"Event: {evt.Title} (ID: {evt.EventId}, IsActive: {evt.IsActive}, IsApproved: {evt.IsApproved})");
            }

            // Now filter by IsActive
            var events = allEvents
                .Where(e => e.IsActive)
                .OrderByDescending(e => e.Date)
                .ToList();

            // Debug: Log events found
            System.Diagnostics.Debug.WriteLine($"UploadPhoto - Events found: {events.Count}");
            foreach (var evt in events)
            {
                System.Diagnostics.Debug.WriteLine($"Event: {evt.Title} (ID: {evt.EventId}, OrganizerId: {user.Id}, IsActive: true, IsApproved: {evt.IsApproved})");
            }

            ViewBag.Events = events;
            return View();
        }

        // POST: Organization/UploadPhoto
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadPhoto(int eventId, IFormFile file, string title, string? description)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Please select a file to upload.";
                return RedirectToAction("UploadPhoto");
            }

            // Validate file type (images only)
            var allowedTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
            if (!allowedTypes.Contains(file.ContentType))
            {
                TempData["Error"] = "Invalid file type. Only images (JPEG, PNG, GIF, WebP) are allowed.";
                return RedirectToAction("UploadPhoto");
            }

            // Validate file size (5MB max for photos)
            if (file.Length > 5 * 1024 * 1024)
            {
                TempData["Error"] = "File size too large. Maximum size is 5MB.";
                return RedirectToAction("UploadPhoto");
            }

            // Validate event access
            var eventItem = await _context.Events.FindAsync(eventId);
            if (eventItem == null)
            {
                TempData["Error"] = "Event not found.";
                return RedirectToAction("UploadPhoto");
            }

            if (eventItem.OrganizerId != user.Id)
            {
                TempData["Error"] = "You can only upload photos for your own events.";
                return RedirectToAction("UploadPhoto");
            }

            try
            {
                // Create uploads directory if it doesn't exist
                var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "photos");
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
                return RedirectToAction("UploadPhoto");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "An error occurred while uploading the photo.";
                return RedirectToAction("UploadPhoto");
            }
        }

        // GET: Organization/Feedback
        public async Task<IActionResult> Feedback()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // Get events organized by this user
            var myEvents = await _context.Events
                .Where(e => e.OrganizerId == user.Id)
                .Select(e => e.EventId)
                .ToListAsync();

            // Get feedback for these events (only approved feedback)
            var feedbacks = await _context.Feedbacks
                .Include(f => f.Event)
                .Include(f => f.Student)
                .Where(f => myEvents.Contains(f.EventId))
                .OrderByDescending(f => f.SubmittedOn)
                .ToListAsync();

            // Filter to show only approved feedback
            feedbacks = feedbacks.Where(f => f.IsApproved).ToList();

            // Group feedback by event
            var eventFeedbackGroups = feedbacks
                .GroupBy(f => f.EventId)
                .Select(g => new
                {
                    EventId = g.Key,
                    Event = g.First().Event,
                    Feedbacks = g.ToList(),
                    AverageRating = g.Average(f => f.Rating),
                    TotalFeedbacks = g.Count()
                })
                .OrderByDescending(g => g.TotalFeedbacks)
                .ToList();

            ViewBag.EventFeedbackGroups = eventFeedbackGroups;
            ViewBag.TotalFeedbacks = feedbacks.Count;
            ViewBag.OverallAverageRating = feedbacks.Any() ? feedbacks.Average(f => f.Rating) : 0;

            return View();
        }

        // GET: Organization/EventFeedback/{eventId}
        public async Task<IActionResult> EventFeedback(int eventId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            var eventItem = await _context.Events
                .Include(e => e.Organizer)
                .FirstOrDefaultAsync(e => e.EventId == eventId && e.OrganizerId == user.Id);

            if (eventItem == null)
            {
                return NotFound();
            }

            var feedbacks = await _context.Feedbacks
                .Include(f => f.Student)
                .Where(f => f.EventId == eventId)
                .OrderByDescending(f => f.SubmittedOn)
                .ToListAsync();

            // Filter to show only approved feedback
            feedbacks = feedbacks.Where(f => f.IsApproved).ToList();

            ViewBag.Event = eventItem;
            ViewBag.AverageRating = feedbacks.Any() ? feedbacks.Average(f => f.Rating) : 0;
            ViewBag.TotalFeedbacks = feedbacks.Count;

            return View(feedbacks);
        }
    }

    public class OrganizationDashboardViewModel
    {
        public int TotalEvents { get; set; }
        public int PendingEvents { get; set; }
        public int TotalRegistrations { get; set; }
        public int TotalParticipants { get; set; }
        public List<Event> RecentEvents { get; set; } = [];
        public List<Registration> RecentRegistrations { get; set; } = [];
        public string OrganizationName { get; set; } = string.Empty;
    }

    public class UploadCertificateViewModel
    {
        public int EventId { get; set; }
        public int StudentId { get; set; }
        public string EventTitle { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
    }

    public class CertificateManagementViewModel
    {
        public int EventId { get; set; }
        public string EventTitle { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public int StudentId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string StudentEmail { get; set; } = string.Empty;
        public DateTime AttendedAt { get; set; }
        public bool HasCertificate { get; set; }
        public string CertificateFee { get; set; } = "Unpaid";
        public string? CertificateUrl { get; set; }
    }

}
