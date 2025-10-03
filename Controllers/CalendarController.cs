using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using collage.Data;
using collage.Models;

namespace collage.Controllers
{
    [Authorize]
    public class CalendarController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CalendarController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Calendar/Export
        public async Task<IActionResult> Export(int eventId, string format = "ics")
        {
            var eventItem = await _context.Events
                .Include(e => e.Organizer)
                .FirstOrDefaultAsync(e => e.EventId == eventId);

            if (eventItem == null)
            {
                return NotFound();
            }

            if (format.ToLower() == "ics")
            {
                return await ExportToICS(eventItem);
            }

            return BadRequest("Unsupported format");
        }

        private async Task<IActionResult> ExportToICS(Event eventItem)
        {
            var icsContent = GenerateICSContent(eventItem);
            
            var fileName = $"Event_{eventItem.EventId}_{eventItem.Title.Replace(" ", "_")}.ics";
            
            return File(System.Text.Encoding.UTF8.GetBytes(icsContent), "text/calendar", fileName);
        }

        private string GenerateICSContent(Event eventItem)
        {
            var startDateTime = eventItem.Date.Add(eventItem.Time);
            var endDateTime = startDateTime.AddHours(2); // Default 2-hour duration
            
            var ics = $@"BEGIN:VCALENDAR
VERSION:2.0
PRODID:-//EventSphere//Event Calendar//EN
BEGIN:VEVENT
UID:{Guid.NewGuid()}@eventsphere.com
DTSTAMP:{DateTime.UtcNow:yyyyMMddTHHmmssZ}
DTSTART:{startDateTime:yyyyMMddTHHmmssZ}
DTEND:{endDateTime:yyyyMMddTHHmmssZ}
SUMMARY:{eventItem.Title}
DESCRIPTION:{eventItem.Description.Replace("\n", "\\n")}
LOCATION:{eventItem.Venue}
ORGANIZER:CN={eventItem.Organizer.FullName}:mailto:{eventItem.Organizer.Email}
STATUS:CONFIRMED
TRANSP:OPAQUE
END:VEVENT
END:VCALENDAR";

            return ics;
        }

        // GET: Calendar/AddToGoogle
        public IActionResult AddToGoogle(int eventId)
        {
            var eventItem = _context.Events.Find(eventId);
            if (eventItem == null)
            {
                return NotFound();
            }

            var startDateTime = eventItem.Date.Add(eventItem.Time);
            var endDateTime = startDateTime.AddHours(2);
            
            var googleUrl = $"https://calendar.google.com/calendar/render?action=TEMPLATE" +
                           $"&text={Uri.EscapeDataString(eventItem.Title)}" +
                           $"&dates={startDateTime:yyyyMMddTHHmmssZ}/{endDateTime:yyyyMMddTHHmmssZ}" +
                           $"&details={Uri.EscapeDataString(eventItem.Description)}" +
                           $"&location={Uri.EscapeDataString(eventItem.Venue)}";

            return Redirect(googleUrl);
        }

        // GET: Calendar/AddToOutlook
        public IActionResult AddToOutlook(int eventId)
        {
            var eventItem = _context.Events.Find(eventId);
            if (eventItem == null)
            {
                return NotFound();
            }

            var startDateTime = eventItem.Date.Add(eventItem.Time);
            var endDateTime = startDateTime.AddHours(2);
            
            var outlookUrl = $"https://outlook.live.com/calendar/0/deeplink/compose?subject={Uri.EscapeDataString(eventItem.Title)}" +
                           $"&startdt={startDateTime:yyyy-MM-ddTHH:mm:ss}" +
                           $"&enddt={endDateTime:yyyy-MM-ddTHH:mm:ss}" +
                           $"&body={Uri.EscapeDataString(eventItem.Description)}" +
                           $"&location={Uri.EscapeDataString(eventItem.Venue)}";

            return Redirect(outlookUrl);
        }
    }
}
