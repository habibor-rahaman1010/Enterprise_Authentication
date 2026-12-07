/** Mirrors the permission keys seeded in the backend (Database/002_Seed.sql). */
export const Permissions = {
  PermissionList: 'Authorization.Permission.List',
  RoleList: 'Authorization.Role.List',
  RoleCreate: 'Authorization.Role.Create',
  RoleUpdate: 'Authorization.Role.Update',
  RoleGroupList: 'Authorization.RoleGroup.List',
  RoleGroupCreate: 'Authorization.RoleGroup.Create',
  RoleGroupUpdate: 'Authorization.RoleGroup.Update',
  UserAssignmentManage: 'Authorization.UserAssignment.Manage',
  UserCreate: 'Authorization.User.Create',
  UserUpdate: 'Authorization.User.Update',
  UserDelete: 'Authorization.User.Delete',
  UserResetPassword: 'Authorization.User.ResetPassword',
  AuditLogList: 'Authorization.AuditLog.List',
  ProformaInvoiceUpdate: 'Sales.ProformaInvoice.Update',
} as const;
