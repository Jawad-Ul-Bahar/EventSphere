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
    public class QRCodeController(ApplicationDbContext context, UserManager<User> userManager, IQRCodeService qrCodeService) : Controller
    {
        private readonly ApplicationDbContext _context = context;
        private readonly UserManager<User> _userManager = userManager;
        private readonly IQRCodeService _qrCodeService = qrCodeService;

        // GET: QRCode/Generate/{eventId}
        public async Task<IActionResult> Generate(int eventId)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return NotFound();

            // Check if user is registered for this event
            var registration = await _context.Registrations
                .Include(r => r.Event)
                .FirstOrDefaultAsync(r => r.EventId == eventId && r.StudentId == user.Id && r.Status == "confirmed");

            if (registration == null)
            {
                TempData["Error"] = "You are not registered for this event or registration is not confirmed.";
                return RedirectToAction("Index", "Events");
            }

            // Generate QR code data
            var qrData = _qrCodeService.GenerateEventQRCode(eventId, registration.RegistrationId);
            
            // Generate QR code image
            var qrCodeImage = _qrCodeService.GenerateQRCodeImage(qrData, 300);

            ViewBag.Event = registration.Event;
            ViewBag.QRCodeData = qrData;
            ViewBag.QRCodeImage = Convert.ToBase64String(qrCodeImage);

            return View();
        }

        // GET: QRCode/Scan
        [Authorize(Roles = "Organizer,Admin")]
        public IActionResult Scan()
        {
            return View();
        }

        // POST: QRCode/Scan
        [HttpPost]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> Scan(string qrData)
        {
            if (string.IsNullOrEmpty(qrData))
            {
                TempData["Error"] = "No QR code data received.";
                return View();
            }

            if (!_qrCodeService.ValidateQRCode(qrData, out var eventId, out var registrationId))
            {
                TempData["Error"] = "Invalid or expired QR code.";
                return View();
            }

            // Check if registration exists and is confirmed
            var registration = await _context.Registrations
                .Include(r => r.Event)
                .Include(r => r.Student)
                .FirstOrDefaultAsync(r => r.RegistrationId == registrationId && r.EventId == eventId && r.Status == "confirmed");

            if (registration == null)
            {
                TempData["Error"] = "Registration not found or not confirmed.";
                return View();
            }

            // Check if user has permission to scan this event's QR codes
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
            var isOrganizer = await _userManager.IsInRoleAsync(user, "Organizer");

            // If user is organizer, check if they own this event
            if (isOrganizer && !isAdmin && registration.Event.OrganizerId != user.Id)
            {
                TempData["Error"] = "You can only scan QR codes for your own events.";
                return View();
            }

            // No time validation - QR codes can be used at any time

            // Check if already marked attendance
            var existingAttendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.EventId == eventId && a.StudentId == registration.StudentId);

            if (existingAttendance != null)
            {
                TempData["Warning"] = $"Attendance already marked for {registration.Student.FullName} at {existingAttendance.MarkedOn:MMM dd, yyyy 'at' hh:mm}.";
                return View();
            }

            // Mark attendance
            var attendance = new Attendance
            {
                EventId = eventId,
                StudentId = registration.StudentId,
                Attended = true,
                MarkedOn = DateTime.UtcNow,
                QRCode = qrData
            };

            _context.Attendances.Add(attendance);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Attendance marked successfully for {registration.Student.FullName}.";
            
            ViewBag.Registration = registration;
            ViewBag.Attendance = attendance;

            return View();
        }

        // GET: QRCode/CameraScan
        [Authorize(Roles = "Organizer,Admin")]
        public IActionResult CameraScan()
        {
            return View();
        }

        // POST: QRCode/ProcessImage
        [HttpPost]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> ProcessImage(string base64Image)
        {
            if (string.IsNullOrEmpty(base64Image))
            {
                return Json(new { success = false, message = "No image data received." });
            }

            // Decode QR code from base64 image
            var qrData = _qrCodeService.DecodeQRCodeFromBase64(base64Image);
            
            if (string.IsNullOrEmpty(qrData))
            {
                return Json(new { success = false, message = "No QR code found in the image." });
            }

            // Process the decoded QR code
            return await ProcessQRCode(qrData);
        }

        // POST: QRCode/ProcessQRCode
        [HttpPost]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> ProcessQRCode([FromForm] string qrData)
        {
            // Debug logging
            Console.WriteLine($"ProcessQRCode called with qrData: '{qrData}'");
            
            if (string.IsNullOrEmpty(qrData))
            {
                Console.WriteLine("QR data is null or empty");
                return Json(new { success = false, message = "No QR code data received." });
            }

            if (!_qrCodeService.ValidateQRCode(qrData, out var eventId, out var registrationId))
            {
                Console.WriteLine($"QR code validation failed for: '{qrData}'");
                return Json(new { success = false, message = "Invalid or expired QR code." });
            }
            
            Console.WriteLine($"QR code validated - EventId: {eventId}, RegistrationId: {registrationId}");

            // Check if registration exists and is confirmed
            var registration = await _context.Registrations
                .Include(r => r.Event)
                .Include(r => r.Student)
                .FirstOrDefaultAsync(r => r.RegistrationId == registrationId && r.EventId == eventId && r.Status == "confirmed");

            if (registration == null)
            {
                Console.WriteLine($"Registration not found - EventId: {eventId}, RegistrationId: {registrationId}");
                return Json(new { success = false, message = "Registration not found or not confirmed." });
            }
            
            Console.WriteLine($"Registration found - Student: {registration.Student.FullName}, Event: {registration.Event.Title}");

            // Check if user has permission to scan this event's QR codes
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found." });
            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
            var isOrganizer = await _userManager.IsInRoleAsync(user, "Organizer");

            // If user is organizer, check if they own this event
            if (isOrganizer && !isAdmin && registration.Event.OrganizerId != user.Id)
            {
                Console.WriteLine($"Organizer {user.Id} tried to scan QR for event {eventId} owned by {registration.Event.OrganizerId}");
                return Json(new { success = false, message = "You can only scan QR codes for your own events." });
            }

            // Check if already marked attendance
            var existingAttendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.EventId == eventId && a.StudentId == registration.StudentId);

            if (existingAttendance != null)
            {
                return Json(new { 
                    success = false, 
                    message = $"Attendance already marked for {registration.Student.FullName} at {existingAttendance.MarkedOn:MMM dd, yyyy 'at' hh:mm}.",
                    alreadyMarked = true
                });
            }

            // Mark attendance
            var attendance = new Attendance
            {
                EventId = eventId,
                StudentId = registration.StudentId,
                Attended = true,
                MarkedOn = DateTime.UtcNow,
                QRCode = qrData
            };

            _context.Attendances.Add(attendance);
            await _context.SaveChangesAsync();

            return Json(new { 
                success = true, 
                message = $"Attendance marked successfully for {registration.Student.FullName}.",
                studentName = registration.Student.FullName,
                studentId = registration.Student.Id,
                studentEmail = registration.Student.Email,
                studentPhone = registration.Student.PhoneNumber,
                eventTitle = registration.Event.Title,
                eventId = eventId,
                registrationId = registrationId,
                markedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
            });
        }

        // GET: QRCode/Attendance/{eventId}
        public async Task<IActionResult> Attendance(int eventId)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return NotFound();

            // Check if user is organizer or admin
            var isOrganizer = await _userManager.IsInRoleAsync(user, "Organizer");
            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");

            if (!isOrganizer && !isAdmin)
            {
                TempData["Error"] = "You don't have permission to view attendance.";
                return RedirectToAction("Index", "Events");
            }

            var eventEntity = await _context.Events
                .Include(e => e.Organizer)
                .FirstOrDefaultAsync(e => e.EventId == eventId);

            if (eventEntity == null)
            {
                TempData["Error"] = "Event not found.";
                return RedirectToAction("Index", "Events");
            }

            // Check if user is the organizer of this event (unless admin)
            if (!isAdmin && eventEntity.OrganizerId != user.Id)
            {
                TempData["Error"] = "You can only view attendance for your own events.";
                return RedirectToAction("Index", "Events");
            }

            var attendance = await _context.Attendances
                .Include(a => a.Student)
                .Where(a => a.EventId == eventId)
                .OrderBy(a => a.Student.FullName)
                .ToListAsync();

            var registrations = await _context.Registrations
                .Include(r => r.Student)
                .Where(r => r.EventId == eventId && r.Status == "confirmed")
                .OrderBy(r => r.Student.FullName)
                .ToListAsync();

            ViewBag.Event = eventEntity;
            ViewBag.Attendance = attendance;
            ViewBag.Registrations = registrations;

            return View();
        }

        // GET: QRCode/MyAttendance
        public async Task<IActionResult> MyAttendance()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            var myAttendance = await _context.Attendances
                .Include(a => a.Event)
                .Where(a => a.StudentId == user.Id)
                .OrderByDescending(a => a.MarkedOn)
                .ToListAsync();

            return View(myAttendance);
        }

        // GET: QRCode/SimpleScan
        public IActionResult SimpleScan()
        {
            return View();
        }
    }
}
