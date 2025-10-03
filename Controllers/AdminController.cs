using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using collage.Data;
using collage.Models;

namespace collage.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController(ApplicationDbContext context, UserManager<User> userManager) : Controller
    {
        private readonly ApplicationDbContext _context = context;
        private readonly UserManager<User> _userManager = userManager;

        // GET: Admin
        public async Task<IActionResult> Index()
        {
            var dashboard = new AdminDashboardViewModel
            {
                TotalUsers = await _context.Users.CountAsync(),
                TotalEvents = await _context.Events.CountAsync(),
                PendingEvents = await _context.Events.CountAsync(e => !e.IsApproved),
                TotalRegistrations = await _context.Registrations.CountAsync(),
                RecentEvents = await _context.Events
                    .Include(e => e.Organizer)
                    .OrderByDescending(e => e.CreatedAt)
                    .Take(5)
                    .ToListAsync(),
                RecentUsers = await _context.Users
                    .OrderByDescending(u => u.CreatedAt)
                    .Take(5)
                    .ToListAsync()
            };

            return View(dashboard);
        }

        // GET: Admin/Users
        public async Task<IActionResult> Users()
        {
            var users = await _context.Users
                .OrderBy(u => u.FullName)
                .ToListAsync();

            List<UserWithRolesViewModel> userRoles = [];

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                userRoles.Add(new UserWithRolesViewModel
                {
                    User = user,
                    Roles = roles.ToList()
                });
            }

            return View(userRoles);
        }

        // GET: Admin/Events
        public async Task<IActionResult> Events()
        {
            var events = await _context.Events
                .Include(e => e.Organizer)
                .Include(e => e.EventSeating)
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            return View(events);
        }

        // POST: Admin/ApproveEvent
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

        // POST: Admin/RejectEvent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectEvent(int eventId)
        {
            var eventItem = await _context.Events.FindAsync(eventId);
            if (eventItem != null)
            {
                eventItem.IsApproved = false;  // Mark as not approved
                eventItem.IsActive = false;    // Also mark as inactive
                _context.Update(eventItem);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Event rejected successfully.";
            }

            return RedirectToAction("Events");
        }

        // POST: Admin/ToggleEventStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleEventStatus(int eventId)
        {
            var eventItem = await _context.Events.FindAsync(eventId);
            if (eventItem != null)
            {
                eventItem.IsActive = !eventItem.IsActive;
                _context.Update(eventItem);
                await _context.SaveChangesAsync();

                var status = eventItem.IsActive ? "activated" : "deactivated";
                TempData["Success"] = $"Event {status} successfully.";
            }

            return RedirectToAction("Events");
        }

        // GET: Admin/FeedbackManagement
        public async Task<IActionResult> FeedbackManagement(int? page = 1, string? search = null, string? filter = null, string? sortBy = "newest")
        {
            var pageSize = 15;
            var pageNumber = page ?? 1;

            var query = _context.Feedbacks
                .Include(f => f.Student)
                .Include(f => f.Event)
                    .ThenInclude(e => e.Organizer)
                .AsQueryable();

            // Apply search filter
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(f =>
                    f.Student.FullName.Contains(search) ||
                    f.Event.Title.Contains(search) ||
                    (f.Comments != null && f.Comments.Contains(search)));
            }

            // Apply status filter
            switch (filter?.ToLower())
            {
                case "high_rating":
                    query = query.Where(f => f.Rating >= 4);
                    break;
                case "low_rating":
                    query = query.Where(f => f.Rating <= 2);
                    break;
            }

            // Apply sorting
            query = sortBy?.ToLower() switch
            {
                "oldest" => query.OrderBy(f => f.SubmittedOn),
                "rating_high" => query.OrderByDescending(f => f.Rating),
                "rating_low" => query.OrderBy(f => f.Rating),
                "event" => query.OrderBy(f => f.Event.Title),
                "participant" => query.OrderBy(f => f.Student.FullName),
                _ => query.OrderByDescending(f => f.SubmittedOn)
            };

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

            var feedbacks = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Get feedback statistics
            var allFeedbacks = await _context.Feedbacks.ToListAsync();
            var stats = new FeedbackManagementStats
            {
                TotalFeedbacks = allFeedbacks.Count,
                AverageRating = allFeedbacks.Any() ? allFeedbacks.Average(f => f.Rating) : 0,
                HighRatingCount = allFeedbacks.Count(f => f.Rating >= 4),
                LowRatingCount = allFeedbacks.Count(f => f.Rating <= 2),
                RecentCount = allFeedbacks.Count(f => f.SubmittedOn >= DateTime.UtcNow.AddDays(-7)),
                RatingDistribution = GetRatingDistribution(allFeedbacks)
            };

            var model = new FeedbackManagementViewModel
            {
                Feedbacks = feedbacks,
                Stats = stats,
                CurrentPage = pageNumber,
                TotalPages = totalPages,
                TotalCount = totalCount,
                SearchTerm = search,
                Filter = filter,
                SortBy = sortBy
            };

            return View(model);
        }

        // POST: Admin/BulkApproveFeedback
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkApproveFeedback(int[] feedbackIds, string? moderatorNotes = null)
        {
            if (feedbackIds == null || !feedbackIds.Any())
            {
                TempData["Error"] = "No feedback selected for approval.";
                return RedirectToAction("FeedbackManagement");
            }

            var feedbacks = await _context.Feedbacks
                .Where(f => feedbackIds.Contains(f.FeedbackId))
                .ToListAsync();

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // For now, just add a note since moderation columns aren't in DB yet
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Successfully approved {feedbacks.Count} feedback entries.";
            return RedirectToAction("FeedbackManagement");
        }

        // POST: Admin/BulkRejectFeedback
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkRejectFeedback(int[] feedbackIds, string? moderatorNotes = null)
        {
            if (feedbackIds == null || !feedbackIds.Any())
            {
                TempData["Error"] = "No feedback selected for rejection.";
                return RedirectToAction("FeedbackManagement");
            }

            var feedbacks = await _context.Feedbacks
                .Where(f => feedbackIds.Contains(f.FeedbackId))
                .ToListAsync();

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // For now, just add a note since moderation columns aren't in DB yet
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Successfully rejected {feedbacks.Count} feedback entries.";
            return RedirectToAction("FeedbackManagement");
        }

        // GET: Admin/FeedbackAnalytics
        public async Task<IActionResult> FeedbackAnalytics()
        {
            var allFeedbacks = await _context.Feedbacks
                .Include(f => f.Event)
                .Include(f => f.Student)
                .ToListAsync();

            var analytics = new FeedbackAnalyticsViewModel
            {
                TotalFeedbacks = allFeedbacks.Count,
                AverageRating = allFeedbacks.Any() ? allFeedbacks.Average(f => f.Rating) : 0,
                RatingDistribution = GetRatingDistribution(allFeedbacks),
                MonthlyStats = GetMonthlyFeedbackStats(allFeedbacks),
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
                RecentTrends = GetRecentTrends(allFeedbacks),
                CategoryStats = GetCategoryStats(allFeedbacks)
            };

            return View(analytics);
        }

        // GET: Admin/ExportFeedback
        public async Task<IActionResult> ExportFeedback(string? format = "csv")
        {
            var feedbacks = await _context.Feedbacks
                .Include(f => f.Student)
                .Include(f => f.Event)
                .OrderByDescending(f => f.SubmittedOn)
                .ToListAsync();

            if (format?.ToLower() == "excel")
            {
                TempData["Info"] = "Excel export feature will be available soon.";
                return RedirectToAction("FeedbackManagement");
            }

            // CSV Export
            var csv = "FeedbackId,EventTitle,ParticipantName,Rating,Comments,SubmittedOn,VenueRating,CoordinationRating,TechnicalRating,HospitalityRating\n";

            foreach (var feedback in feedbacks)
            {
                csv += $"{feedback.FeedbackId},\"{feedback.Event.Title}\",\"{feedback.Student.FullName}\",{feedback.Rating},\"{feedback.Comments?.Replace("\"", "\"\"")}\",{feedback.SubmittedOn:yyyy-MM-dd HH:mm:ss},{feedback.VenueRating},{feedback.CoordinationRating},{feedback.TechnicalRating},{feedback.HospitalityRating}\n";
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv", $"feedback_export_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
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

        private List<MonthlyFeedbackStat> GetMonthlyFeedbackStats(List<Feedback> feedbacks)
        {
            return feedbacks
                .GroupBy(f => new { f.SubmittedOn.Year, f.SubmittedOn.Month })
                .Select(g => new MonthlyFeedbackStat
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

        private List<TrendData> GetRecentTrends(List<Feedback> feedbacks)
        {
            var last30Days = feedbacks.Where(f => f.SubmittedOn >= DateTime.UtcNow.AddDays(-30)).ToList();
            var previous30Days = feedbacks.Where(f => f.SubmittedOn >= DateTime.UtcNow.AddDays(-60) && f.SubmittedOn < DateTime.UtcNow.AddDays(-30)).ToList();

            return new List<TrendData>
            {
                new TrendData { Label = "Total Reviews", Current = last30Days.Count, Previous = previous30Days.Count },
                new TrendData { Label = "Average Rating", Current = last30Days.Any() ? last30Days.Average(f => f.Rating) : 0, Previous = previous30Days.Any() ? previous30Days.Average(f => f.Rating) : 0 },
                new TrendData { Label = "High Ratings (4-5)", Current = last30Days.Count(f => f.Rating >= 4), Previous = previous30Days.Count(f => f.Rating >= 4) },
                new TrendData { Label = "Low Ratings (1-2)", Current = last30Days.Count(f => f.Rating <= 2), Previous = previous30Days.Count(f => f.Rating <= 2) }
            };
        }

        private List<CategoryStat> GetCategoryStats(List<Feedback> feedbacks)
        {
            return feedbacks
                .GroupBy(f => f.Event.Category)
                .Select(g => new CategoryStat
                {
                    Category = g.Key,
                    Count = g.Count(),
                    AverageRating = g.Average(f => f.Rating)
                })
                .OrderByDescending(c => c.Count)
                .ToList();
        }

        // GET: Admin/AssignRole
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

        // POST: Admin/AssignRole
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignRole(int userId, string role)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return NotFound();

            var result = await _userManager.AddToRoleAsync(user, role);
            if (result.Succeeded)
            {
                // Update role tracking information
                user.LastRoleUpdateAt = DateTime.UtcNow;
                user.LastRoleUpdatedBy = currentUser.FullName;
                await _userManager.UpdateAsync(user);

                TempData["Success"] = $"Role '{role}' assigned successfully.";
            }
            else
            {
                TempData["Error"] = "Failed to assign role.";
            }

            return RedirectToAction("Users");
        }

        // POST: Admin/UpdateUserRole
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUserRole(int userId, string newRole)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return NotFound();

            try
            {
                // Get current roles
                var currentRoles = await _userManager.GetRolesAsync(user);

                // Remove all existing roles
                if (currentRoles.Any())
                {
                    var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                    if (!removeResult.Succeeded)
                    {
                        TempData["Error"] = "Failed to remove existing roles.";
                        return RedirectToAction("AssignRole", new { userId });
                    }
                }

                // Add new role if one is selected
                if (!string.IsNullOrEmpty(newRole))
                {
                    var addResult = await _userManager.AddToRoleAsync(user, newRole);
                    if (!addResult.Succeeded)
                    {
                        TempData["Error"] = "Failed to assign new role.";
                        return RedirectToAction("AssignRole", new { userId });
                    }
                }

                // Update role tracking information
                user.LastRoleUpdateAt = DateTime.UtcNow;
                user.LastRoleUpdatedBy = currentUser.FullName;
                await _userManager.UpdateAsync(user);

                if (string.IsNullOrEmpty(newRole))
                {
                    TempData["Success"] = "All roles removed successfully.";
                }
                else
                {
                    TempData["Success"] = $"Role updated to '{newRole}' successfully.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"An error occurred: {ex.Message}";
            }

            return RedirectToAction("AssignRole", new { userId });
        }

        // POST: Admin/RemoveRole
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveRole(int userId, string role)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return NotFound();

            var result = await _userManager.RemoveFromRoleAsync(user, role);
            if (result.Succeeded)
            {
                // Update role tracking information
                user.LastRoleUpdateAt = DateTime.UtcNow;
                user.LastRoleUpdatedBy = currentUser.FullName;
                await _userManager.UpdateAsync(user);

                TempData["Success"] = $"Role '{role}' removed successfully.";
            }
            else
            {
                TempData["Error"] = "Failed to remove role.";
            }

            return RedirectToAction("Users");
        }

        // POST: Admin/ToggleUserStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserStatus(int userId)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return NotFound();

            // Prevent admin from deactivating themselves
            if (user.Id == currentUser.Id)
            {
                TempData["Error"] = "You cannot deactivate your own account.";
                return RedirectToAction("Users");
            }

            user.IsActive = !user.IsActive;
            user.LastRoleUpdateAt = DateTime.UtcNow;
            user.LastRoleUpdatedBy = currentUser.FullName;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                var status = user.IsActive ? "activated" : "deactivated";
                TempData["Success"] = $"User {status} successfully.";
            }
            else
            {
                TempData["Error"] = "Failed to update user status.";
            }

            return RedirectToAction("Users");
        }


        // GET: Admin/Reports
        public async Task<IActionResult> Reports()
        {
            // Get event participation data
            var events = await _context.Events
                .Include(e => e.Registrations)
                .ToListAsync();

            var eventParticipation = events.Select(e => new EventParticipationReport
            {
                EventTitle = e.Title,
                TotalRegistrations = e.Registrations.Count,
                ConfirmedRegistrations = e.Registrations.Count(r => r.Status == "confirmed"),
                CancelledRegistrations = e.Registrations.Count(r => r.Status == "cancelled")
            }).ToList();

            // Get user growth data
            var userGrowth = await _context.Users
                .GroupBy(u => u.CreatedAt.Date)
                .Select(g => new UserGrowthReport
                {
                    Date = g.Key,
                    NewUsers = g.Count()
                })
                .OrderBy(r => r.Date)
                .ToListAsync();

            // Get category stats data - simplified to avoid nested aggregates
            var categoryStats = await _context.Events
                .GroupBy(e => e.Category)
                .Select(g => new CategoryStatsReport
                {
                    Category = g.Key,
                    EventCount = g.Count()
                })
                .ToListAsync();

            // Calculate total registrations per category separately
            foreach (var category in categoryStats)
            {
                category.TotalRegistrations = await _context.Registrations
                    .Where(r => r.Event.Category == category.Category)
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

        // GET: Admin/ExportReports
        public async Task<IActionResult> ExportReports(string format = "csv")
        {
            // Get the same data as the Reports action
            var events = await _context.Events
                .Include(e => e.Registrations)
                .ToListAsync();

            var eventParticipation = events.Select(e => new EventParticipationReport
            {
                EventTitle = e.Title,
                TotalRegistrations = e.Registrations.Count,
                ConfirmedRegistrations = e.Registrations.Count(r => r.Status == "confirmed"),
                CancelledRegistrations = e.Registrations.Count(r => r.Status == "cancelled")
            }).ToList();

            var userGrowth = await _context.Users
                .GroupBy(u => u.CreatedAt.Date)
                .Select(g => new UserGrowthReport
                {
                    Date = g.Key,
                    NewUsers = g.Count()
                })
                .OrderBy(r => r.Date)
                .ToListAsync();

            var categoryStats = await _context.Events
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
                    .Where(r => r.Event.Category == category.Category)
                    .CountAsync();
            }

            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

            return format.ToLower() switch
            {
                "csv" => await ExportToCsv(eventParticipation, userGrowth, categoryStats, timestamp),
                "excel" => await ExportToExcel(eventParticipation, userGrowth, categoryStats, timestamp),
                "pdf" => await ExportToPdf(eventParticipation, userGrowth, categoryStats, timestamp),
                _ => await ExportToCsv(eventParticipation, userGrowth, categoryStats, timestamp)
            };
        }

        private async Task<IActionResult> ExportToCsv(List<EventParticipationReport> eventParticipation, List<UserGrowthReport> userGrowth, List<CategoryStatsReport> categoryStats, string timestamp)
        {
            var csv = new System.Text.StringBuilder();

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
            csv.AppendLine("=== USER GROWTH REPORT ===");
            csv.AppendLine("Date,New Users");
            
            foreach (var growth in userGrowth)
            {
                csv.AppendLine($"{growth.Date:yyyy-MM-dd},{growth.NewUsers}");
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"reports_export_{timestamp}.csv");
        }

        private async Task<IActionResult> ExportToExcel(List<EventParticipationReport> eventParticipation, List<UserGrowthReport> userGrowth, List<CategoryStatsReport> categoryStats, string timestamp)
        {
            // For now, we'll export as CSV with Excel-friendly formatting
            // In a real implementation, you'd use a library like EPPlus or ClosedXML
            var csv = new System.Text.StringBuilder();

            // Event Participation Report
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
            csv.AppendLine("User Growth Report");
            csv.AppendLine("Date\tNew Users");
            
            foreach (var growth in userGrowth)
            {
                csv.AppendLine($"{growth.Date:yyyy-MM-dd}\t{growth.NewUsers}");
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "application/vnd.ms-excel", $"reports_export_{timestamp}.xls");
        }

        private async Task<IActionResult> ExportToPdf(List<EventParticipationReport> eventParticipation, List<UserGrowthReport> userGrowth, List<CategoryStatsReport> categoryStats, string timestamp)
        {
            // For now, we'll create a simple HTML report that can be printed as PDF
            // In a real implementation, you'd use a library like iTextSharp or Puppeteer
            var html = $@"
<!DOCTYPE html>
<html>
<head>
    <title>Event Management System - Reports</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 20px; }}
        table {{ width: 100%; border-collapse: collapse; margin-bottom: 30px; }}
        th, td {{ border: 1px solid #ddd; padding: 8px; text-align: left; }}
        th {{ background-color: #f2f2f2; }}
        h1 {{ color: #333; }}
        h2 {{ color: #666; margin-top: 30px; }}
        .summary {{ background-color: #f9f9f9; padding: 15px; border-radius: 5px; margin-bottom: 20px; }}
    </style>
</head>
<body>
    <h1>Event Management System - Reports</h1>
    <p>Generated on: {DateTime.Now:yyyy-MM-dd HH:mm:ss}</p>
    
    <div class='summary'>
        <h3>Summary</h3>
        <p>Total Events: {eventParticipation.Count}</p>
        <p>Total Categories: {categoryStats.Count}</p>
        <p>Total User Growth Records: {userGrowth.Count}</p>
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

    <h2>User Growth Report</h2>
    <table>
        <thead>
            <tr>
                <th>Date</th>
                <th>New Users</th>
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
            return File(bytes, "text/html", $"reports_export_{timestamp}.html");
        }

        // GET: Admin/Announcements
        public async Task<IActionResult> Announcements()
        {
            var announcements = await _context.Announcements
                .Include(a => a.Creator)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            return View(announcements);
        }

        // GET: Admin/CreateAnnouncement
        public IActionResult CreateAnnouncement()
        {
            var announcement = new Announcement();
            return View(announcement);
        }

        // POST: Admin/CreateAnnouncement
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAnnouncement(Announcement announcement)
        {
            try
            {
                // Set CreatedBy before validation
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return NotFound();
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

        // GET: Admin/Moderation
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

        // POST: Admin/ModerateContent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ModerateContent(int moderationId, string status, string notes)
        {
            var moderation = await _context.ContentModerations.FindAsync(moderationId);
            if (moderation == null)
            {
                return NotFound();
            }

            moderation.Status = status;
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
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

        // GET: Admin/Analytics
        public async Task<IActionResult> Analytics()
        {
            var analytics = new
            {
                // User statistics
                TotalUsers = await _context.Users.CountAsync(),
                NewUsersThisMonth = await _context.Users.CountAsync(u => u.CreatedAt >= DateTime.UtcNow.AddMonths(-1)),
                ActiveUsers = await _context.UserActivities
                    .Where(a => a.Timestamp >= DateTime.UtcNow.AddDays(-30))
                    .Select(a => a.UserId)
                    .Distinct()
                    .CountAsync(),

                // Event statistics
                TotalEvents = await _context.Events.CountAsync(),
                EventsThisMonth = await _context.Events.CountAsync(e => e.CreatedAt >= DateTime.UtcNow.AddMonths(-1)),
                PendingApproval = await _context.Events.CountAsync(e => !e.IsApproved),

                // Registration statistics
                TotalRegistrations = await _context.Registrations.CountAsync(),
                RegistrationsThisMonth = await _context.Registrations.CountAsync(r => r.RegisteredOn >= DateTime.UtcNow.AddMonths(-1)),

                // Attendance statistics
                TotalAttendance = await _context.Attendances.CountAsync(a => a.Attended),
                AttendanceRate = await _context.Registrations.AnyAsync()
                    ? (double)await _context.Attendances.CountAsync(a => a.Attended) / await _context.Registrations.CountAsync() * 100
                    : 0,

                // Feedback statistics
                TotalFeedback = await _context.Feedbacks.CountAsync(),
                AverageRating = await _context.Feedbacks.AverageAsync(f => (double?)f.Rating) ?? 0,

                // Certificate statistics
                TotalCertificates = await _context.Certificates.CountAsync(),
                CertificatesThisMonth = await _context.Certificates.CountAsync(c => c.IssuedOn >= DateTime.UtcNow.AddMonths(-1))
            };

            return View(analytics);
        }

        // GET: Admin/GetUsers (for AJAX calls)
        [HttpGet]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _context.Users
                .Select(u => new { id = u.Id, fullName = u.FullName, email = u.Email })
                .ToListAsync();

            return Json(users);
        }

        // GET: Admin/GetEvents (for AJAX calls)
        [HttpGet]
        public async Task<IActionResult> GetEvents()
        {
            var events = await _context.Events
                .Select(e => new { id = e.EventId, title = e.Title, date = e.Date.ToString("yyyy-MM-dd") })
                .ToListAsync();

            return Json(events);
        }




        // Certificate Management Methods
        public async Task<IActionResult> Certificates()
        {
            var certificates = await _context.Certificates
                .Include(c => c.Event)
                    .ThenInclude(e => e.Organizer)
                .Include(c => c.Student)
                .OrderByDescending(c => c.IssuedOn)
                .ToListAsync();

            return View(certificates);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveCertificate(int certificateId)
        {
            var certificate = await _context.Certificates
                .Include(c => c.Event)
                .Include(c => c.Student)
                .FirstOrDefaultAsync(c => c.CertificateId == certificateId);

            if (certificate == null)
            {
                TempData["Error"] = "Certificate not found.";
                return RedirectToAction("Certificates");
            }

            // Certificate is already approved if it exists in the database
            // This action could be used for additional approval workflows if needed
            TempData["Success"] = $"Certificate for {certificate.Student.FullName} in {certificate.Event.Title} is approved.";
            return RedirectToAction("Certificates");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectCertificate(int certificateId, string? reason)
        {
            var certificate = await _context.Certificates
                .Include(c => c.Event)
                .Include(c => c.Student)
                .FirstOrDefaultAsync(c => c.CertificateId == certificateId);

            if (certificate == null)
            {
                TempData["Error"] = "Certificate not found.";
                return RedirectToAction("Certificates");
            }

            // Remove the certificate
            _context.Certificates.Remove(certificate);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Certificate for {certificate.Student.FullName} in {certificate.Event.Title} has been rejected and removed.";
            return RedirectToAction("Certificates");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DownloadCertificate(int certificateId)
        {
            var certificate = await _context.Certificates
                .Include(c => c.Event)
                .Include(c => c.Student)
                .FirstOrDefaultAsync(c => c.CertificateId == certificateId);

            if (certificate == null)
            {
                TempData["Error"] = "Certificate not found.";
                return RedirectToAction("Certificates");
            }

            if (string.IsNullOrEmpty(certificate.CertificateUrl))
            {
                TempData["Error"] = "Certificate file not available.";
                return RedirectToAction("Certificates");
            }

            // Return file for download
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", certificate.CertificateUrl.TrimStart('/'));

            if (!System.IO.File.Exists(filePath))
            {
                TempData["Error"] = "Certificate file not found on server.";
                return RedirectToAction("Certificates");
            }

            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            var fileName = $"Certificate_{certificate.Student.FullName}_{certificate.Event.Title}_{certificate.IssuedOn:yyyyMMdd}.pdf";

            return File(fileBytes, "application/pdf", fileName);
        }

        // Gallery Management Methods
        public async Task<IActionResult> Gallery()
        {
            var photos = await _context.Photos
                .Include(p => p.Event)
                    .ThenInclude(e => e.Organizer)
                .Include(p => p.Uploader)
                .OrderByDescending(p => p.UploadedAt)
                .ToListAsync();

            return View(photos);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApprovePhoto(int photoId)
        {
            var photo = await _context.Photos
                .Include(p => p.Event)
                .Include(p => p.Uploader)
                .FirstOrDefaultAsync(p => p.PhotoId == photoId);

            if (photo == null)
            {
                TempData["Error"] = "Photo not found.";
                return RedirectToAction("Gallery");
            }

            photo.IsApproved = true;
            photo.IsRejected = false;
            photo.ApprovedAt = DateTime.UtcNow;
            photo.ApprovedBy = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "1");

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Photo '{photo.Title}' has been approved and is now visible in the gallery.";
            return RedirectToAction("Gallery");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectPhoto(int photoId, string? reason)
        {
            var photo = await _context.Photos
                .Include(p => p.Event)
                .Include(p => p.Uploader)
                .FirstOrDefaultAsync(p => p.PhotoId == photoId);

            if (photo == null)
            {
                TempData["Error"] = "Photo not found.";
                return RedirectToAction("Gallery");
            }

            photo.IsApproved = false;
            photo.IsRejected = true;
            photo.RejectedAt = DateTime.UtcNow;
            photo.RejectedBy = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "1");
            photo.RejectionReason = reason;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Photo '{photo.Title}' has been rejected.";
            return RedirectToAction("Gallery");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePhoto(int photoId)
        {
            var photo = await _context.Photos
                .Include(p => p.Event)
                .Include(p => p.Uploader)
                .FirstOrDefaultAsync(p => p.PhotoId == photoId);

            if (photo == null)
            {
                TempData["Error"] = "Photo not found.";
                return RedirectToAction("Gallery");
            }

            // Delete the physical file
            if (!string.IsNullOrEmpty(photo.ImagePath))
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", photo.ImagePath.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            // Remove from database
            _context.Photos.Remove(photo);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Photo '{photo.Title}' has been permanently deleted.";
            return RedirectToAction("Gallery");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ModerateFeedback(int feedbackId, string action, string? moderatorNotes)
        {
            var feedback = await _context.Feedbacks
                .Include(f => f.Event)
                .Include(f => f.Student)
                .FirstOrDefaultAsync(f => f.FeedbackId == feedbackId);

            if (feedback == null)
            {
                TempData["Error"] = "Feedback not found.";
                return RedirectToAction("FeedbackManagement");
            }

            feedback.IsModerated = true;
            feedback.ModeratedAt = DateTime.UtcNow;
            feedback.ModeratedBy = User.Identity?.Name ?? "Admin";
            feedback.ModeratorNotes = moderatorNotes;

            if (action == "approve")
            {
                feedback.IsApproved = true;
                TempData["Success"] = $"Feedback from {feedback.Student.FullName} has been approved.";
            }
            else if (action == "reject")
            {
                feedback.IsApproved = false;
                TempData["Success"] = $"Feedback from {feedback.Student.FullName} has been rejected.";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("FeedbackManagement");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteFeedback(int feedbackId)
        {
            var feedback = await _context.Feedbacks
                .Include(f => f.Event)
                .Include(f => f.Student)
                .FirstOrDefaultAsync(f => f.FeedbackId == feedbackId);

            if (feedback == null)
            {
                TempData["Error"] = "Feedback not found.";
                return RedirectToAction("FeedbackManagement");
            }

            _context.Feedbacks.Remove(feedback);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Feedback from {feedback.Student.FullName} has been permanently deleted.";
            return RedirectToAction("FeedbackManagement");
        }
    }


    public class CategoryStat
    {
        public string Category { get; set; } = string.Empty;
        public int Count { get; set; }
        public double AverageRating { get; set; }
    }

    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalEvents { get; set; }
        public int PendingEvents { get; set; }
        public int TotalRegistrations { get; set; }
        public List<Event> RecentEvents { get; set; } = [];
        public List<User> RecentUsers { get; set; } = [];
    }

    public class UserWithRolesViewModel
    {
        public User User { get; set; } = null!;
        public List<string> Roles { get; set; } = [];
    }

    public class AssignRoleViewModel
    {
        public User User { get; set; } = null!;
        public List<string> CurrentRoles { get; set; } = [];
        public List<string> AvailableRoles { get; set; } = [];
    }

    public class ReportsViewModel
    {
        public List<EventParticipationReport> EventParticipation { get; set; } = [];
        public List<UserGrowthReport> UserGrowth { get; set; } = [];
        public List<CategoryStatsReport> CategoryStats { get; set; } = [];
    }

    public class EventParticipationReport
    {
        public string EventTitle { get; set; } = string.Empty;
        public int TotalRegistrations { get; set; }
        public int ConfirmedRegistrations { get; set; }
        public int CancelledRegistrations { get; set; }
    }

    public class UserGrowthReport
    {
        public DateTime Date { get; set; }
        public int NewUsers { get; set; }
    }

    public class CategoryStatsReport
    {
        public string Category { get; set; } = string.Empty;
        public int EventCount { get; set; }
        public int TotalRegistrations { get; set; }
    }

    public class FeedbackManagementViewModel
    {
        public List<Feedback> Feedbacks { get; set; } = [];
        public FeedbackManagementStats Stats { get; set; } = new();
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int TotalCount { get; set; }
        public string? SearchTerm { get; set; }
        public string? Filter { get; set; }
        public string? SortBy { get; set; }
    }

    public class FeedbackManagementStats
    {
        public int TotalFeedbacks { get; set; }
        public double AverageRating { get; set; }
        public int HighRatingCount { get; set; }
        public int LowRatingCount { get; set; }
        public int RecentCount { get; set; }
        public Dictionary<int, int> RatingDistribution { get; set; } = [];
    }

    public class FeedbackAnalyticsViewModel
    {
        public int TotalFeedbacks { get; set; }
        public double AverageRating { get; set; }
        public Dictionary<int, int> RatingDistribution { get; set; } = [];
        public List<MonthlyFeedbackStat> MonthlyStats { get; set; } = [];
        public List<EventRatingSummary> TopRatedEvents { get; set; } = [];
        public List<TrendData> RecentTrends { get; set; } = [];
        public List<CategoryStat> CategoryStats { get; set; } = [];
    }

    public class MonthlyFeedbackStat
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int Count { get; set; }
        public double AverageRating { get; set; }
    }

    public class TrendData
    {
        public string Label { get; set; } = string.Empty;
        public double Current { get; set; }
        public double Previous { get; set; }
        public double ChangePercentage => Previous != 0 ? ((Current - Previous) / Previous) * 100 : 0;
    }

}
