-- Add moderation fields to Feedback table
-- Run this script to add the missing columns for feedback moderation

USE [EventSphere_Database]
GO

-- Check if columns don't exist before adding them
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Feedbacks]') AND name = 'IsApproved')
BEGIN
    ALTER TABLE [dbo].[Feedbacks] ADD [IsApproved] bit NOT NULL DEFAULT(1)
    PRINT 'Added IsApproved column to Feedbacks table'
END
ELSE
BEGIN
    PRINT 'IsApproved column already exists in Feedbacks table'
END
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Feedbacks]') AND name = 'IsModerated')
BEGIN
    ALTER TABLE [dbo].[Feedbacks] ADD [IsModerated] bit NOT NULL DEFAULT(0)
    PRINT 'Added IsModerated column to Feedbacks table'
END
ELSE
BEGIN
    PRINT 'IsModerated column already exists in Feedbacks table'
END
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Feedbacks]') AND name = 'ModeratorNotes')
BEGIN
    ALTER TABLE [dbo].[Feedbacks] ADD [ModeratorNotes] nvarchar(max) NULL
    PRINT 'Added ModeratorNotes column to Feedbacks table'
END
ELSE
BEGIN
    PRINT 'ModeratorNotes column already exists in Feedbacks table'
END
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Feedbacks]') AND name = 'ModeratedAt')
BEGIN
    ALTER TABLE [dbo].[Feedbacks] ADD [ModeratedAt] datetime2 NULL
    PRINT 'Added ModeratedAt column to Feedbacks table'
END
ELSE
BEGIN
    PRINT 'ModeratedAt column already exists in Feedbacks table'
END
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Feedbacks]') AND name = 'ModeratedBy')
BEGIN
    ALTER TABLE [dbo].[Feedbacks] ADD [ModeratedBy] nvarchar(max) NULL
    PRINT 'Added ModeratedBy column to Feedbacks table'
END
ELSE
BEGIN
    PRINT 'ModeratedBy column already exists in Feedbacks table'
END
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Feedbacks]') AND name = 'IsAnonymous')
BEGIN
    ALTER TABLE [dbo].[Feedbacks] ADD [IsAnonymous] bit NOT NULL DEFAULT(0)
    PRINT 'Added IsAnonymous column to Feedbacks table'
END
ELSE
BEGIN
    PRINT 'IsAnonymous column already exists in Feedbacks table'
END
GO

-- Update existing feedback records to have default values
UPDATE [dbo].[Feedbacks] 
SET [IsApproved] = 1, 
    [IsModerated] = 0, 
    [IsAnonymous] = 0
WHERE [IsApproved] IS NULL OR [IsModerated] IS NULL OR [IsAnonymous] IS NULL
GO

PRINT 'Feedback moderation columns added successfully!'
PRINT 'All existing feedback records have been updated with default values.'
