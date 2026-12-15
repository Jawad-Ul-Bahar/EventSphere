# EventSphere — College Event Management System

**Jawad Ul Bahar | Full-Stack AI Developer | Python • React • AI Automation | SQL & MongoDB**

EventSphere is a full-stack ASP.NET Core MVC application for college events: students discover and register for events, organizers manage events and QR attendance, and administrators moderate users, events, feedback, media and certificates. An **EventSphere Assistant** widget answers visitor questions from live event data (upcoming, free, category and topic search, plus registration guidance) with no paid AI API and no API key.

![EventSphere home](docs/screenshots/01-home.png)

## Demo

- **Video walkthrough:** [docs/eventsphere-demo.mp4](docs/eventsphere-demo.mp4) — slow, feature-by-feature recording of the running app (discovery, assistant, registration, admin).
- Screenshots: [home](docs/screenshots/01-home.png) · [event discovery](docs/screenshots/02-events.png) · [assistant](docs/screenshots/03-assistant.png) · [event details](docs/screenshots/04-event-details.png) · [my events](docs/screenshots/05-my-events.png) · [admin](docs/screenshots/06-admin.png)

## Features

- **Event discovery** — browse approved upcoming events, filter by category, search by keyword, filter by date range; fees in PKR, free events clearly labelled.
- **EventSphere Assistant** — floating chat widget on every page. Ask "What events are coming up?", "Show free events", "AI workshop" or "How do I register?" and it replies with live event cards (date, venue, fee, seats left) that link to the event page. It only reads approved, active events, so answers match the public Events page.
- **Accounts and roles** — ASP.NET Core Identity with Admin, Organizer and Participant roles.
- **Registration** — one-click registration with duplicate protection, capacity tracking, waitlist when an event is full, and cancellation before the event date.
- **Organizer tools** — create/edit events, attendance lists, announcements, gallery and certificate uploads, reports.
- **QR attendance** — per-registration QR codes; organizers scan with the browser camera (jsQR) or enter the code manually.
- **Admin panel** — user and role management, event approval, feedback moderation and analytics, announcements, media approval, certificate approval, reports with CSV export.
- **Notifications and email** — in-app notifications with SignalR, announcement targeting, and optional SMTP email (disabled until you configure it — see below).
- **Media gallery, feedback, certificates** — photo uploads with approval, event feedback with moderation, certificate issuance and download.

## Tech stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core 8.0 MVC (C#), ASP.NET Core Identity, SignalR |
| Data | Entity Framework Core 8.0.0 — SQLite by default, SQL Server supported |
| Frontend | Razor views, Bootstrap 5, Bootstrap Icons, vanilla JavaScript |
| QR | QRCoder 1.4.3 (generation), jsQR (browser camera scanning) |
| Packages | EF Core SqlServer/Sqlite/Tools/Design 8.0.0, Identity EF Core 8.0.0, NewtonsoftJson 8.0.0 |

## How to run

Verified with **.NET SDK 8.0.428** on Linux; the same steps work on Windows with any .NET 8 SDK.

### Windows (easiest)

1. Install the **.NET 8 SDK** from <https://dotnet.microsoft.com/download/dotnet/8.0> (SDK, not just the runtime). Nothing else is required — no SQL Server, no Visual Studio.
2. Download or clone this repository.
3. Double-click **`run.bat`**.
4. Open <http://localhost:5081> in your browser.

The first run downloads NuGet packages (internet required, one time) and creates a local SQLite database `eventsphere.db` with demo roles, accounts and events. Press `Ctrl+C` in the console window to stop.

### Manual (Windows / macOS / Linux)

```bash
dotnet --version          # must show 8.0.x
cd Collage-Events
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5081 dotnet run --project collage.csproj
```

On Windows PowerShell:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ASPNETCORE_URLS = "http://localhost:5081"
dotnet run --project collage.csproj
```

### Demo accounts (Development seed only)

Demo data is seeded **only** when `ASPNETCORE_ENVIRONMENT=Development`, so a production database never receives known demo passwords.

| Role | Email | Password |
|---|---|---|
| Admin | `admin@eventsphere.com` | `Admin@123` |
| Organizer | `organizer@eventsphere.com` | `Organizer@123` |
| Participant | `student@eventsphere.com` | `Student@123` |

To reset the demo data, stop the app, delete `eventsphere.db`, and run it again.

### Optional: SQL Server instead of SQLite

Set two environment variables before running (never commit real credentials to `appsettings.json`):

```bash
DatabaseProvider=SqlServer
ConnectionStrings__DefaultConnection="Server=localhost;Database=EventSphere;Trusted_Connection=True;TrustServerCertificate=True"
```

The schema is created automatically on first run (`EnsureCreated`). SQL scripts under `Database/` are kept for reference from the original SQL Server setup.

### Optional: email (SMTP)

Email is off by default and the app runs fully without it. To enable it, set environment variables (or .NET user-secrets) — do not put real passwords in the repository:

```bash
EmailSettings__SmtpUsername="you@example.com"
EmailSettings__SmtpPassword="your-app-password"
EmailSettings__FromEmail="you@example.com"
```

### Troubleshooting

- **`dotnet` not found** — install the .NET 8 SDK and reopen the terminal/`run.bat`.
- **Port 5081 already in use** — stop the other process, or change `ASPNETCORE_URLS` (and `AppSettings:BaseUrl`) to a free port such as `http://localhost:5090`.
- **Stale demo data / login fails after changes** — delete `eventsphere.db` and run again to re-seed.
- **Camera QR scan does not start** — browsers only allow camera access on `localhost` or HTTPS; use manual code entry otherwise.
- **First run is slow** — NuGet restore downloads packages once; later runs start quickly.

## Project structure

```
Controllers/   MVC controllers (Events, Registration, Admin, Organization, Assistant, QRCode, ...)
Models/        Domain models (Event, Registration, Attendance, Feedback, Certificate, ...)
Data/          ApplicationDbContext and Development seed data
Services/      Email, notifications, QR codes, EventSphere Assistant
Views/         Razor views (public site, dashboard, admin, organizer)
wwwroot/       CSS, JavaScript (including assistant.js), images and uploads
Database/      Reference SQL scripts from the original SQL Server setup
docs/          Demo video and screenshots
run.bat        One-click Windows launcher
```

## Honest notes and limitations

- The Assistant is a deterministic, data-driven helper: it searches live approved events and answers common guidance questions. It is not a general-purpose language model and does not invent events.
- Payments are not integrated: paid events record the fee (PKR) but registration does not collect money online.
- Email requires your own SMTP credentials; without them, notifications stay in-app only.
- Server-side QR image decoding was removed in favour of browser scanning (jsQR), which keeps the app cross-platform (Windows/Linux/macOS) with no Windows-only imaging libraries.
- Build output (`bin/`, `obj/`, `.vs/`, `node_modules/`) is git-ignored and should never be committed.

## Author

**Jawad Ul Bahar | Full-Stack AI Developer | Python • React • AI Automation | SQL & MongoDB**

GitHub: <https://github.com/Jawad-Ul-Bahar>
