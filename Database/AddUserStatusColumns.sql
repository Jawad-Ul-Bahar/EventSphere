-- Add new columns to AspNetUsers table for user status and role tracking
USE [EventSphere_Database]
GO

-- Add IsActive column
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUsers]') AND name = 'IsActive')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] ADD [IsActive] bit NOT NULL DEFAULT(1)
END
GO

-- Add LastLoginAt column
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUsers]') AND name = 'LastLoginAt')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] ADD [LastLoginAt] datetime2 NULL
END
GO

-- Add LastRoleUpdateAt column
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUsers]') AND name = 'LastRoleUpdateAt')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] ADD [LastRoleUpdateAt] datetime2 NULL
END
GO

-- Add LastRoleUpdatedBy column
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUsers]') AND name = 'LastRoleUpdatedBy')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] ADD [LastRoleUpdatedBy] nvarchar(256) NULL
END
GO

-- Add Mobile column if it doesn't exist
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUsers]') AND name = 'Mobile')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] ADD [Mobile] nvarchar(20) NULL
END
GO

-- Add EnrollmentNo column if it doesn't exist
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUsers]') AND name = 'EnrollmentNo')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] ADD [EnrollmentNo] nvarchar(50) NULL
END
GO

-- Add CreatedAt column if it doesn't exist
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUsers]') AND name = 'CreatedAt')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] ADD [CreatedAt] datetime2 NOT NULL DEFAULT(GETUTCDATE())
END
GO

-- Add TwoFactorSecret column if it doesn't exist
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUsers]') AND name = 'TwoFactorSecret')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] ADD [TwoFactorSecret] nvarchar(256) NULL
END
GO

PRINT 'User status columns added successfully!'
GO
