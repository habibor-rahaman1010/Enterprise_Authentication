import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Avatar } from 'primeng/avatar';
import { Button } from 'primeng/button';
import { ProgressBar } from 'primeng/progressbar';
import { Tag } from 'primeng/tag';
import { Permissions } from '../../core/auth/permissions';
import { AuthStore } from '../../core/auth/auth.store';
import { AuthorizationRealtimeService } from '../../core/realtime/authorization-realtime.service';
import { LoadingService } from '../../core/services/loading.service';
import { ThemeToggleComponent } from '../../shared/components/theme-toggle.component';

interface NavItem {
  label: string;
  icon: string;
  route: string;
  permission?: string;
}
interface NavGroup {
  label: string;
  items: NavItem[];
}

const NAVIGATION: NavGroup[] = [
  { label: 'General', items: [{ label: 'Dashboard', icon: 'pi pi-home', route: '/dashboard' }] },
  {
    label: 'Authorization',
    items: [
      {
        label: 'Roles',
        icon: 'pi pi-shield',
        route: '/authorization/roles',
        permission: Permissions.RoleList,
      },
      {
        label: 'Role groups',
        icon: 'pi pi-sitemap',
        route: '/authorization/role-groups',
        permission: Permissions.RoleGroupList,
      },
      {
        label: 'Users',
        icon: 'pi pi-users',
        route: '/authorization/users',
        permission: Permissions.UserAssignmentManage,
      },
      {
        label: 'Permissions',
        icon: 'pi pi-key',
        route: '/authorization/permissions',
        permission: Permissions.PermissionList,
      },
      {
        label: 'Audit log',
        icon: 'pi pi-history',
        route: '/authorization/audit-logs',
        permission: Permissions.AuditLogList,
      },
    ],
  },
];

@Component({
  selector: 'app-main-layout',
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    Avatar,
    Button,
    ProgressBar,
    Tag,
    ThemeToggleComponent,
  ],
  templateUrl: './main-layout.component.html',
  styleUrl: './main-layout.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MainLayoutComponent {
  protected readonly auth = inject(AuthStore);
  protected readonly loading = inject(LoadingService);
  protected readonly realtime = inject(AuthorizationRealtimeService);

  protected readonly sidebarOpen = signal(false);

  /** Menu is derived from live permissions: when SignalR updates them, items appear/disappear instantly. */
  protected readonly groups = computed(() =>
    NAVIGATION.map((g) => ({
      ...g,
      items: g.items.filter((i) => !i.permission || this.auth.can(i.permission)),
    })).filter((g) => g.items.length > 0),
  );

  protected readonly initials = computed(() =>
    (this.auth.user()?.userName ?? '?').slice(0, 2).toUpperCase(),
  );

  protected readonly statusView = computed(() => {
    switch (this.realtime.status()) {
      case 'connected':
        return { label: 'Live', severity: 'success' as const, icon: 'pi pi-bolt' };
      case 'connecting':
      case 'reconnecting':
        return { label: 'Reconnecting', severity: 'warn' as const, icon: 'pi pi-spin pi-spinner' };
      default:
        return { label: 'Offline', severity: 'danger' as const, icon: 'pi pi-wifi' };
    }
  });

  protected toggleSidebar(): void {
    this.sidebarOpen.update((v) => !v);
  }
  protected closeSidebar(): void {
    this.sidebarOpen.set(false);
  }
  protected logout(): void {
    this.auth.logout();
  }
}
