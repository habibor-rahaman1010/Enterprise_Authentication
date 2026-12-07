import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Router } from '@angular/router';
import {
  Observable,
  catchError,
  defer,
  finalize,
  firstValueFrom,
  from,
  map,
  of,
  shareReplay,
  switchMap,
  tap,
} from 'rxjs';
import { AccessTokenResponse, LoginRequest, Me } from '../models/auth.models';
import { AuthApi } from './auth-api.service';
import { SessionHint } from './session-hint.service';

export type SessionEndReason = 'expired' | 'disabled' | 'deleted' | 'password-reset';

/**
 * Single source of truth for authentication + authorization state (signals).
 * - Access token: in memory only.
 * - Refresh token: HttpOnly cookie, never visible to JavaScript.
 * - Permissions: refreshed from /api/auth/me at start-up and whenever SignalR reports "permissionsChanged".
 */
@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly api = inject(AuthApi);
  private readonly hint = inject(SessionHint);
  private readonly router = inject(Router);

  private readonly _accessToken = signal<string | null>(null);
  private readonly _expiresAt = signal<number>(0);
  private readonly _me = signal<Me | null>(null);
  private refreshInFlight$: Observable<string> | null = null;

  readonly accessToken = this._accessToken.asReadonly();
  readonly user = this._me.asReadonly();
  readonly isAuthenticated = computed(() => this._me() !== null);
  readonly permissions = computed(
    () => new Set((this._me()?.permissions ?? []).map((p) => p.toLowerCase())),
  );
  readonly permissionList = computed(() => this._me()?.permissions ?? []);

  /** Reactive when called inside a template/computed/effect (reads a signal). */
  can(permission: string): boolean {
    return this.permissions().has(permission.toLowerCase());
  }
  canAny(permissions: readonly string[]): boolean {
    return permissions.some((p) => this.can(p));
  }
  scopeOf(permission: string): string | null {
    const scopes = this._me()?.scopes ?? {};
    const key = Object.keys(scopes).find((k) => k.toLowerCase() === permission.toLowerCase());
    return key ? scopes[key] : null;
  }

  /** Runs before the app renders: restore the session from the HttpOnly cookie. */
  async initialize(): Promise<void> {
    if (!this.hint.exists) return;
    try {
      await firstValueFrom(this.refresh());
      await firstValueFrom(this.refreshPermissions());
    } catch (error) {
      // Only a real "401" means the session is gone; if the API is just unreachable keep the hint so a reload can recover.
      if (error instanceof HttpErrorResponse && error.status !== 401) {
        this._accessToken.set(null);
        return;
      }
      this.clear();
    }
  }

  login(request: LoginRequest): Observable<Me> {
    return this.api.login(request).pipe(
      tap((result) => this.setAccessToken(result)),
      switchMap(() => this.refreshPermissions()),
    );
  }

  /** Re-reads the effective permissions from the server. */
  refreshPermissions(): Observable<Me> {
    return this.api.me().pipe(tap((me) => this._me.set(me)));
  }

  /**
   * Single-flight refresh: parallel 401s share one request. Refresh tokens rotate, and a reused token revokes the whole session,
   * so refreshes are also serialised across browser TABS with the Web Locks API.
   */
  refresh(): Observable<string> {
    this.refreshInFlight$ ??= defer(() =>
      from(this.runExclusive(() => firstValueFrom(this.api.refresh()))),
    ).pipe(
      tap((result) => this.setAccessToken(result)),
      map((result) => result.accessToken),
      finalize(() => (this.refreshInFlight$ = null)),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    return this.refreshInFlight$;
  }

  /** Used by SignalR: returns a token that is valid for at least the next 30 seconds. */
  async getValidAccessToken(): Promise<string> {
    const token = this._accessToken();
    if (token && Date.now() < this._expiresAt() - 30_000) return token;
    try {
      return await firstValueFrom(this.refresh());
    } catch {
      return '';
    }
  }

  logout(): void {
    const done = () => {
      this.clear();
      void this.router.navigate(['/login']);
    };
    this.api
      .logout()
      .pipe(catchError(() => of(void 0)))
      .subscribe(done);
  }

  /** The session ended (refresh failed, account disabled/deleted, password reset): go to login and say why. */
  endSession(reason: SessionEndReason = 'expired'): void {
    if (!this.isAuthenticated() && !this.hint.exists) return;
    const returnUrl = reason === 'expired' ? this.router.url : null;
    this.clear();
    const queryParams: Record<string, string> = { reason };
    if (returnUrl && returnUrl !== '/login') queryParams['returnUrl'] = returnUrl;
    void this.router.navigate(['/login'], { queryParams });
  }

  private setAccessToken(result: AccessTokenResponse): void {
    this._accessToken.set(result.accessToken);
    this._expiresAt.set(new Date(result.accessTokenExpiresAt).getTime());
    this.hint.set(true);
  }

  private clear(): void {
    this._accessToken.set(null);
    this._expiresAt.set(0);
    this._me.set(null);
    this.hint.set(false);
  }

  private runExclusive<T>(task: () => Promise<T>): Promise<T> {
    const locks = typeof navigator !== 'undefined' ? navigator.locks : undefined;
    return locks ? locks.request('erp-token-refresh', task) : task();
  }
}
