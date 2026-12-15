using Microsoft.AspNetCore.Mvc;
using collage.Services;

namespace collage.Controllers
{
    /// <summary>JSON endpoint for the EventSphere Assistant widget.</summary>
    public class AssistantController : Controller
    {
        private readonly EventAssistantService _assistant;
        public AssistantController(EventAssistantService assistant) => _assistant = assistant;

        public record AskRequest(string? Question);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ask([FromBody] AskRequest request)
        {
            var reply = await _assistant.AskAsync(request?.Question);
            return Json(new
            {
                answer = reply.Answer,
                events = reply.Events.Select(e => new
                {
                    id = e.Id, title = e.Title, category = e.Category, date = e.Date,
                    venue = e.Venue, fee = e.Fee, seatsLeft = e.SeatsLeft, url = e.Url
                }),
                suggestions = reply.Suggestions
            });
        }
    }
}
