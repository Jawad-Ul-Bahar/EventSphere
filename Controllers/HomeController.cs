using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using collage.Models;
using collage.Data;
using Microsoft.AspNetCore.Mvc;

namespace collage.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context, UserManager<User> userManager)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var upcomingEvents = await _context.Events
                .Include(e => e.Organizer)
                .Include(e => e.EventSeating)
                .Where(e => e.IsActive && e.IsApproved && e.Date >= DateTime.Now)
                .OrderBy(e => e.Date)
                .Take(6)
                .ToListAsync();

            var recentEvents = await _context.Events
                .Include(e => e.Organizer)
                .Where(e => e.IsActive && e.IsApproved && e.Date < DateTime.Now)
                .OrderByDescending(e => e.Date)
                .Take(3)
                .ToListAsync();

            var categories = await _context.Events
                .Where(e => e.IsActive && e.IsApproved)
                .Select(e => e.Category)
                .Distinct()
                .ToListAsync();

            var approvedFeedbacks = await _context.Feedbacks
                .Include(f => f.Student)
                .Include(f => f.Event)
                .Where(f => f.IsApproved)
                .OrderByDescending(f => f.SubmittedOn)
                .Take(5)
                .ToListAsync();

            var model = new HomeViewModel
            {
                UpcomingEvents = upcomingEvents,
                RecentEvents = recentEvents,
                Categories = categories,
                ApprovedFeedbacks = approvedFeedbacks
            };

            return View(model);
        }

        public IActionResult About()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }

        public IActionResult Sitemap()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult FAQ()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }

    public class HomeViewModel
    {
        public List<Event> UpcomingEvents { get; set; } = [];
        public List<Event> RecentEvents { get; set; } = [];
        public List<string> Categories { get; set; } = [];
        public List<Feedback> ApprovedFeedbacks { get; set; } = [];
    }
}
