using Microsoft.EntityFrameworkCore;
using collage.Data;
using Microsoft.AspNetCore.Identity;
using collage.Models;
using collage.Services;
using collage.Hubs;

namespace collage
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            // Add Entity Framework. SQLite is the zero-setup default for local runs;
            // set DatabaseProvider=SqlServer plus a connection string to use SQL Server.
            var databaseProvider = builder.Configuration["DatabaseProvider"] ?? "Sqlite";
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                ?? "Data Source=eventsphere.db";
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
            {
                if (string.Equals(databaseProvider, "SqlServer", StringComparison.OrdinalIgnoreCase))
                    options.UseSqlServer(connectionString);
                else
                    options.UseSqlite(connectionString);
            });

            // Add Identity services
            builder.Services.AddIdentity<User, Role>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequiredLength = 6;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = false;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            // Add session support
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });

            // Add Newtonsoft JSON support
            builder.Services.AddControllersWithViews()
                .AddNewtonsoftJson(options =>
                {
                    options.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore;
                });

            // Add QR Code service
            builder.Services.AddScoped<IQRCodeService, QRCodeService>();

            // Add Notification service
            builder.Services.AddScoped<INotificationService, NotificationService>();

            // Add Email service
            builder.Services.AddScoped<IEmailService, EmailService>();
            builder.Services.AddScoped<EventAssistantService>();

            // Add SignalR for real-time notifications
            builder.Services.AddSignalR();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
            }
            else
            {
                app.UseDeveloperExceptionPage();
            }
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseSession();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            // Map SignalR hubs
            app.MapHub<NotificationHub>("/notificationHub");

            // Seed database
            using (var scope = app.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
                 var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
                
                // Ensure database is created
                context.Database.EnsureCreated();

                // Seed demo roles, accounts and events in Development only,
                // so a production database never gets known demo passwords.
                if (app.Environment.IsDevelopment())
                {
                    SeedData.Initialize(context, userManager, roleManager).Wait();
                }
            }

            app.Run();
        }
    }
}
