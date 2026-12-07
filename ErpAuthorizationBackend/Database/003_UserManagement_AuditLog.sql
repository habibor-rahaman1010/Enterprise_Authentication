-- 003: user management + audit log permissions. Safe to run more than once.
USE ErpAuthorizationDb;
GO
DECLARE @AuthResource UNIQUEIDENTIFIER='aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2';
DECLARE @AdminRole UNIQUEIDENTIFIER='aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3';

IF NOT EXISTS(SELECT 1 FROM dbo.Actions WHERE ActionCode='Delete') INSERT dbo.Actions(Id,ActionCode,ActionName) VALUES(NEWID(),'Delete','Delete');
IF NOT EXISTS(SELECT 1 FROM dbo.Actions WHERE ActionCode='ResetPassword') INSERT dbo.Actions(Id,ActionCode,ActionName) VALUES(NEWID(),'ResetPassword','Reset Password');

DECLARE @P TABLE(PermissionKey NVARCHAR(250),ActionCode NVARCHAR(100));
INSERT @P VALUES
('Authorization.User.Create','Create'),('Authorization.User.Update','Update'),('Authorization.User.Delete','Delete'),
('Authorization.User.ResetPassword','ResetPassword'),('Authorization.AuditLog.List','List');

INSERT dbo.Permissions(Id,ResourceId,ActionId,PermissionKey)
SELECT NEWID(),@AuthResource,a.Id,p.PermissionKey FROM @P p JOIN dbo.Actions a ON a.ActionCode=p.ActionCode
WHERE NOT EXISTS(SELECT 1 FROM dbo.Permissions x WHERE x.PermissionKey=p.PermissionKey);

INSERT dbo.RolePermissions(RoleId,PermissionId,DataScope)
SELECT @AdminRole,p.Id,'All' FROM dbo.Permissions p
WHERE p.PermissionKey LIKE 'Authorization.%' AND NOT EXISTS(SELECT 1 FROM dbo.RolePermissions rp WHERE rp.RoleId=@AdminRole AND rp.PermissionId=p.Id);

-- Make already-signed-in administrators pick up the new permissions immediately.
UPDATE u SET SecurityVersion=SecurityVersion+1 FROM dbo.Users u JOIN dbo.UserAuthorizationAssignments a ON a.UserId=u.Id WHERE a.RoleId=@AdminRole;
INSERT dbo.OutboxEvents(EventType,UserId,Payload)
SELECT 'UserPermissionInvalidation',UserId,'Authorization permissions updated' FROM dbo.UserAuthorizationAssignments WHERE RoleId=@AdminRole;

IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name='IX_AuditLogs_CreatedAt' AND object_id=OBJECT_ID('dbo.AuthorizationAuditLogs'))
    CREATE INDEX IX_AuditLogs_CreatedAt ON dbo.AuthorizationAuditLogs(CreatedAt DESC,Id DESC) INCLUDE(Action,ActorUserId,TargetUserId);
GO
