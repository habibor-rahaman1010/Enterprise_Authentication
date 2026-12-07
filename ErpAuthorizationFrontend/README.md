# ERP Authorization Web (Angular 22 + PrimeNG 22 + SignalR)

Admin console for the `ErpAuthorizationBackend` (.NET 8). When an administrator changes a role, a role group or a user's
assignment, every affected user's menu, route guards and buttons update **instantly** — no refresh, no re-login.

## Run
```bash
npm install
npm start            # http://localhost:4200  (uses src/environments/environment.development.ts)
```
Backend must run on `http://localhost:5080` (change `apiUrl` / `hubUrl` in `src/environments/`).
In Development the backend seeds a bootstrap admin: **admin / Admin@12345**.

## Stack
Angular 22 (standalone, signals, zoneless-ready, new control flow, OnPush) · PrimeNG 22 (Aura, indigo primary) ·
Reactive Forms (typed) · functional HTTP interceptors · `@microsoft/signalr`.

## Structure
```
src/app
├── core/                      # singletons, app-wide, no UI
│   ├── auth/                  # AuthStore (signals), AuthApi, SessionHint, permission constants
│   ├── guards/                # authGuard, guestGuard, permissionGuard
│   ├── interceptors/          # error → loading → auth (token + refresh-on-401)
│   ├── realtime/              # AuthorizationRealtimeService (SignalR)
│   ├── services/              # ThemeService (light/dark), NotificationService, LoadingService
│   └── models/
├── shared/                    # reusable, feature-agnostic (paged-list helper, theme toggle, paged models)
├── layout/main-layout/        # sidebar (permission-filtered), topbar, live status, theme toggle
└── features/                  # lazy-loaded feature areas
    ├── auth/login/
    ├── dashboard/             # live permissions + realtime activity feed
    ├── errors/                # forbidden page
    └── authorization/         # roles, role-groups, users (create/edit/delete), permissions, audit-logs
```

## How realtime works
1. Admin saves a role → API commits SQL + writes `OutboxEvents` → worker pushes `permissionsChanged` to each affected user via SignalR
   and the API pushes `entityChanged` to authorization admins.
2. `permissionsChanged` → `AuthStore.refreshPermissions()` (GET `/api/auth/me`) → signals update → menu/buttons/guards react.
   If the page the user is on is no longer allowed, they are redirected to `/forbidden`.
3. `entityChanged` → list pages reload (debounced). After a reconnect everything resyncs.

The hub is only a notification channel. The server still authorizes every REST call, so a stale UI can never gain access.

## Theme
`ThemeService` toggles the `.app-dark` class on `<html>` (PrimeNG `darkModeSelector`). Choice is saved in localStorage and a tiny
inline script in `index.html` applies it before Angular boots (no flash). Defaults to the OS preference.

## Features added in v2
- **User management** – create (password policy + confirm, optional initial role / role group), activate / deactivate, reset password, delete (confirm dialog).
  Deactivate / delete / password-reset sign the user out in every open tab instantly (`forceLogout` SignalR event) with a clear message on the login page.
- **Audit log** – paginated, searchable, filter by action and date range, live updates. Records role / group / user changes and sign-ins.
- **HttpOnly-cookie refresh token** – JavaScript can no longer read the refresh token.

## Security notes
- Refresh token: HttpOnly + Secure + SameSite cookie scoped to `/api/auth`. The access token (15 min) lives only in memory.
- `localStorage` holds only a non-secret flag (`erp.has-session`) so the app knows whether to try a silent refresh at start-up.
- CSRF: SameSite + mandatory `X-Requested-With` header (forces a CORS pre-flight) on login / refresh / logout.
- Refresh is single-flight in a tab and serialised across tabs with the Web Locks API (rotating tokens + reuse detection would otherwise log the user out).
- Production, different sites for UI and API: set backend `Cookies:SameSite` to `None` (requires HTTPS) and list the UI origin in `Cors:Origins`.

## Tests
`npm test` – unit tests for the cookie session flow (credentials + CSRF header, no token in storage, single shared refresh on parallel 401s).
