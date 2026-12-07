import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, beforeEach } from 'vitest';
import { environment } from '../../../environments/environment';
import { authInterceptor } from '../interceptors/auth.interceptor';
import { AuthStore } from './auth.store';

const api = environment.apiUrl;
const future = () => new Date(Date.now() + 15 * 60_000).toISOString();

describe('AuthStore (HttpOnly-cookie session)', () => {
  let http: HttpTestingController;
  let store: AuthStore;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'login', children: [] }]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    store = TestBed.inject(AuthStore);
  });

  it('login sends credentials + CSRF header, keeps NO token in storage and loads permissions', () => {
    store.login({ userName: 'admin', password: 'x' }).subscribe();

    const login = http.expectOne(`${api}/api/auth/login`);
    expect(login.request.withCredentials).toBe(true);
    expect(login.request.headers.get('X-Requested-With')).toBe('XMLHttpRequest');
    login.flush({ userId: 'u1', accessToken: 'AT1', accessTokenExpiresAt: future() });

    const me = http.expectOne(`${api}/api/auth/me`);
    expect(me.request.headers.get('Authorization')).toBe('Bearer AT1');
    me.flush({
      userId: 'u1',
      userName: 'admin',
      version: 1,
      permissions: ['Authorization.Role.List'],
      scopes: { 'Authorization.Role.List': 'All' },
    });

    expect(store.isAuthenticated()).toBe(true);
    expect(store.can('authorization.role.list')).toBe(true);
    expect(store.can('Authorization.Role.Create')).toBe(false);
    // Nothing that looks like a token may be persisted for JavaScript to read.
    expect(JSON.stringify({ ...localStorage })).not.toContain('AT1');
    expect(localStorage.getItem('erp.has-session')).toBe('1');
  });

  it('a 401 triggers ONE shared refresh (cookie, no body) and the request is replayed with the new token', () => {
    store.login({ userName: 'a', password: 'b' }).subscribe();
    http
      .expectOne(`${api}/api/auth/login`)
      .flush({ userId: 'u1', accessToken: 'OLD', accessTokenExpiresAt: future() });
    http
      .expectOne(`${api}/api/auth/me`)
      .flush({ userId: 'u1', userName: 'a', version: 1, permissions: [], scopes: {} });

    const client = TestBed.inject(HttpClient);
    const results: unknown[] = [];
    client.get(`${api}/api/authorization/roles`).subscribe((r) => results.push(r));
    client.get(`${api}/api/authorization/users`).subscribe((r) => results.push(r));

    http
      .expectOne(`${api}/api/authorization/roles`)
      .flush({}, { status: 401, statusText: 'Unauthorized' });
    http
      .expectOne(`${api}/api/authorization/users`)
      .flush({}, { status: 401, statusText: 'Unauthorized' });

    // Web Locks is async, so give the refresh call a tick.
    return new Promise<void>((resolve) =>
      setTimeout(() => {
        const refresh = http.expectOne(`${api}/api/auth/refresh`); // exactly one, even with two parallel 401s
        expect(refresh.request.body).toBeNull();
        expect(refresh.request.withCredentials).toBe(true);
        refresh.flush({ accessToken: 'NEW', accessTokenExpiresAt: future() });

        setTimeout(() => {
          const a = http.expectOne(`${api}/api/authorization/roles`);
          const b = http.expectOne(`${api}/api/authorization/users`);
          expect(a.request.headers.get('Authorization')).toBe('Bearer NEW');
          expect(b.request.headers.get('Authorization')).toBe('Bearer NEW');
          a.flush({ ok: 1 });
          b.flush({ ok: 2 });
          expect(results.length).toBe(2);
          resolve();
        }, 0);
      }, 10),
    );
  });

  it('endSession clears permissions and the session hint', () => {
    store.login({ userName: 'a', password: 'b' }).subscribe();
    http
      .expectOne(`${api}/api/auth/login`)
      .flush({ userId: 'u1', accessToken: 'AT', accessTokenExpiresAt: future() });
    http
      .expectOne(`${api}/api/auth/me`)
      .flush({ userId: 'u1', userName: 'a', version: 1, permissions: ['X.Y.Z'], scopes: {} });
    expect(store.isAuthenticated()).toBe(true);

    store.endSession('disabled');
    expect(store.isAuthenticated()).toBe(false);
    expect(store.can('X.Y.Z')).toBe(false);
    expect(localStorage.getItem('erp.has-session')).toBeNull();
  });
});
