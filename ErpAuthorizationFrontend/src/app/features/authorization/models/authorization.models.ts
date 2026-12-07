export type DataScope = 'Own' | 'Team' | 'Branch' | 'Company' | 'All';
export const DATA_SCOPES: readonly DataScope[] = ['Own', 'Team', 'Branch', 'Company', 'All'];

export interface PermissionListItem {
  id: string;
  permissionKey: string;
  moduleName: string;
  resourceName: string;
  actionName: string;
}

export interface RoleListItem {
  id: string;
  roleCode: string;
  roleName: string;
  description: string | null;
  isActive: boolean;
}
export interface RolePermissionInput {
  permissionId: string;
  dataScope: DataScope;
}
export interface RolePermissionDetail extends RolePermissionInput {
  permissionKey: string;
}
export interface RoleDetail extends RoleListItem {
  permissions: RolePermissionDetail[];
}
export interface CreateRoleRequest {
  roleCode: string;
  roleName: string;
  description: string | null;
  permissions: RolePermissionInput[];
}
export interface UpdateRoleRequest {
  roleName: string;
  description: string | null;
  isActive: boolean;
  permissions: RolePermissionInput[];
}

export interface RoleGroupListItem {
  id: string;
  groupCode: string;
  groupName: string;
  isActive: boolean;
}
export interface RoleGroupDetail extends RoleGroupListItem {
  roleIds: string[];
}
export interface CreateRoleGroupRequest {
  groupCode: string;
  groupName: string;
  roleIds: string[];
}
export interface UpdateRoleGroupRequest {
  groupName: string;
  isActive: boolean;
  roleIds: string[];
}

export interface UserListItem {
  id: string;
  userName: string;
  isActive: boolean;
  roleId: string | null;
  roleName: string | null;
  roleGroupId: string | null;
  roleGroupName: string | null;
  createdAt: string;
}
export interface AssignUserRequest {
  roleId: string | null;
  roleGroupId: string | null;
}

// ---- user management ----
export interface CreateUserRequest {
  userName: string;
  password: string;
  roleId: string | null;
  roleGroupId: string | null;
}

// ---- audit log ----
export interface AuditLogItem {
  id: number;
  actorUserId: string | null;
  actorUserName: string | null;
  targetUserId: string | null;
  targetUserName: string | null;
  action: string;
  details: string | null;
  entityName: string | null;
  createdAt: string;
}
