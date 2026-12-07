import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthStore } from '../auth/auth.store';

/** Usage: { path: 'roles', canActivate: [permissionGuard], data: { permission: Permissions.RoleList } } */
export const permissionGuard: CanActivateFn = (route) => {
  const required = route.data['permission'] as string | undefined;
  if (!required || inject(AuthStore).can(required)) return true;
  return inject(Router).createUrlTree(['/forbidden']);
};
