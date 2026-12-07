USE ErpAuthorizationDb;
GO
DECLARE @M UNIQUEIDENTIFIER='11111111-1111-1111-1111-111111111111',@R UNIQUEIDENTIFIER='22222222-2222-2222-2222-222222222222',@A1 UNIQUEIDENTIFIER='33333333-3333-3333-3333-333333333331',@A2 UNIQUEIDENTIFIER='33333333-3333-3333-3333-333333333332',@Role UNIQUEIDENTIFIER='44444444-4444-4444-4444-444444444444';
IF NOT EXISTS(SELECT 1 FROM dbo.Modules WHERE Id=@M) INSERT dbo.Modules(Id,ModuleCode,ModuleName) VALUES(@M,'SALES','Sales');
IF NOT EXISTS(SELECT 1 FROM dbo.Resources WHERE Id=@R) INSERT dbo.Resources(Id,ModuleId,ResourceCode,ResourceName) VALUES(@R,@M,'ProformaInvoice','Proforma Invoice');
IF NOT EXISTS(SELECT 1 FROM dbo.Actions WHERE Id=@A1) INSERT dbo.Actions(Id,ActionCode,ActionName) VALUES(@A1,'Create','Create'),(@A2,'Update','Update');
IF NOT EXISTS(SELECT 1 FROM dbo.Permissions WHERE PermissionKey='Sales.ProformaInvoice.Create') INSERT dbo.Permissions(Id,ResourceId,ActionId,PermissionKey) VALUES('55555555-5555-5555-5555-555555555551',@R,@A1,'Sales.ProformaInvoice.Create'),('55555555-5555-5555-5555-555555555552',@R,@A2,'Sales.ProformaInvoice.Update');
IF NOT EXISTS(SELECT 1 FROM dbo.Roles WHERE Id=@Role) INSERT dbo.Roles(Id,RoleCode,RoleName) VALUES(@Role,'SALES_MANAGER','Sales Manager');
IF NOT EXISTS(SELECT 1 FROM dbo.RolePermissions WHERE RoleId=@Role) INSERT dbo.RolePermissions(RoleId,PermissionId,DataScope) SELECT @Role,Id,'Branch' FROM dbo.Permissions WHERE PermissionKey LIKE 'Sales.ProformaInvoice.%';
GO
-- Insert an ERP user with PasswordHasher-generated PasswordHash, then assign:
-- INSERT dbo.UserAuthorizationAssignments(UserId,RoleId) VALUES('<user-guid>','44444444-4444-4444-4444-444444444444');

-- Authorization administration permission catalog and bootstrap role.
DECLARE @AuthModule UNIQUEIDENTIFIER='aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1';
DECLARE @AuthResource UNIQUEIDENTIFIER='aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2';
DECLARE @AdminRole UNIQUEIDENTIFIER='aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3';
IF NOT EXISTS(SELECT 1 FROM dbo.Modules WHERE Id=@AuthModule)
 INSERT dbo.Modules(Id,ModuleCode,ModuleName) VALUES(@AuthModule,'AUTHORIZATION','Authorization');
IF NOT EXISTS(SELECT 1 FROM dbo.Resources WHERE Id=@AuthResource)
 INSERT dbo.Resources(Id,ModuleId,ResourceCode,ResourceName) VALUES(@AuthResource,@AuthModule,'AuthorizationManagement','Authorization Management');
IF NOT EXISTS(SELECT 1 FROM dbo.Actions WHERE ActionCode='List') INSERT dbo.Actions(Id,ActionCode,ActionName) VALUES('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa4','List','List');
IF NOT EXISTS(SELECT 1 FROM dbo.Actions WHERE ActionCode='Manage') INSERT dbo.Actions(Id,ActionCode,ActionName) VALUES('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa5','Manage','Manage');
IF NOT EXISTS(SELECT 1 FROM dbo.Actions WHERE ActionCode='Create') INSERT dbo.Actions(Id,ActionCode,ActionName) VALUES('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa6','Create','Create');
IF NOT EXISTS(SELECT 1 FROM dbo.Actions WHERE ActionCode='Update') INSERT dbo.Actions(Id,ActionCode,ActionName) VALUES('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa7','Update','Update');
IF NOT EXISTS(SELECT 1 FROM dbo.Roles WHERE Id=@AdminRole) INSERT dbo.Roles(Id,RoleCode,RoleName,Description) VALUES(@AdminRole,'SYSTEM_ADMIN','System Administrator','Bootstrap role for authorization administration');
DECLARE @AdminPermissions TABLE(PermissionKey NVARCHAR(250),ActionCode NVARCHAR(100));
INSERT @AdminPermissions VALUES
('Authorization.Permission.List','List'),('Authorization.Role.List','List'),('Authorization.Role.Create','Create'),('Authorization.Role.Update','Update'),
('Authorization.RoleGroup.List','List'),('Authorization.RoleGroup.Create','Create'),('Authorization.RoleGroup.Update','Update'),('Authorization.UserAssignment.Manage','Manage');
INSERT dbo.Permissions(Id,ResourceId,ActionId,PermissionKey)
SELECT NEWID(),@AuthResource,a.Id,p.PermissionKey FROM @AdminPermissions p JOIN dbo.Actions a ON a.ActionCode=p.ActionCode
WHERE NOT EXISTS(SELECT 1 FROM dbo.Permissions x WHERE x.PermissionKey=p.PermissionKey);
INSERT dbo.RolePermissions(RoleId,PermissionId,DataScope)
SELECT @AdminRole,p.Id,'All' FROM dbo.Permissions p
WHERE p.PermissionKey LIKE 'Authorization.%' AND NOT EXISTS(SELECT 1 FROM dbo.RolePermissions rp WHERE rp.RoleId=@AdminRole AND rp.PermissionId=p.Id);
GO
-- Bootstrap an administrator after creating a user:
-- INSERT dbo.UserAuthorizationAssignments(UserId,RoleId) VALUES('<admin-user-guid>','aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3');
