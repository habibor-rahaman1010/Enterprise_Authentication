-- 004: reliable outbox (retry/backoff, dead-letter, multi-server claiming, generic events). Safe to run more than once.
USE ErpAuthorizationDb;
GO
SET QUOTED_IDENTIFIER ON;
GO
IF COL_LENGTH('dbo.OutboxEvents','LockedUntil') IS NULL
    ALTER TABLE dbo.OutboxEvents ADD LockedUntil DATETIME2 NULL, NextAttemptAt DATETIME2 NULL, FailedAt DATETIME2 NULL, LastError NVARCHAR(1000) NULL;
GO
-- EntityChanged events are not tied to one user.
ALTER TABLE dbo.OutboxEvents ALTER COLUMN UserId UNIQUEIDENTIFIER NULL;
GO
IF EXISTS(SELECT 1 FROM sys.indexes WHERE name='IX_Outbox_Unprocessed' AND object_id=OBJECT_ID('dbo.OutboxEvents'))
    DROP INDEX IX_Outbox_Unprocessed ON dbo.OutboxEvents;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name='IX_Outbox_Pending' AND object_id=OBJECT_ID('dbo.OutboxEvents'))
    CREATE INDEX IX_Outbox_Pending ON dbo.OutboxEvents(Id) INCLUDE(NextAttemptAt,LockedUntil) WHERE ProcessedAt IS NULL AND FailedAt IS NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name='IX_Outbox_Processed' AND object_id=OBJECT_ID('dbo.OutboxEvents'))
    CREATE INDEX IX_Outbox_Processed ON dbo.OutboxEvents(ProcessedAt) WHERE ProcessedAt IS NOT NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name='IX_Outbox_Failed' AND object_id=OBJECT_ID('dbo.OutboxEvents'))
    CREATE INDEX IX_Outbox_Failed ON dbo.OutboxEvents(FailedAt) WHERE FailedAt IS NOT NULL;
GO
-- Dead letters (events that exhausted their retries) can be inspected with:
--   SELECT Id,EventType,UserId,Payload,RetryCount,LastError,FailedAt FROM dbo.OutboxEvents WHERE FailedAt IS NOT NULL ORDER BY Id DESC;
-- and re-queued with:
--   UPDATE dbo.OutboxEvents SET FailedAt=NULL,RetryCount=0,NextAttemptAt=NULL,LastError=NULL WHERE Id=@Id;
