using Microsoft.EntityFrameworkCore;
using collage.Data;

namespace collage.Services
{
    public record AssistantEvent(int Id, string Title, string Category, string Date,
        string Venue, string Fee, int? SeatsLeft, string Url);

    public record AssistantReply(string Answer, List<AssistantEvent> Events, List<string> Suggestions);

    /// <summary>
    /// EventSphere Assistant: answers visitor questions from live event data
    /// (keyword/category/free/upcoming search over approved events) plus
    /// built-in guidance for registration, QR attendance and certificates.
    /// It runs fully on the server with no paid AI API and no API key, and it
    /// only ever reads approved, active events, so answers match what the
    /// public Events page shows.
    /// </summary>
    public class EventAssistantService
    {
        private readonly ApplicationDbContext _context;
        public EventAssistantService(ApplicationDbContext context) => _context = context;

        private static readonly string[] DefaultSuggestions =
        {
            "What events are coming up?",
            "Show free events",
            "How do I register?",
            "AI workshop"
        };

        private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "the","a","an","is","are","there","any","show","me","find","search","for","of","in","on",
            "what","which","when","where","please","event","events","upcoming","coming","next","all",
            "do","does","i","you","can","to","and","or","with","about","tell","give","list"
        };

        public async Task<AssistantReply> AskAsync(string? question)
        {
            var q = (question ?? string.Empty).Trim();
            if (q.Length == 0)
                return Reply("Ask me about upcoming events, free events, a category like Workshop, or how registration works.");
            if (q.Length > 300) q = q[..300];
            var lower = q.ToLowerInvariant();

            // Guidance intents first: they should not be treated as event searches.
            if (ContainsAny(lower, "how do i register", "how to register", "register for", "registration process", "sign up for an event", "join an event"))
                return Reply("Open Events, choose an event, then sign in and press Register on its details page. " +
                             "If the event is full you are added to the waitlist when waitlisting is enabled. " +
                             "Your registrations live under My Events, where you can also cancel before the event date.",
                             suggestions: new() { "What events are coming up?", "Show free events" });
            if (ContainsAny(lower, "cancel"))
                return Reply("Sign in, open My Events, and cancel the registration there. Cancellation is available before the event date; your seat is released for the waitlist.");
            if (ContainsAny(lower, "certificate"))
                return Reply("Certificates are issued after attendance is marked for an event. Signed-in participants can view and download theirs from the dashboard Certificates page; some events charge a separate certificate fee, shown on the event details page.");
            if (ContainsAny(lower, "qr", "attendance", "check in", "check-in"))
                return Reply("After registering, your event QR code is generated from your registration. Organizers scan it at the venue (camera scan or manual code) to mark attendance, and you can review it under My Attendance.");
            if (ContainsAny(lower, "create an event", "organize", "organise", "host an event", "add event"))
                return Reply("Organizer and Admin accounts can create events from the Events page. New events appear publicly after approval, with category, venue, capacity, fee and waitlist settings.");
            if (ContainsAny(lower, "contact", "support", "help desk"))
                return Reply("Use the Contact page for support, or the FAQ page for common questions about registration, attendance and certificates.");
            if (ContainsAny(lower, "hello", "hi ", "hey", "salam", "assalam") && lower.Length < 30)
                return Reply("Hello! I can search live EventSphere events for you. Try a topic, a category, or ask for free events.");

            var upcoming = await _context.Events
                .Include(e => e.EventSeating)
                .Where(e => e.IsActive && e.IsApproved && e.Date >= DateTime.Now.Date)
                .OrderBy(e => e.Date)
                .ToListAsync();

            if (upcoming.Count == 0)
                return Reply("There are no approved upcoming events right now. Please check the Events page again soon.");

            var wantsFree = ContainsAny(lower, "free", "no fee", "without fee");
            var tokens = lower.Split(new[] { ' ', ',', '.', '?', '!', '/', '-' }, StringSplitOptions.RemoveEmptyEntries)
                              .Where(t => t.Length > 2 && !StopWords.Contains(t) && t != "free")
                              .Distinct().ToList();

            var scored = upcoming
                .Select(e => (Event: e, Score: tokens.Sum(t =>
                    (e.Title.Contains(t, StringComparison.OrdinalIgnoreCase) ? 3 : 0) +
                    (e.Category.Contains(t, StringComparison.OrdinalIgnoreCase) ? 2 : 0) +
                    (e.Description.Contains(t, StringComparison.OrdinalIgnoreCase) ? 1 : 0) +
                    (e.Venue.Contains(t, StringComparison.OrdinalIgnoreCase) ? 1 : 0))))
                .Where(x => !wantsFree || x.Event.IsFree || (x.Event.RegistrationFee ?? 0) == 0)
                .ToList();

            List<Models.Event> matches;
            string answer;
            if (tokens.Count == 0)
            {
                matches = scored.Select(x => x.Event).Take(4).ToList();
                answer = wantsFree
                    ? $"Here are the next free events ({scored.Count} free upcoming in total):"
                    : $"Here are the next upcoming events ({upcoming.Count} approved upcoming in total):";
            }
            else
            {
                var hits = scored.Where(x => x.Score > 0).OrderByDescending(x => x.Score).ThenBy(x => x.Event.Date).ToList();
                if (hits.Count == 0)
                {
                    var cats = string.Join(", ", upcoming.Select(e => e.Category).Distinct().OrderBy(c => c));
                    return Reply($"I could not find an upcoming event matching \"{q}\". Categories with upcoming events: {cats}.",
                                 upcoming.Take(3).Select(ToDto).ToList());
                }
                matches = hits.Take(4).Select(x => x.Event).ToList();
                answer = hits.Count == 1
                    ? "I found 1 upcoming event that matches:"
                    : $"I found {hits.Count} upcoming events that match. The closest ones:";
            }

            return Reply(answer, matches.Select(ToDto).ToList());
        }

        private static AssistantEvent ToDto(Models.Event e)
        {
            var fee = e.IsFree || (e.RegistrationFee ?? 0) == 0
                ? "Free" : $"PKR {e.RegistrationFee:0}";
            int? seatsLeft = e.EventSeating == null ? null
                : Math.Max(0, e.EventSeating.TotalSeats - e.EventSeating.SeatsBooked);
            return new AssistantEvent(e.EventId, e.Title, e.Category,
                e.Date.ToString("ddd, dd MMM yyyy"), e.Venue, fee, seatsLeft,
                $"/Events/Details/{e.EventId}");
        }

        private static bool ContainsAny(string text, params string[] needles)
            => needles.Any(n => text.Contains(n, StringComparison.OrdinalIgnoreCase));

        private static AssistantReply Reply(string answer, List<AssistantEvent>? events = null,
            List<string>? suggestions = null)
            => new(answer, events ?? new(), suggestions ?? DefaultSuggestions.ToList());
    }
}
