using Microsoft.AspNetCore.Identity;
using collage.Models;

namespace collage.Data
{
    public static class SeedData
    {
        public static async Task Initialize(ApplicationDbContext context, UserManager<User> userManager, RoleManager<Role> roleManager)
        {
            // Create roles if they don't exist
            string[] roles = { "Admin", "Organizer", "Participant" };
            
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new Role { Name = role });
                }
            }

            // Create admin user if it doesn't exist
            var adminEmail = "admin@eventsphere.com";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            
            if (adminUser == null)
            {
                adminUser = new User
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "System Administrator",
                    Department = "IT",
                    Mobile = "03001234567",
                    EnrollmentNo = "ADMIN001",
                    EmailConfirmed = true,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(adminUser, "Admin@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            // Create sample organizer
            var organizerEmail = "organizer@eventsphere.com";
            var organizerUser = await userManager.FindByEmailAsync(organizerEmail);
            
            if (organizerUser == null)
            {
                organizerUser = new User
                {
                    UserName = organizerEmail,
                    Email = organizerEmail,
                    FullName = "Event Organizer",
                    Department = "Computer Science",
                    Mobile = "03001234568",
                    EnrollmentNo = "ORG001",
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(organizerUser, "Organizer@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(organizerUser, "Organizer");
                }
            }

            // Create sample participant
            var participantEmail = "student@eventsphere.com";
            var participantUser = await userManager.FindByEmailAsync(participantEmail);
            
            if (participantUser == null)
            {
                participantUser = new User
                {
                    UserName = participantEmail,
                    Email = participantEmail,
                    FullName = "John Doe",
                    Department = "Computer Science",
                    EnrollmentNo = "CS2024001",
                    Mobile = "03001234569",
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(participantUser, "Student@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(participantUser, "Participant");
                }
            }

            // Create sample events if they don't exist
            if (!context.Events.Any())
            {
                var events = new List<Event>
                {
                    new Event
                    {
                        Title = "TechFest",
                        Description = "Annual technical festival featuring coding competitions, hackathons, and tech talks.",
                        Category = "Technical",
                        Date = DateTime.Now.AddDays(30),
                        Time = new TimeSpan(9, 0, 0),
                        Venue = "Main Auditorium",
                        OrganizerId = organizerUser.Id,
                        MaxParticipants = 200,
                        IsApproved = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Event
                    {
                        Title = "Cultural Night",
                        Description = "A night of music, dance, and cultural performances by students.",
                        Category = "Cultural",
                        Date = DateTime.Now.AddDays(45),
                        Time = new TimeSpan(18, 0, 0),
                        Venue = "Open Air Theater",
                        OrganizerId = organizerUser.Id,
                        MaxParticipants = 500,
                        IsApproved = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Event
                    {
                        Title = "AI Workshop",
                        Description = "Hands-on workshop on Artificial Intelligence and Machine Learning.",
                        Category = "Workshop",
                        Date = DateTime.Now.AddDays(15),
                        Time = new TimeSpan(10, 0, 0),
                        Venue = "Computer Lab 1",
                        OrganizerId = organizerUser.Id,
                        MaxParticipants = 50,
                        IsFree = false,
                        RegistrationFee = 500,
                        IsApproved = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Event
                    {
                        Title = "Career Fair and Internship Expo",
                        Description = "Meet employers, explore internships and get your CV reviewed by industry mentors.",
                        Category = "Career",
                        Date = DateTime.Now.AddDays(21),
                        Time = new TimeSpan(10, 0, 0),
                        Venue = "Main Hall",
                        OrganizerId = organizerUser.Id,
                        MaxParticipants = 300,
                        IsApproved = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Event
                    {
                        Title = "Inter-Department Sports Day",
                        Description = "Cricket, futsal, table tennis and athletics between departments. Register your team early.",
                        Category = "Sports",
                        Date = DateTime.Now.AddDays(38),
                        Time = new TimeSpan(8, 30, 0),
                        Venue = "College Ground",
                        OrganizerId = organizerUser.Id,
                        MaxParticipants = 400,
                        IsApproved = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Event
                    {
                        Title = "Python and AI Automation Bootcamp",
                        Description = "A practical bootcamp on Python scripting, workflow automation and building small AI assistants.",
                        Category = "Workshop",
                        Date = DateTime.Now.AddDays(9),
                        Time = new TimeSpan(11, 0, 0),
                        Venue = "Computer Lab 2",
                        OrganizerId = organizerUser.Id,
                        MaxParticipants = 60,
                        IsFree = false,
                        RegistrationFee = 1000,
                        IsApproved = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    }
                };

                context.Events.AddRange(events);
                await context.SaveChangesAsync();

                // Create event seating for each event
                foreach (var evt in events)
                {
                    context.EventSeating.Add(new EventSeating
                    {
                        EventId = evt.EventId,
                        TotalSeats = evt.MaxParticipants,
                        SeatsBooked = 0,
                        WaitlistEnabled = true,
                        UpdatedAt = DateTime.UtcNow
                    });
                }

                await context.SaveChangesAsync();
            }

            // Create sample announcements if they don't exist
            if (!context.Announcements.Any())
            {
                var announcements = new List<Announcement>
                {
                    new Announcement
                    {
                        Title = "Welcome to EventSphere!",
                        Message = "Welcome to our event management system. Explore upcoming events and register to participate.",
                        Priority = 1,
                        TargetAudience = "All",
                        IsActive = true,
                        CreatedBy = adminUser.Id,
                        CreatedAt = DateTime.UtcNow.AddDays(-5),
                        ExpiresAt = DateTime.UtcNow.AddDays(30),
                        ActionUrl = "/Events",
                        ActionText = "View Events"
                    },
                    new Announcement
                    {
                        Title = "System Maintenance Notice",
                        Message = "The system will be under maintenance on Sunday from 2 AM to 4 AM. Please plan accordingly.",
                        Priority = 2,
                        TargetAudience = "All",
                        IsActive = true,
                        CreatedBy = adminUser.Id,
                        CreatedAt = DateTime.UtcNow.AddDays(-2),
                        ExpiresAt = DateTime.UtcNow.AddDays(7),
                        ActionUrl = "/Home/Contact",
                        ActionText = "Contact Support"
                    },
                    new Announcement
                    {
                        Title = "New Feature: QR Code Attendance",
                        Message = "We've added QR code-based attendance tracking for events. Organizers can now generate QR codes for easy check-ins.",
                        Priority = 1,
                        TargetAudience = "Organizers",
                        IsActive = true,
                        CreatedBy = adminUser.Id,
                        CreatedAt = DateTime.UtcNow.AddDays(-1),
                        ExpiresAt = DateTime.UtcNow.AddDays(14),
                        ActionUrl = "/QRCode/Generate",
                        ActionText = "Generate QR Code"
                    }
                };

                context.Announcements.AddRange(announcements);
                await context.SaveChangesAsync();
            }

            // Create sample notifications if they don't exist
            if (!context.UserNotifications.Any())
            {
                var notifications = new List<UserNotification>
                {
                    new UserNotification
                    {
                        Title = "Welcome to EventSphere!",
                        Message = "Your account has been created successfully. You can now participate in events.",
                        Type = "info",
                        TargetType = "all",
                        Priority = 1,
                        ActionUrl = "/Events",
                        ActionText = "Browse Events",
                        IconClass = "fas fa-bell",
                        CreatedBy = null, // System notification
                        CreatedAt = DateTime.UtcNow.AddDays(-3),
                        IsActive = true,
                        IsSystemGenerated = true,
                        ExpiresAt = DateTime.UtcNow.AddDays(30)
                    },
                    new UserNotification
                    {
                        Title = "New Event Available",
                        Message = "TechFest is now open for registration. Don't miss out on this exciting technical festival!",
                        Type = "event",
                        TargetType = "all",
                        Priority = 2,
                        ActionUrl = "/Events/Details/1",
                        ActionText = "View Event",
                        IconClass = "fas fa-calendar",
                        CreatedBy = null, // System notification
                        CreatedAt = DateTime.UtcNow.AddDays(-1),
                        IsActive = true,
                        IsSystemGenerated = true,
                        ExpiresAt = DateTime.UtcNow.AddDays(15)
                    }
                };

                context.UserNotifications.AddRange(notifications);
                await context.SaveChangesAsync();
            }
        }
    }
}
