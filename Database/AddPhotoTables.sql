-- Add Photo and PhotoBookmark tables to EventSphere database
-- Run this script to add the photo gallery functionality

-- Create Photos table
CREATE TABLE [dbo].[Photos] (
    [PhotoId] int IDENTITY(1,1) NOT NULL,
    [Title] nvarchar(255) NOT NULL,
    [Description] nvarchar(500) NULL,
    [ImagePath] nvarchar(500) NOT NULL,
    [FileName] nvarchar(100) NOT NULL,
    [FileSize] bigint NOT NULL,
    [ContentType] nvarchar(50) NOT NULL,
    [EventId] int NOT NULL,
    [UploadedBy] int NOT NULL,
    [UploadedAt] datetime2 NOT NULL,
    [IsApproved] bit NOT NULL DEFAULT 0,
    [IsRejected] bit NOT NULL DEFAULT 0,
    [ApprovedAt] datetime2 NULL,
    [RejectedAt] datetime2 NULL,
    [ApprovedBy] int NULL,
    [RejectedBy] int NULL,
    [RejectionReason] nvarchar(500) NULL,
    [IsActive] bit NOT NULL DEFAULT 1,
    [ViewCount] int NOT NULL DEFAULT 0,
    [BookmarkCount] int NOT NULL DEFAULT 0,
    CONSTRAINT [PK_Photos] PRIMARY KEY ([PhotoId])
);

-- Create PhotoBookmarks table
CREATE TABLE [dbo].[PhotoBookmarks] (
    [BookmarkId] int IDENTITY(1,1) NOT NULL,
    [PhotoId] int NOT NULL,
    [UserId] int NOT NULL,
    [BookmarkedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_PhotoBookmarks] PRIMARY KEY ([BookmarkId])
);

-- Add foreign key constraints for Photos table
ALTER TABLE [dbo].[Photos] 
ADD CONSTRAINT [FK_Photos_Events_EventId] 
FOREIGN KEY ([EventId]) REFERENCES [dbo].[Events] ([EventId]) ON DELETE CASCADE;

ALTER TABLE [dbo].[Photos] 
ADD CONSTRAINT [FK_Photos_AspNetUsers_UploadedBy] 
FOREIGN KEY ([UploadedBy]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE NO ACTION;

ALTER TABLE [dbo].[Photos] 
ADD CONSTRAINT [FK_Photos_AspNetUsers_ApprovedBy] 
FOREIGN KEY ([ApprovedBy]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE NO ACTION;

ALTER TABLE [dbo].[Photos] 
ADD CONSTRAINT [FK_Photos_AspNetUsers_RejectedBy] 
FOREIGN KEY ([RejectedBy]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE NO ACTION;

-- Add foreign key constraints for PhotoBookmarks table
ALTER TABLE [dbo].[PhotoBookmarks] 
ADD CONSTRAINT [FK_PhotoBookmarks_Photos_PhotoId] 
FOREIGN KEY ([PhotoId]) REFERENCES [dbo].[Photos] ([PhotoId]) ON DELETE CASCADE;

ALTER TABLE [dbo].[PhotoBookmarks] 
ADD CONSTRAINT [FK_PhotoBookmarks_AspNetUsers_UserId] 
FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE;

-- Create indexes for better performance
CREATE INDEX [IX_Photos_EventId] ON [dbo].[Photos] ([EventId]);
CREATE INDEX [IX_Photos_IsApproved] ON [dbo].[Photos] ([IsApproved]);
CREATE INDEX [IX_Photos_UploadedAt] ON [dbo].[Photos] ([UploadedAt]);
CREATE INDEX [IX_Photos_UploadedBy] ON [dbo].[Photos] ([UploadedBy]);

-- Create unique index for PhotoBookmarks to prevent duplicate bookmarks
CREATE UNIQUE INDEX [IX_PhotoBookmarks_PhotoId_UserId] ON [dbo].[PhotoBookmarks] ([PhotoId], [UserId]);

-- Add navigation properties to existing tables
-- Add Photos navigation property to Events table (this is handled by Entity Framework)
-- Add UploadedPhotos and PhotoBookmarks navigation properties to AspNetUsers table (this is handled by Entity Framework)

PRINT 'Photo gallery tables created successfully!';
PRINT 'Photos table: Stores photo information with approval workflow';
PRINT 'PhotoBookmarks table: Stores user bookmarks for photos';
PRINT 'All foreign key constraints and indexes have been created.';
