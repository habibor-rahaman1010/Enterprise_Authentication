import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Button } from 'primeng/button';
import { Tag } from 'primeng/tag';
import { AuthStore } from '../../core/auth/auth.store';
import { Permissions } from '../../core/auth/permissions';
import { AuthorizationRealtimeService } from '../../core/realtime/authorization-realtime.service';
import { NotificationService } from '../../core/services/notification.service';
import { DemoApi } from './data-access/demo-api.service';

@Component({
  selector: 'app-dashboard',
  imports: [DatePipe, Button, Tag],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DashboardComponent {
  protected readonly auth = inject(AuthStore);
  protected readonly realtime = inject(AuthorizationRealtimeService);
  private readonly demoApi = inject(DemoApi);

  private readonly notify = inject(NotificationService);

  protected readonly Permissions = Permissions;
  protected readonly testing = signal(false);

  protected readonly grants = computed(() =>
    this.auth.permissionList().map((key) => ({ key, scope: this.auth.scopeOf(key) ?? '—' })),
  );

  /** Calls an endpoint guarded by Sales.ProformaInvoice.Update — flips between OK and 403 live as roles change. */
  protected tryUpdateInvoice(): void {
    this.testing.set(true);
    this.demoApi.updateProformaInvoice().subscribe({
      next: (r) => {
        this.testing.set(false);
        this.notify.success('Allowed', r.message);
      },
      error: () => this.testing.set(false), // 403 toast comes from the error interceptor
    });
  }
}
