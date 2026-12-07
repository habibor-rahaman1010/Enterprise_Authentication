import { Routes } from '@angular/router';
import { Permissions } from '../../core/auth/permissions';
import { permissionGuard } from '../../core/guards/permission.guard';

export const AUTHORIZATION_ROUTES: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'roles' },
  {
    path: 'roles',
    canActivate: [permissionGuard],
    data: { permission: Permissions.RoleList },
    children: [
      {
        path: '',
        title: 'Roles · ERP',
        loadComponent: () => import('./roles/role-list.component').then((m) => m.RoleListComponent),
      },
      {
        path: 'new',
        title: 'New role · ERP',
        canActivate: [permissionGuard],
        data: { permission: Permissions.RoleCreate },
        loadComponent: () => import('./roles/role-form.component').then((m) => m.RoleFormComponent),
      },
      {
        path: ':id',
        title: 'Edit role · ERP',
        canActivate: [permissionGuard],
        data: { permission: Permissions.RoleUpdate },
        loadComponent: () => import('./roles/role-form.component').then((m) => m.RoleFormComponent),
      },
    ],
  },
  {
    path: 'role-groups',
    canActivate: [permissionGuard],
    data: { permission: Permissions.RoleGroupList },
    children: [
      {
        path: '',
        title: 'Role groups · ERP',
        loadComponent: () =>
          import('./role-groups/role-group-list.component').then((m) => m.RoleGroupListComponent),
      },
      {
        path: 'new',
        title: 'New role group · ERP',
        canActivate: [permissionGuard],
        data: { permission: Permissions.RoleGroupCreate },
        loadComponent: () =>
          import('./role-groups/role-group-form.component').then((m) => m.RoleGroupFormComponent),
      },
      {
        path: ':id',
        title: 'Edit role group · ERP',
        canActivate: [permissionGuard],
        data: { permission: Permissions.RoleGroupUpdate },
        loadComponent: () =>
          import('./role-groups/role-group-form.component').then((m) => m.RoleGroupFormComponent),
      },
    ],
  },
  {
    path: 'users',
    title: 'Users · ERP',
    canActivate: [permissionGuard],
    data: { permission: Permissions.UserAssignmentManage },
    loadComponent: () => import('./users/user-list.component').then((m) => m.UserListComponent),
  },
  {
    path: 'permissions',
    title: 'Permissions · ERP',
    canActivate: [permissionGuard],
    data: { permission: Permissions.PermissionList },
    loadComponent: () =>
      import('./permissions/permission-list.component').then((m) => m.PermissionListComponent),
  },
  {
    path: 'audit-logs',
    title: 'Audit log · ERP',
    canActivate: [permissionGuard],
    data: { permission: Permissions.AuditLogList },
    loadComponent: () =>
      import('./audit-logs/audit-log-list.component').then((m) => m.AuditLogListComponent),
  },
];
