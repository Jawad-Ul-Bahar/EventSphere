using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using collage.Data;
using collage.Models;
using collage.Hubs;

namespace collage.Services
{
    public interface INotificationService
    {
        Task SendEventCreatedNotificationAsync(Event eventItem);
        Task SendEventApprovedNotificationAsync(Event eventItem);
        Task SendEventRejectedNotificationAsync(Event eventItem);
        Task SendEventUpdatedNotificationAsync(Event eventItem);
        Task SendEventCancelledNotificationAsync(Event eventItem);
        Task SendRegistrationConfirmationNotificationAsync(Registration registration);
        Task SendRegistrationCancelledNotificationAsync(Registration registration);
        Task SendEventReminderNotificationAsync(Event eventItem, int daysBefore = 1);
        Task SendCertificateAvailableNotificationAsync(Certificate certificate);
        Task SendSystemAnnouncementNotificationAsync(Announcement announcement);
        Task SendEventCapacityFullNotificationAsync(Event eventItem);
        Task SendWaitlistConfirmationNotificationAsync(EventWaitlist waitlist);
        Task SendFeedbackRequestNotificationAsync(Event eventItem);
        Task SendAttendanceMarkedNotificationAsync(Attendance attendance);
        Task CreateSystemNotificationAsync(string title, string message, string type, string targetType, int? targetUserId = null, string? targetRole = null, int? targetEventId = null, int priority = 1, string? actionUrl = null, string? actionText = null);
    }

    public class NotificationService : INotificationService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly IEmailService _emailService;

        public NotificationService(ApplicationDbContext context, UserManager<User> userManager, IHubContext<NotificationHub> hubContext, IEmailService emailService)
        {
            _context = context;
            _userManager = userManager;
            _hubContext = hubContext;
            _emailService = emailService;
        }

        public async Task SendEventCreatedNotificationAsync(Event eventItem)
        {
            await CreateSystemNotificationAsync(
                "New Event Created",
                $"A new event '{eventItem.Title}' has been created and is pending approval.",
                "event",
                "role",
                targetRole: "Admin",
                priority: 2,
                actionUrl: $"/Admin/Events",
                actionText: "Review Event"
            );
        }

        public async Task SendEventApprovedNotificationAsync(Event eventItem)
        {
            // Notify the organizer
            await CreateSystemNotificationAsync(
                "Event Approved",
                $"Your event '{eventItem.Title}' has been approved and is now live.",
                "success",
                "specific_user",
                targetUserId: eventItem.OrganizerId,
                priority: 2,
                actionUrl: $"/Events/Details/{eventItem.EventId}",
                actionText: "View Event"
            );

            // Notify all users about the new event
            await CreateSystemNotificationAsync(
                "New Event Available",
                $"A new event '{eventItem.Title}' is now available for registration.",
                "event",
                "all",
                priority: 1,
                actionUrl: $"/Events/Details/{eventItem.EventId}",
                actionText: "View Event"
            );
        }

        public async Task SendEventRejectedNotificationAsync(Event eventItem)
        {
            await CreateSystemNotificationAsync(
                "Event Rejected",
                $"Your event '{eventItem.Title}' has been rejected. Please contact admin for details.",
                "error",
                "specific_user",
                targetUserId: eventItem.OrganizerId,
                priority: 2,
                actionUrl: $"/Events/Details/{eventItem.EventId}",
                actionText: "View Event"
            );
        }

        public async Task SendEventUpdatedNotificationAsync(Event eventItem)
        {
            // Notify registered participants
            await CreateSystemNotificationAsync(
                "Event Updated",
                $"The event '{eventItem.Title}' has been updated. Please check the latest details.",
                "warning",
                "event_participants",
                targetEventId: eventItem.EventId,
                priority: 2,
                actionUrl: $"/Events/Details/{eventItem.EventId}",
                actionText: "View Updated Event"
            );
        }

        public async Task SendEventCancelledNotificationAsync(Event eventItem)
        {
            // Notify registered participants
            await CreateSystemNotificationAsync(
                "Event Cancelled",
                $"The event '{eventItem.Title}' has been cancelled. We apologize for any inconvenience.",
                "error",
                "event_participants",
                targetEventId: eventItem.EventId,
                priority: 3,
                actionUrl: $"/Events/Details/{eventItem.EventId}",
                actionText: "View Details"
            );
        }

        public async Task SendRegistrationConfirmationNotificationAsync(Registration registration)
        {
            await CreateSystemNotificationAsync(
                "Registration Confirmed",
                $"Your registration for '{registration.Event.Title}' has been confirmed.",
                "success",
                "specific_user",
                targetUserId: registration.StudentId,
                priority: 1,
                actionUrl: $"/Events/Details/{registration.EventId}",
                actionText: "View Event"
            );
        }

        public async Task SendRegistrationCancelledNotificationAsync(Registration registration)
        {
            await CreateSystemNotificationAsync(
                "Registration Cancelled",
                $"Your registration for '{registration.Event.Title}' has been cancelled.",
                "info",
                "specific_user",
                targetUserId: registration.StudentId,
                priority: 1,
                actionUrl: $"/Events/Details/{registration.EventId}",
                actionText: "View Event"
            );
        }

        public async Task SendEventReminderNotificationAsync(Event eventItem, int daysBefore = 1)
        {
            var message = daysBefore == 0 
                ? $"Reminder: The event '{eventItem.Title}' is today at {eventItem.Time:HH:mm}."
                : $"Reminder: The event '{eventItem.Title}' is in {daysBefore} day(s).";

            await CreateSystemNotificationAsync(
                "Event Reminder",
                message,
                "info",
                "event_participants",
                targetEventId: eventItem.EventId,
                priority: 2,
                actionUrl: $"/Events/Details/{eventItem.EventId}",
                actionText: "View Event"
            );
        }

        public async Task SendCertificateAvailableNotificationAsync(Certificate certificate)
        {
            await CreateSystemNotificationAsync(
                "Certificate Available",
                $"Your certificate for '{certificate.Event.Title}' is now available for download.",
                "success",
                "specific_user",
                targetUserId: certificate.StudentId,
                priority: 1,
                actionUrl: $"/Dashboard/SavedMedia",
                actionText: "Download Certificate"
            );
        }

        public async Task SendSystemAnnouncementNotificationAsync(Announcement announcement)
        {
            await CreateSystemNotificationAsync(
                announcement.Title,
                announcement.Message,
                "system",
                "all",
                priority: announcement.Priority,
                actionUrl: announcement.ActionUrl,
                actionText: announcement.ActionText
            );
        }

        public async Task SendEventCapacityFullNotificationAsync(Event eventItem)
        {
            await CreateSystemNotificationAsync(
                "Event Full",
                $"The event '{eventItem.Title}' has reached its maximum capacity. You have been added to the waitlist.",
                "warning",
                "event_participants",
                targetEventId: eventItem.EventId,
                priority: 2,
                actionUrl: $"/Events/Details/{eventItem.EventId}",
                actionText: "View Event"
            );
        }

        public async Task SendWaitlistConfirmationNotificationAsync(EventWaitlist waitlist)
        {
            await CreateSystemNotificationAsync(
                "Waitlist Confirmation",
                $"A spot has opened up for '{waitlist.Event.Title}'. You have been automatically registered.",
                "success",
                "specific_user",
                targetUserId: waitlist.UserId,
                priority: 2,
                actionUrl: $"/Events/Details/{waitlist.EventId}",
                actionText: "View Event"
            );
        }

        public async Task SendFeedbackRequestNotificationAsync(Event eventItem)
        {
            await CreateSystemNotificationAsync(
                "Feedback Request",
                $"Please provide feedback for the event '{eventItem.Title}' you attended.",
                "info",
                "event_participants",
                targetEventId: eventItem.EventId,
                priority: 1,
                actionUrl: $"/Feedback/Create?eventId={eventItem.EventId}",
                actionText: "Submit Feedback"
            );
        }

        public async Task SendAttendanceMarkedNotificationAsync(Attendance attendance)
        {
            await CreateSystemNotificationAsync(
                "Attendance Marked",
                $"Your attendance for '{attendance.Event.Title}' has been recorded.",
                "success",
                "specific_user",
                targetUserId: attendance.StudentId,
                priority: 1,
                actionUrl: $"/QRCode/MyAttendance",
                actionText: "View Attendance"
            );
        }

        public async Task CreateSystemNotificationAsync(string title, string message, string type, string targetType, int? targetUserId = null, string? targetRole = null, int? targetEventId = null, int priority = 1, string? actionUrl = null, string? actionText = null)
        {
            // For "all" target type, create a single notification
            if (targetType == "all")
            {
                var notification = new UserNotification
                {
                    Title = title,
                    Message = message,
                    Type = type,
                    TargetType = targetType,
                    TargetUserId = null,
                    TargetRole = null,
                    TargetEventId = targetEventId,
                    Priority = priority,
                    ActionUrl = actionUrl,
                    ActionText = actionText,
                    IconClass = GetIconClassForType(type),
                    CreatedBy = null,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true,
                    IsSystemGenerated = true,
                    ExpiresAt = DateTime.UtcNow.AddDays(30)
                };

                _context.UserNotifications.Add(notification);
                await _context.SaveChangesAsync();

                // Send real-time notification via SignalR
                await SendRealTimeNotification(notification);

                // Send email notification to all users
                await SendEmailNotificationToAllUsers(title, message, type, actionUrl, actionText);
            }
            else
            {
                // For specific targets, create individual notifications
                await SendNotificationToTargets(new UserNotification
                {
                    Title = title,
                    Message = message,
                    Type = type,
                    TargetType = targetType,
                    TargetUserId = targetUserId,
                    TargetRole = targetRole,
                    TargetEventId = targetEventId,
                    Priority = priority,
                    ActionUrl = actionUrl,
                    ActionText = actionText,
                    IconClass = GetIconClassForType(type),
                    CreatedBy = null,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true,
                    IsSystemGenerated = true,
                    ExpiresAt = DateTime.UtcNow.AddDays(30)
                });
            }
        }

        private async Task SendNotificationToTargets(UserNotification notification)
        {
            List<User> targetUsers = [];

            switch (notification.TargetType)
            {
                case "all":
                    targetUsers = await _context.Users.ToListAsync();
                    break;
                case "specific_user":
                    if (notification.TargetUserId.HasValue)
                    {
                        var user = await _userManager.FindByIdAsync(notification.TargetUserId.Value.ToString());
                        if (user != null) targetUsers.Add(user);
                    }
                    break;
                case "role":
                    if (!string.IsNullOrEmpty(notification.TargetRole))
                    {
                        targetUsers = (await _userManager.GetUsersInRoleAsync(notification.TargetRole)).ToList();
                    }
                    break;
                case "event_participants":
                    if (notification.TargetEventId.HasValue)
                    {
                        targetUsers = await _context.Registrations
                            .Include(r => r.Student)
                            .Where(r => r.EventId == notification.TargetEventId.Value)
                            .Select(r => r.Student)
                            .ToListAsync();
                    }
                    break;
            }

            // Create individual notifications for each target user
            foreach (var user in targetUsers)
            {
                var userNotification = new UserNotification
                {
                    Title = notification.Title,
                    Message = notification.Message,
                    Type = notification.Type,
                    TargetType = "specific_user",
                    TargetUserId = user.Id,
                    Priority = notification.Priority,
                    ActionUrl = notification.ActionUrl,
                    ActionText = notification.ActionText,
                    IconClass = notification.IconClass,
                    ExpiresAt = notification.ExpiresAt,
                    CreatedBy = notification.CreatedBy,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true,
                    IsSystemGenerated = notification.IsSystemGenerated
                };

                _context.UserNotifications.Add(userNotification);
            }

            await _context.SaveChangesAsync();

            // Send email notifications to target users
            await SendEmailNotificationsToUsers(targetUsers, notification.Title, notification.Message, notification.Type, notification.ActionUrl, notification.ActionText);
        }

        private async Task SendRealTimeNotification(UserNotification notification)
        {
            try
            {
                var notificationData = new
                {
                    id = notification.NotificationId,
                    title = notification.Title,
                    message = notification.Message,
                    type = notification.Type,
                    priority = notification.Priority,
                    actionUrl = notification.ActionUrl,
                    actionText = notification.ActionText,
                    iconClass = notification.IconClass,
                    createdAt = notification.CreatedAt.ToString("MMM dd, yyyy 'at' hh:mm"),
                    isRead = notification.IsRead
                };

                // Send to specific groups based on target type
                switch (notification.TargetType)
                {
                    case "all":
                        await _hubContext.Clients.All.SendAsync("ReceiveNotification", notificationData);
                        break;
                    case "specific_user":
                        if (notification.TargetUserId.HasValue)
                        {
                            await _hubContext.Clients.Group($"user_{notification.TargetUserId}").SendAsync("ReceiveNotification", notificationData);
                        }
                        break;
                    case "role":
                        if (!string.IsNullOrEmpty(notification.TargetRole))
                        {
                            await _hubContext.Clients.Group($"role_{notification.TargetRole}").SendAsync("ReceiveNotification", notificationData);
                        }
                        break;
                    case "event_participants":
                        if (notification.TargetEventId.HasValue)
                        {
                            await _hubContext.Clients.Group($"event_{notification.TargetEventId}").SendAsync("ReceiveNotification", notificationData);
                        }
                        break;
                }

                // Also send a general notification count update
                await _hubContext.Clients.All.SendAsync("UpdateNotificationCount");
            }
            catch (Exception ex)
            {
                // Log error but don't throw - real-time notifications are not critical
                Console.WriteLine($"Error sending real-time notification: {ex.Message}");
            }
        }

        private static string GetIconClassForType(string type)
        {
            return type switch
            {
                "info" => "fas fa-info-circle",
                "success" => "fas fa-check-circle",
                "warning" => "fas fa-exclamation-triangle",
                "error" => "fas fa-exclamation-circle",
                "event" => "fas fa-calendar",
                "system" => "fas fa-cog",
                _ => "fas fa-bell"
            };
        }

        private async Task SendEmailNotificationToAllUsers(string title, string message, string type, string? actionUrl = null, string? actionText = null)
        {
            try
            {
                var allUsers = await _context.Users
                    .Where(u => u.IsActive && !string.IsNullOrEmpty(u.Email))
                    .Select(u => u.Email!)
                    .ToListAsync();

                if (allUsers.Any())
                {
                    await _emailService.SendBulkNotificationEmailAsync(allUsers, title, message, type, actionUrl, actionText);
                }
            }
            catch (Exception ex)
            {
                // Log error but don't throw to prevent notification failure
                Console.WriteLine($"Error sending email notifications: {ex.Message}");
            }
        }

        private async Task SendEmailNotificationsToUsers(List<User> users, string title, string message, string type, string? actionUrl = null, string? actionText = null)
        {
            try
            {
                var emailAddresses = users
                    .Where(u => u.IsActive && !string.IsNullOrEmpty(u.Email))
                    .Select(u => u.Email!)
                    .ToList();

                if (emailAddresses.Any())
                {
                    await _emailService.SendBulkNotificationEmailAsync(emailAddresses, title, message, type, actionUrl, actionText);
                }
            }
            catch (Exception ex)
            {
                // Log error but don't throw to prevent notification failure
                Console.WriteLine($"Error sending email notifications: {ex.Message}");
            }
        }
    }
}
