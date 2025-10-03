-- Add missing columns to AspNetUsers table
USE [EventSphere_Database]
GO

-- Add IsActive column
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUsers]') AND name = 'IsActive')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] ADD [IsActive] bit NOT NULL DEFAULT(1)
    PRINT 'Added IsActive column'
END
ELSE
    PRINT 'IsActive column already exists'
GO

-- Add LastLoginAt column
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUsers]') AND name = 'LastLoginAt')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] ADD [LastLoginAt] datetime2 NULL
    PRINT 'Added LastLoginAt column'
END
ELSE
    PRINT 'LastLoginAt column already exists'
GO

-- Add LastRoleUpdateAt column
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUsers]') AND name = 'LastRoleUpdateAt')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] ADD [LastRoleUpdateAt] datetime2 NULL
    PRINT 'Added LastRoleUpdateAt column'
END
ELSE
    PRINT 'LastRoleUpdateAt column already exists'
GO

-- Add LastRoleUpdatedBy column
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[AspNetUsers]') AND name = 'LastRoleUpdatedBy')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] ADD [LastRoleUpdatedBy] nvarchar(256) NULL
    PRINT 'Added LastRoleUpdatedBy column'
END
ELSE
    PRINT 'LastRoleUpdatedBy column already exists'
GO

-- Add ImageUrl column to Events table
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Events]') AND name = 'ImageUrl')
BEGIN
    ALTER TABLE [dbo].[Events] ADD [ImageUrl] nvarchar(255) NULL
    PRINT 'Added ImageUrl column to Events table'
END
ELSE
    PRINT 'ImageUrl column already exists in Events table'
GO

PRINT 'All missing columns have been added successfully!'
GO
