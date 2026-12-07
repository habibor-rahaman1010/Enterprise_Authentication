USE ErpAuthorizationDb;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Roles_Name_Id' AND object_id=OBJECT_ID('dbo.Roles'))
 CREATE INDEX IX_Roles_Name_Id ON dbo.Roles(RoleName,Id) INCLUDE(RoleCode,Description,IsActive);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_RoleGroups_Name_Id' AND object_id=OBJECT_ID('dbo.RoleGroups'))
 CREATE INDEX IX_RoleGroups_Name_Id ON dbo.RoleGroups(GroupName,Id) INCLUDE(GroupCode,IsActive);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Users_UserName_Id' AND object_id=OBJECT_ID('dbo.Users'))
 CREATE INDEX IX_Users_UserName_Id ON dbo.Users(UserName,Id) INCLUDE(IsActive,CreatedAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Permissions_Resource_Action' AND object_id=OBJECT_ID('dbo.Permissions'))
 CREATE INDEX IX_Permissions_Resource_Action ON dbo.Permissions(ResourceId,ActionId) INCLUDE(PermissionKey,IsActive);
GO
