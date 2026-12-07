import { ChangeDetectionStrategy, Component, effect, inject, untracked } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ConfirmDialog } from 'primeng/confirmdialog';
import { Toast } from 'primeng/toast';
import { AuthStore } from './core/auth/auth.store';
import { AuthorizationRealtimeService } from './core/realtime/authorization-realtime.service';
import { ThemeService } from './core/services/theme.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, Toast, ConfirmDialog],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <p-toast position="top-right" />
    <p-confirmdialog />
    <router-outlet />
  `,
})
export class App {
  private readonly auth = inject(AuthStore);
  private readonly realtime = inject(AuthorizationRealtimeService);

  constructor() {
    inject(ThemeService); // instantiate early so the saved theme is applied

    // Connect SignalR while signed in, disconnect on logout / session expiry.
    effect(() => {
      const signedIn = this.auth.isAuthenticated();
      untracked(() => (signedIn ? void this.realtime.start() : void this.realtime.stop()));
    });
  }
}
