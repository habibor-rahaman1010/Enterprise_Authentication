import { Injectable, inject, signal } from '@angular/core';
import { Router, ActivatedRouteSnapshot } from '@angular/router';
import {
  HttpTransportType,
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr';
import { Observable, Subject, filter } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthStore } from '../auth/auth.store';
import { NotificationService } from '../services/notification.service';
import {
  ActivityItem,
  ConnectionStatus,
  EntityChangedMessage,
  ForceLogoutMessage,
  PermissionsChangedMessage,
} from './realtime.models';

/**
 * Realtime bridge to the ASP.NET Core SignalR hub.
 *  - "permissionsChanged" -> re-read /api/auth/me; every signal/computed/guard/menu reacts instantly (no reload, no re-login).
 *  - "entityChanged"      -> list screens reload themselves (see entityChanges$()).
 * The hub is only a notification channel; the server still authorizes every REST call.
 */
@Injectable({ providedIn: 'root' })
export class AuthorizationRealtimeService {
  private readonly auth = inject(AuthStore);
  private readonly router = inject(Router);
  private readonly notify = inject(NotificationService);

  private connection: HubConnection | null = null;
  private starting = false;
  private stopped = true;
  private activitySeq = 0;

  readonly status = signal<ConnectionStatus>('disconnected');
  /** Latest events, newest first (shown on the dashboard). */
  readonly activity = signal<ActivityItem[]>([]);

  private readonly entityChanged = new Subject<EntityChangedMessage>();

  /** Emits when the given entity ("roles" | "role-groups" | "users") changed, and after every reconnect (events may have been missed). */
  entityChanges$(...entities: string[]): Observable<EntityChangedMessage> {
    return this.entityChanged.pipe(filter((e) => e.entity === '*' || entities.includes(e.entity)));
  }

  async start(): Promise<void> {
    if (this.connection || this.starting) return;
    this.stopped = false;
    this.starting = true;

    const connection = new HubConnectionBuilder()
      .withUrl(environment.hubUrl, {
        // Called for every (re)connect: always hands SignalR a non-expired JWT.
        accessTokenFactory: () => this.auth.getValidAccessToken(),
        transport:
          HttpTransportType.WebSockets |
          HttpTransportType.ServerSentEvents |
          HttpTransportType.LongPolling,
      })
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: (ctx) => Math.min(1000 * 2 ** ctx.previousRetryCount, 30_000),
      })
      .configureLogging(environment.production ? LogLevel.Warning : LogLevel.Information)
      .build();

    connection.on('permissionsChanged', (msg: PermissionsChangedMessage) =>
      this.onPermissionsChanged(msg),
    );
    connection.on('entityChanged', (msg: EntityChangedMessage) => this.onEntityChanged(msg));
    // Account disabled / deleted / password reset by an administrator: leave immediately, in every open tab.
    connection.on('forceLogout', (msg: ForceLogoutMessage) => this.auth.endSession(msg.reason));
    connection.onreconnecting(() => this.status.set('reconnecting'));
    connection.onreconnected(() => this.onReconnected());
    connection.onclose(() => {
      this.status.set('disconnected');
      if (!this.stopped) setTimeout(() => void this.connectWithRetry(), 5_000);
    });

    this.connection = connection;
    this.starting = false;
    await this.connectWithRetry();
  }

  async stop(): Promise<void> {
    this.stopped = true;
    const connection = this.connection;
    this.connection = null;
    this.status.set('disconnected');
    this.activity.set([]);
    if (connection && connection.state !== HubConnectionState.Disconnected) {
      try {
        await connection.stop();
      } catch {
        /* ignore */
      }
    }
  }

  private async connectWithRetry(): Promise<void> {
    const connection = this.connection;
    if (!connection || this.stopped || connection.state !== HubConnectionState.Disconnected) return;
    this.status.set('connecting');
    try {
      await connection.start();
      this.status.set('connected');
      this.log('connection', 'Realtime connection established');
    } catch {
      this.status.set('disconnected');
      if (!this.stopped) setTimeout(() => void this.connectWithRetry(), 5_000);
    }
  }

  private onPermissionsChanged(msg: PermissionsChangedMessage): void {
    this.log('permissions', `Your access changed: ${msg.reason}`);
    this.auth.refreshPermissions().subscribe({
      next: () => {
        this.notify.info('Your access was updated', msg.reason);
        void this.connection?.invoke('SyncSubscriptions').catch(() => undefined);
        this.redirectIfCurrentPageForbidden();
      },
      error: () => undefined, // 401 -> interceptor ends the session; other errors already toasted
    });
  }

  private onEntityChanged(msg: EntityChangedMessage): void {
    this.log('entity', `${msg.entity} ${msg.action}`);
    this.entityChanged.next(msg);
  }

  private onReconnected(): void {
    this.status.set('connected');
    this.log('connection', 'Realtime connection restored');
    // We may have missed messages while offline: resync permissions and tell all lists to reload.
    this.auth.refreshPermissions().subscribe({ error: () => undefined });
    void this.connection?.invoke('SyncSubscriptions').catch(() => undefined);
    this.entityChanged.next({
      entity: '*',
      action: 'resync',
      id: null,
      occurredAt: new Date().toISOString(),
    });
    this.redirectIfCurrentPageForbidden();
  }

  /** If the permission that opened the current page was just revoked, leave the page immediately. */
  private redirectIfCurrentPageForbidden(): void {
    let route: ActivatedRouteSnapshot | null = this.router.routerState.snapshot.root;
    while (route) {
      const required = route.data['permission'] as string | undefined;
      if (required && !this.auth.can(required)) {
        this.notify.warn('Access removed', 'You no longer have permission to view that page.');
        void this.router.navigate(['/forbidden']);
        return;
      }
      route = route.firstChild;
    }
  }

  private log(kind: ActivityItem['kind'], text: string): void {
    this.activity.update((items) =>
      [{ id: ++this.activitySeq, at: new Date(), kind, text }, ...items].slice(0, 15),
    );
  }
}
