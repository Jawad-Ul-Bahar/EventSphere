-- Add Fee column to Certificate table
-- This script adds the new Fee column to track certificate fee status

USE [EventSphere_Database]
GO

-- Add Fee column to Certificates table
ALTER TABLE [dbo].[Certificates]
ADD [Fee] NVARCHAR(20) NOT NULL DEFAULT 'Unpaid'
GO

-- Update existing records to set Fee based on FeePaid status
UPDATE [dbo].[Certificates]
SET [Fee] = CASE 
    WHEN [FeePaid] = 1 THEN 'Paid'
    ELSE 'Unpaid'
END
GO

-- Add check constraint to ensure only valid values
ALTER TABLE [dbo].[Certificates]
ADD CONSTRAINT [CK_Certificates_Fee] 
CHECK ([Fee] IN ('Paid', 'Unpaid'))
GO

PRINT 'Certificate Fee column added successfully!'
PRINT 'Existing records updated based on FeePaid status.'
PRINT 'Check constraint added to ensure valid Fee values.'
