-- EventSphere Database Creation Script
-- This script creates the complete database structure for EventSphere

-- Create Database
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'EventSphereDb')
BEGIN
    CREATE DATABASE EventSphereDb;
END
GO

USE EventSphereDb;
GO

-- Create Tables

-- Users Table (extends ASP.NET Identity)
CREATE TABLE [dbo].[AspNetUsers] (
    [Id] nvarchar(450) NOT NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    [FullName] nvarchar(100) NOT NULL,
    [Mobile] nvarchar(15) NULL,
    [Department] nvarchar(100) NULL,
    [EnrollmentNo] nvarchar(50) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);

-- Roles Table
CREATE TABLE [dbo].[AspNetRoles] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);

-- User Roles Table
CREATE TABLE [dbo].[AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

-- User Claims Table
CREATE TABLE [dbo].[AspNetUserClaims] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

-- User Logins Table
CREATE TABLE [dbo].[AspNetUserLogins] (
    [LoginProvider] nvarchar(128) NOT NULL,
    [ProviderKey] nvarchar(128) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

-- User Tokens Table
CREATE TABLE [dbo].[AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL,
    [LoginProvider] nvarchar(128) NOT NULL,
    [Name] nvarchar(128) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

-- Events Table
CREATE TABLE [dbo].[Events] (
    [EventId] int IDENTITY(1,1) NOT NULL,
    [Title] nvarchar(150) NOT NULL,
    [Description] nvarchar(max) NOT NULL,
    [Category] nvarchar(50) NOT NULL,
    [Date] date NOT NULL,
    [Time] time NOT NULL,
    [Venue] nvarchar(100) NOT NULL,
    [BannerImage] nvarchar(255) NULL,
    [Rulebook] nvarchar(255) NULL,
    [MaxParticipants] int NOT NULL,
    [IsApproved] bit NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [OrganizerId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_Events] PRIMARY KEY ([EventId]),
    CONSTRAINT [FK_Events_AspNetUsers_OrganizerId] FOREIGN KEY ([OrganizerId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
);

-- Registrations Table
CREATE TABLE [dbo].[Registrations] (
    [RegistrationId] int IDENTITY(1,1) NOT NULL,
    [EventId] int NOT NULL,
    [StudentId] nvarchar(450) NOT NULL,
    [RegisteredOn] datetime2 NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [CertificateRequested] bit NOT NULL,
    [CertificateFee] decimal(18,2) NULL,
    [CertificateFeePaid] bit NOT NULL,
    CONSTRAINT [PK_Registrations] PRIMARY KEY ([RegistrationId]),
    CONSTRAINT [FK_Registrations_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]) ON DELETE CASCADE,
    CONSTRAINT [FK_Registrations_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

-- Attendance Table
CREATE TABLE [dbo].[Attendance] (
    [AttendanceId] int IDENTITY(1,1) NOT NULL,
    [EventId] int NOT NULL,
    [StudentId] nvarchar(450) NOT NULL,
    [Attended] bit NOT NULL,
    [MarkedOn] datetime2 NOT NULL,
    [QRCode] nvarchar(255) NULL,
    CONSTRAINT [PK_Attendance] PRIMARY KEY ([AttendanceId]),
    CONSTRAINT [FK_Attendance_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]) ON DELETE CASCADE,
    CONSTRAINT [FK_Attendance_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

-- Feedback Table
CREATE TABLE [dbo].[Feedback] (
    [FeedbackId] int IDENTITY(1,1) NOT NULL,
    [EventId] int NOT NULL,
    [StudentId] nvarchar(450) NOT NULL,
    [Rating] int NOT NULL,
    [Comments] nvarchar(max) NULL,
    [SubmittedOn] datetime2 NOT NULL,
    [VenueRating] int NULL,
    [CoordinationRating] int NULL,
    [TechnicalRating] int NULL,
    [HospitalityRating] int NULL,
    CONSTRAINT [PK_Feedback] PRIMARY KEY ([FeedbackId]),
    CONSTRAINT [FK_Feedback_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]) ON DELETE CASCADE,
    CONSTRAINT [FK_Feedback_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

-- Certificates Table
CREATE TABLE [dbo].[Certificates] (
    [CertificateId] int IDENTITY(1,1) NOT NULL,
    [EventId] int NOT NULL,
    [StudentId] nvarchar(450) NOT NULL,
    [CertificateUrl] nvarchar(255) NOT NULL,
    [IssuedOn] datetime2 NOT NULL,
    [IsDownloaded] bit NOT NULL,
    [DownloadedOn] datetime2 NULL,
    CONSTRAINT [PK_Certificates] PRIMARY KEY ([CertificateId]),
    CONSTRAINT [FK_Certificates_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]) ON DELETE CASCADE,
    CONSTRAINT [FK_Certificates_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

-- Media Gallery Table
CREATE TABLE [dbo].[MediaGallery] (
    [MediaId] int IDENTITY(1,1) NOT NULL,
    [EventId] int NOT NULL,
    [FileType] nvarchar(20) NOT NULL,
    [FileUrl] nvarchar(255) NOT NULL,
    [UploadedBy] nvarchar(450) NOT NULL,
    [Caption] nvarchar(150) NULL,
    [UploadedOn] datetime2 NOT NULL,
    [IsApproved] bit NOT NULL,
    CONSTRAINT [PK_MediaGallery] PRIMARY KEY ([MediaId]),
    CONSTRAINT [FK_MediaGallery_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]) ON DELETE CASCADE,
    CONSTRAINT [FK_MediaGallery_AspNetUsers_UploadedBy] FOREIGN KEY ([UploadedBy]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
);

-- Event Seating Table
CREATE TABLE [dbo].[EventSeating] (
    [EventId] int NOT NULL,
    [TotalSeats] int NOT NULL,
    [SeatsBooked] int NOT NULL,
    [WaitlistEnabled] bit NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_EventSeating] PRIMARY KEY ([EventId]),
    CONSTRAINT [FK_EventSeating_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]) ON DELETE CASCADE
);

-- Event Waitlist Table
CREATE TABLE [dbo].[EventWaitlist] (
    [WaitlistId] int IDENTITY(1,1) NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [EventId] int NOT NULL,
    [WaitlistTime] datetime2 NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    CONSTRAINT [PK_EventWaitlist] PRIMARY KEY ([WaitlistId]),
    CONSTRAINT [FK_EventWaitlist_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_EventWaitlist_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]) ON DELETE CASCADE
);

-- Calendar Sync Table
CREATE TABLE [dbo].[CalendarSync] (
    [SyncId] int IDENTITY(1,1) NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [EventId] int NOT NULL,
    [CalendarType] nvarchar(50) NOT NULL,
    [SyncTimestamp] datetime2 NOT NULL,
    [CalendarUrl] nvarchar(500) NULL,
    CONSTRAINT [PK_CalendarSync] PRIMARY KEY ([SyncId]),
    CONSTRAINT [FK_CalendarSync_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_CalendarSync_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]) ON DELETE CASCADE
);

-- Event Share Log Table
CREATE TABLE [dbo].[EventShareLog] (
    [ShareId] int IDENTITY(1,1) NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [EventId] int NOT NULL,
    [Platform] nvarchar(50) NOT NULL,
    [ShareTimestamp] datetime2 NOT NULL,
    [ShareMessage] nvarchar(max) NULL,
    CONSTRAINT [PK_EventShareLog] PRIMARY KEY ([ShareId]),
    CONSTRAINT [FK_EventShareLog_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_EventShareLog_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]) ON DELETE CASCADE
);

-- Create Indexes for Performance
CREATE INDEX [IX_AspNetUsers_Email] ON [AspNetUsers] ([Email]);
CREATE INDEX [IX_AspNetUsers_NormalizedEmail] ON [AspNetUsers] ([NormalizedEmail]);
CREATE INDEX [IX_AspNetUsers_NormalizedUserName] ON [AspNetUsers] ([NormalizedUserName]);
CREATE INDEX [IX_AspNetUsers_UserName] ON [AspNetUsers] ([UserName]);

CREATE INDEX [IX_AspNetRoles_NormalizedName] ON [AspNetRoles] ([NormalizedName]);

CREATE INDEX [IX_Events_Date] ON [Events] ([Date]);
CREATE INDEX [IX_Events_Category] ON [Events] ([Category]);
CREATE INDEX [IX_Events_IsApproved] ON [Events] ([IsApproved]);

CREATE UNIQUE INDEX [IX_Registrations_EventId_StudentId] ON [Registrations] ([EventId], [StudentId]);
CREATE UNIQUE INDEX [IX_Attendance_EventId_StudentId] ON [Attendance] ([EventId], [StudentId]);
CREATE UNIQUE INDEX [IX_Feedback_EventId_StudentId] ON [Feedback] ([EventId], [StudentId]);
CREATE UNIQUE INDEX [IX_EventWaitlist_EventId_UserId] ON [EventWaitlist] ([EventId], [UserId]);

-- Insert Default Roles
INSERT INTO [AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp])
VALUES 
    (NEWID(), 'Admin', 'ADMIN', NEWID()),
    (NEWID(), 'Organizer', 'ORGANIZER', NEWID()),
    (NEWID(), 'Participant', 'PARTICIPANT', NEWID());

-- Insert Sample Data
-- Note: In a real application, these would be created through the application's registration process
-- This is just for demonstration purposes

-- Sample Admin User (Password: Admin@123)
INSERT INTO [AspNetUsers] ([Id], [UserName], [NormalizedUserName], [Email], [NormalizedEmail], [EmailConfirmed], [PasswordHash], [SecurityStamp], [ConcurrencyStamp], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnabled], [AccessFailedCount], [FullName], [CreatedAt])
VALUES 
    (NEWID(), 'admin@eventsphere.com', 'ADMIN@EVENTSPHERE.COM', 'admin@eventsphere.com', 'ADMIN@EVENTSPHERE.COM', 1, 'AQAAAAEAACcQAAAAEExampleHash', 'ExampleSecurityStamp', 'ExampleConcurrencyStamp', 0, 0, 1, 0, 'System Administrator', GETUTCDATE());

-- Sample Organizer User (Password: Organizer@123)
INSERT INTO [AspNetUsers] ([Id], [UserName], [NormalizedUserName], [Email], [NormalizedEmail], [EmailConfirmed], [PasswordHash], [SecurityStamp], [ConcurrencyStamp], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnabled], [AccessFailedCount], [FullName], [Department], [CreatedAt])
VALUES 
    (NEWID(), 'organizer@eventsphere.com', 'ORGANIZER@EVENTSPHERE.COM', 'organizer@eventsphere.com', 'ORGANIZER@EVENTSPHERE.COM', 1, 'AQAAAAEAACcQAAAAEExampleHash2', 'ExampleSecurityStamp2', 'ExampleConcurrencyStamp2', 0, 0, 1, 0, 'Event Organizer', 'Computer Science', GETUTCDATE());

-- Sample Participant User (Password: Student@123)
INSERT INTO [AspNetUsers] ([Id], [UserName], [NormalizedUserName], [Email], [NormalizedEmail], [EmailConfirmed], [PasswordHash], [SecurityStamp], [ConcurrencyStamp], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnabled], [AccessFailedCount], [FullName], [Department], [EnrollmentNo], [Mobile], [CreatedAt])
VALUES 
    (NEWID(), 'student@eventsphere.com', 'STUDENT@EVENTSPHERE.COM', 'student@eventsphere.com', 'STUDENT@EVENTSPHERE.COM', 1, 'AQAAAAEAACcQAAAAEExampleHash3', 'ExampleSecurityStamp3', 'ExampleConcurrencyStamp3', 0, 0, 1, 0, 'John Doe', 'Computer Science', 'CS2024001', '1234567890', GETUTCDATE());

-- Assign Roles to Users
-- Note: In a real application, these would be assigned through the application
-- This is just for demonstration purposes

-- Get the actual IDs from the inserted users and roles
DECLARE @AdminUserId NVARCHAR(450) = (SELECT TOP 1 [Id] FROM [AspNetUsers] WHERE [Email] = 'admin@eventsphere.com');
DECLARE @OrganizerUserId NVARCHAR(450) = (SELECT TOP 1 [Id] FROM [AspNetUsers] WHERE [Email] = 'organizer@eventsphere.com');
DECLARE @ParticipantUserId NVARCHAR(450) = (SELECT TOP 1 [Id] FROM [AspNetUsers] WHERE [Email] = 'student@eventsphere.com');

DECLARE @AdminRoleId NVARCHAR(450) = (SELECT TOP 1 [Id] FROM [AspNetRoles] WHERE [Name] = 'Admin');
DECLARE @OrganizerRoleId NVARCHAR(450) = (SELECT TOP 1 [Id] FROM [AspNetRoles] WHERE [Name] = 'Organizer');
DECLARE @ParticipantRoleId NVARCHAR(450) = (SELECT TOP 1 [Id] FROM [AspNetRoles] WHERE [Name] = 'Participant');

-- Assign roles
INSERT INTO [AspNetUserRoles] ([UserId], [RoleId])
VALUES 
    (@AdminUserId, @AdminRoleId),
    (@OrganizerUserId, @OrganizerRoleId),
    (@ParticipantUserId, @ParticipantRoleId);

PRINT 'EventSphere database created successfully!';
PRINT 'Default users created:';
PRINT 'Admin: admin@eventsphere.com / Admin@123';
PRINT 'Organizer: organizer@eventsphere.com / Organizer@123';
PRINT 'Participant: student@eventsphere.com / Student@123';
