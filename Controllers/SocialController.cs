using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using collage.Data;
using collage.Models;

namespace collage.Controllers
{
    [Authorize]
    public class SocialController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public SocialController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // POST: Social/Share
        [HttpPost]
        public async Task<IActionResult> Share(int eventId, string platform, string message = "")
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            
            var eventItem = await _context.Events.FindAsync(eventId);

            if (eventItem == null)
            {
                return NotFound();
            }

            // Log the share action
            var shareLog = new EventShareLog
            {
                UserId = user.Id,
                EventId = eventId,
                Platform = platform,
                ShareMessage = message,
                ShareTimestamp = DateTime.UtcNow
            };

            _context.EventShareLog.Add(shareLog);
            await _context.SaveChangesAsync();

            // Generate share URLs based on platform
            var shareUrl = GenerateShareUrl(eventId, platform, message, eventItem);
            
            return Json(new { success = true, url = shareUrl });
        }

        private string GenerateShareUrl(int eventId, string platform, string message, Event eventItem)
        {
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var eventUrl = $"{baseUrl}/Events/Details/{eventId}";
            var eventTitle = eventItem.Title;
            var eventDescription = eventItem.Description.Length > 200 
                ? eventItem.Description.Substring(0, 200) + "..." 
                : eventItem.Description;

            return platform.ToLower() switch
            {
                "facebook" => $"https://www.facebook.com/sharer/sharer.php?u={Uri.EscapeDataString(eventUrl)}",
                "twitter" => $"https://twitter.com/intent/tweet?text={Uri.EscapeDataString($"{eventTitle} - {eventDescription}")}&url={Uri.EscapeDataString(eventUrl)}",
                "linkedin" => $"https://www.linkedin.com/sharing/share-offsite/?url={Uri.EscapeDataString(eventUrl)}",
                "whatsapp" => $"https://wa.me/?text={Uri.EscapeDataString($"{eventTitle} - {eventUrl}")}",
                "telegram" => $"https://t.me/share/url?url={Uri.EscapeDataString(eventUrl)}&text={Uri.EscapeDataString(eventTitle)}",
                "email" => $"mailto:?subject={Uri.EscapeDataString(eventTitle)}&body={Uri.EscapeDataString($"{eventDescription}\n\n{eventUrl}")}",
                _ => eventUrl
            };
        }

        // GET: Social/ShareButtons
        public IActionResult ShareButtons(int eventId)
        {
            ViewBag.EventId = eventId;
            return PartialView("_ShareButtons");
        }
    }
}
