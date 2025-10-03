using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using collage.Models;

namespace collage.Data
{
    public class ApplicationDbContext : IdentityDbContext<User, Role, int>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Event> Events { get; set; }
        public DbSet<Registration> Registrations { get; set; }
        public DbSet<Attendance> Attendances { get; set; }
        public DbSet<Feedback> Feedbacks { get; set; }
        public DbSet<Certificate> Certificates { get; set; }
        public DbSet<MediaGallery> MediaGallery { get; set; }
        public DbSet<EventSeating> EventSeating { get; set; }
        public DbSet<EventWaitlist> EventWaitlist { get; set; }
        public DbSet<CalendarSync> CalendarSync { get; set; }
        public DbSet<EventShareLog> EventShareLog { get; set; }

        public DbSet<Announcement> Announcements { get; set; }

        public DbSet<ContentModeration> ContentModerations { get; set; }

        public DbSet<SystemAnalytics> SystemAnalytics { get; set; }

        public DbSet<UserActivity> UserActivities { get; set; }

        public DbSet<UserNotification> UserNotifications { get; set; }

        public DbSet<UserNotificationPreferences> UserNotificationPreferences { get; set; }

        public DbSet<AnnouncementRead> AnnouncementReads { get; set; }

        public DbSet<Photo> Photos { get; set; }

        public DbSet<PhotoBookmark> PhotoBookmarks { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Configure relationships
            builder.Entity<Event>()
                .HasOne(e => e.Organizer)
                .WithMany(u => u.OrganizedEvents)
                .HasForeignKey(e => e.OrganizerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Registration>()
                .HasOne(r => r.Event)
                .WithMany(e => e.Registrations)
                .HasForeignKey(r => r.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Registration>()
                .HasOne(r => r.Student)
                .WithMany(u => u.Registrations)
                .HasForeignKey(r => r.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Attendance>()
                .HasOne(a => a.Event)
                .WithMany(e => e.Attendances)
                .HasForeignKey(a => a.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Attendance>()
                .HasOne(a => a.Student)
                .WithMany(u => u.Attendances)
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Feedback>()
                .HasOne(f => f.Event)
                .WithMany(e => e.Feedbacks)
                .HasForeignKey(f => f.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Feedback>()
                .HasOne(f => f.Student)
                .WithMany(u => u.Feedbacks)
                .HasForeignKey(f => f.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Certificate>()
                .HasOne(c => c.Event)
                .WithMany(e => e.Certificates)
                .HasForeignKey(c => c.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Certificate>()
                .HasOne(c => c.Student)
                .WithMany(u => u.Certificates)
                .HasForeignKey(c => c.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<MediaGallery>()
                .HasOne(m => m.Event)
                .WithMany(e => e.MediaGallery)
                .HasForeignKey(m => m.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<MediaGallery>()
                .HasOne(m => m.Uploader)
                .WithMany(u => u.MediaUploads)
                .HasForeignKey(m => m.UploadedBy)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<EventSeating>()
                .HasOne(es => es.Event)
                .WithOne(e => e.EventSeating)
                .HasForeignKey<EventSeating>(es => es.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<EventWaitlist>()
                .HasOne(w => w.Event)
                .WithMany(e => e.Waitlist)
                .HasForeignKey(w => w.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<EventWaitlist>()
                .HasOne(w => w.User)
                .WithMany()
                .HasForeignKey(w => w.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<CalendarSync>()
                .HasOne(cs => cs.Event)
                .WithMany()
                .HasForeignKey(cs => cs.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<CalendarSync>()
                .HasOne(cs => cs.User)
                .WithMany()
                .HasForeignKey(cs => cs.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<EventShareLog>()
                .HasOne(es => es.Event)
                .WithMany()
                .HasForeignKey(es => es.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<EventShareLog>()
                .HasOne(es => es.User)
                .WithMany()
                .HasForeignKey(es => es.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure indexes
            builder.Entity<Event>()
                .HasIndex(e => e.Date);

            builder.Entity<Event>()
                .HasIndex(e => e.Category);

            builder.Entity<Event>()
                .HasIndex(e => e.IsApproved);

            builder.Entity<Registration>()
                .HasIndex(r => new { r.EventId, r.StudentId })
                .IsUnique();

            builder.Entity<Attendance>()
                .HasIndex(a => new { a.EventId, a.StudentId })
                .IsUnique();

            builder.Entity<Feedback>()
                .HasIndex(f => new { f.EventId, f.StudentId })
                .IsUnique();

            builder.Entity<EventWaitlist>()
                .HasIndex(w => new { w.EventId, w.UserId })
                .IsUnique();

            builder.Entity<AnnouncementRead>()
                .HasOne(ar => ar.Announcement)
                .WithMany()
                .HasForeignKey(ar => ar.AnnouncementId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<AnnouncementRead>()
                .HasOne(ar => ar.User)
                .WithMany()
                .HasForeignKey(ar => ar.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<AnnouncementRead>()
                .HasIndex(ar => new { ar.AnnouncementId, ar.UserId })
                .IsUnique();

            // Photo relationships
            builder.Entity<Photo>()
                .HasOne(p => p.Event)
                .WithMany(e => e.Photos)
                .HasForeignKey(p => p.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Photo>()
                .HasOne(p => p.Uploader)
                .WithMany(u => u.UploadedPhotos)
                .HasForeignKey(p => p.UploadedBy)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Photo>()
                .HasOne(p => p.Approver)
                .WithMany()
                .HasForeignKey(p => p.ApprovedBy)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Photo>()
                .HasOne(p => p.Rejector)
                .WithMany()
                .HasForeignKey(p => p.RejectedBy)
                .OnDelete(DeleteBehavior.Restrict);

            // PhotoBookmark relationships
            builder.Entity<PhotoBookmark>()
                .HasOne(pb => pb.Photo)
                .WithMany(p => p.Bookmarks)
                .HasForeignKey(pb => pb.PhotoId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<PhotoBookmark>()
                .HasOne(pb => pb.User)
                .WithMany(u => u.PhotoBookmarks)
                .HasForeignKey(pb => pb.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Photo indexes
            builder.Entity<Photo>()
                .HasIndex(p => p.EventId);

            builder.Entity<Photo>()
                .HasIndex(p => p.IsApproved);

            builder.Entity<Photo>()
                .HasIndex(p => p.UploadedAt);

            // PhotoBookmark unique index
            builder.Entity<PhotoBookmark>()
                .HasIndex(pb => new { pb.PhotoId, pb.UserId })
                .IsUnique();
        }
    }
}
