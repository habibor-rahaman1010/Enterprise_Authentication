# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 1. Project Overview

**Enterprise Authentication** is an ERP authorization platform made of two applications:

| App | Path | Stack |
|---|---|---|
| Backend API | `ErpAuthorizationBackend/` | .NET 8 Web API · SQL Server + Dapper · Redis · JWT · SignalR |
| Admin console | `ErpAuthorizationFrontend/` | Angular 22 (standalone, signals, OnPush) · PrimeNG 22 · Tailwind CSS v4 · `@microsoft/signalr` |

Core features: dynamic RBAC (roles, role groups, user assignments), ABAC policies, DataScope, rotating refresh tokens, audit logging, and **real-time permission updates**. When an admin changes access, affected users' UIs update instantly without re-login.

Further reading (consult before large changes):
- `ErpAuthorizationBackend/README.md` — versioned design notes (v2–v4) explaining the cache and outbox decisions
- `ErpAuthorizationBackend/docs/ABAC-DATASCOPE.md` — ABAC evaluation rules and DataScope filters
- `ErpAuthorizationFrontend/README.md` — frontend structure, realtime flow, security notes

## 2. Commands

### Backend (run from `ErpAuthorizationBackend/`)

| Task | Command |
|---|---|
| Build | `dotnet build ErpAuthorization.sln` |
| Run API | `dotnet run --project src/ErpAuthorization.Api` → http://localhost:5080 (Swagger: `/swagger`, Development only) |
| Start Redis | `docker compose up -d` |
| Set DB connection (once per machine, from `src/ErpAuthorization.Api`) | `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<conn-string>"` |

- **Database setup:** execute `Database/*.sql` in order: `001` → `002` → `003_*` (both files) → `004`. There are no EF migrations; schema changes are added as new numbered SQL scripts.
- **Dev login:** a bootstrap admin `admin` / `Admin@12345` is seeded in Development (`Bootstrap:*` config).
- **Tests:** there is currently no backend test project.

### Frontend (run from `ErpAuthorizationFrontend/`)

| Task | Command |
|---|---|
| Install | `npm install` |
| Dev server | `npm start` → http://localhost:4200 |
| Build | `npm run build` |
| All tests (Vitest) | `npm test` |
| Single test file | `npx ng test --include src/app/core/auth/auth.store.spec.ts` |

- Formatting follows `.prettierrc`.
- Backend URLs (`apiUrl`, `hubUrl`) are configured in `src/environments/environment*.ts`.

## 3. Backend Architecture

### Layers (Clean Architecture)

Dependency rule: `Api → Infrastructure → Application → Domain`. Business logic must never reference SQL, Redis, or ASP.NET types.

| Layer | Responsibility |
|---|---|
| **Domain** | Entities and constants: `PermissionKeys`, `AuditActions`, `OutboxEventTypes`, ABAC model, `DataScope` |
| **Application** | Use cases in `Features/<Feature>/` (`*Contracts.cs` + `*Service.cs`). Depends only on interfaces in `Abstractions/`. Input validation in `Common/Validation`; errors thrown as `AppException` subtypes |
| **Infrastructure** | Dapper repositories (hand-written SQL), Redis/memory permission cache, JWT, password hashing, outbox dispatcher, bootstrap seeder |
| **Api** | Thin controllers (no business logic), permission policies, CSRF filter, refresh-token cookie, SignalR hub, `GlobalExceptionHandler` (maps exceptions → 400/403/404/409) |

Each layer registers its services in its own `DependencyInjection.cs`. Route and hub constants live in `Api/ApiEndpoints.cs`.

### Authorization pipeline

1. Actions are protected with `[PermissionAuthorize(PermissionKeys.X)]`.
2. `PermissionPolicyProvider` builds `Permission:<key>` policies on demand.
3. `PermissionAuthorizationHandler` checks RBAC against the cached user permission snapshot, then evaluates ABAC policies (a matching Deny wins; if any policies exist, at least one Allow must match).
4. **DataScope is NOT applied automatically** — business SQL queries must filter rows themselves.

### Mutation pattern (mandatory)

Every write that affects permissions, users, or admin-visible data must, **inside one transaction** (`ExecuteInTransactionAsync`, `Infrastructure/Persistence/SqlExtensions.cs`):

1. Perform the data change.
2. Write an audit entry via `AuditTrail.WriteAsync` (add new action names to `Domain/Auditing/AuditActions.cs`).
3. Insert `dbo.OutboxEvents` rows (`UserPermissionInvalidation`, `ForceLogout`, `EntityChanged`).

`OutboxDispatcher` then claims rows with leases, invalidates the user's cached snapshot (Redis key delete + epoch bump + pub/sub so every server drops its L1 copy), and pushes SignalR events. It retries with exponential back-off and parks failures as dead letters.

### Permission cache

Default mode `Authorization:Cache:Mode = Fast` — **zero SQL queries per authorized request**:

| Level | Store | TTL |
|---|---|---|
| L1 | In-process `IMemoryCache` | 10 s |
| L2 | Redis (shared) | 10 min |
| ABAC | In-memory per permission key | 60 s |
| DB | Only on double miss, single-flight per user | — |

The snapshot includes `IsActive`. If Redis is down, reads fall back to the database. `Mode = Strict` adds one lightweight version check per request.

### Authentication

- Access token (15 min) returned in the JSON body.
- Refresh token is a rotating, HttpOnly cookie `erp_rt` scoped to `/api/auth`, with reuse detection.
- `login`, `refresh`, and `logout` require the header `X-Requested-With: XMLHttpRequest` (`[RequireCsrfHeader]`).
- `POST /api/auth/register` creates an active user with **no roles** (toggle via `Registration:Enabled`).

## 4. Frontend Architecture

```
src/app
├── core/       auth store, guards, interceptors, realtime service, app-wide services
├── shared/     feature-agnostic helpers (paged-list, validators, theme toggle)
├── layout/     main layout (permission-filtered sidebar, topbar)
└── features/   lazy-loaded areas: auth, dashboard, errors, authorization/*
```

- **`AuthStore`** (signals) restores the session via `provideAppInitializer` before the first route activates.
- **Interceptor order:** `error → loading → auth`. The auth interceptor attaches the token and performs a single-flight refresh on 401, serialized across tabs with the Web Locks API.
- **Feature data access:** each area has `data-access/*-api.service.ts` and `models/`. Paged lists use `shared/utils/paged-list.ts` + `paged-http.ts`, matching the backend shape `{ items, pageNumber, pageSize, totalCount, totalPages, hasPreviousPage, hasNextPage }`.
- **Realtime events:**
  - `permissionsChanged` → `AuthStore.refreshPermissions()` (`GET /api/auth/me`) → menus, guards, and buttons update via signals; redirect to `/forbidden` if the current page is no longer allowed.
  - `entityChanged` → list pages reload (debounced).
  - `forceLogout` → user is signed out in all tabs.
- **Token storage:** access token in memory only; `localStorage` holds just the non-secret `erp.has-session` flag.

### Styling (Tailwind CSS v4 + PrimeNG)

- **Use Tailwind utility classes for all new and modified UI** (layout, spacing, typography, colors, responsiveness). Do not add new component `.scss` rules when a utility class can do the job.
- Use PrimeNG components for widgets (tables, dialogs, inputs, buttons); style around them with Tailwind.
- Prefer theme-aware colors from `tailwindcss-primeui` (`bg-primary`, `text-primary-contrast`, `bg-surface-0`, `bg-surface-50`, `text-muted-color`, `border-surface`) over raw palette colors, so light/dark themes stay consistent.
- Dark mode uses the `.app-dark` class on `<html>`; use the `dark:` variant (e.g. `bg-surface-0 dark:bg-surface-900`).
- **No component stylesheets.** All components are styled with Tailwind classes in their templates; the schematic default is `style: none`. Avoid inline `style="..."` too — use arbitrary values (`w-[30rem]`, `text-[1.05rem]`) instead. PrimeNG inputs like `[style]`, `[tableStyle]` on `p-dialog`/`p-table` are fine.
- Global CSS is only `src/tailwind.css` (Tailwind entry, layer order, dark variant, `--font-sans`) plus `primeicons.css`, both listed in `angular.json` → `styles`. `tailwind.css` must stay plain CSS (Tailwind v4 cannot go through Sass). Body styles are Tailwind classes in `src/index.html`.
- PrimeNG is placed in the `primeng` CSS layer (`app.config.ts` → `cssLayer`), ordered before Tailwind `utilities`, so utilities override PrimeNG styles. Tailwind preflight resets headings/lists/links, so always set heading size/weight explicitly.
- Recurring class patterns (keep them consistent):
  - Page: `mx-auto flex max-w-7xl flex-col gap-5`; header row `flex flex-wrap items-center justify-between gap-3`, `h1` `text-2xl font-semibold`, subtitle `mt-1 text-sm text-muted-color`
  - Card: `rounded-border border border-surface bg-surface-0 p-5 dark:bg-surface-900`
  - Toolbar: `mb-4 flex flex-wrap items-center gap-3`, search field `grow basis-60`
  - Form grid: `grid grid-cols-[repeat(auto-fit,minmax(260px,1fr))] gap-5`; field `flex flex-col gap-1.5`; label `text-sm font-medium`; hint `text-xs text-muted-color`; error `text-xs text-red-500`
  - Button row: `flex flex-wrap justify-end gap-2`; code/keys: `font-mono text-xs`
- Responsive breakpoint for the sidebar layout is Tailwind `lg` (1024px).

### Loading states (skeletons, not spinners)

While data is fetched from the API, show PrimeNG `p-skeleton` placeholders shaped like the content (on every load, including paging/search/filter). Spinners are only for user actions (`[loading]` on Save/Delete buttons) and the global top progress bar.
- **Tables:** `[value]="list.displayItems()"` (empty while loading) + `[showLoader]="false"` + a `#loadingbody` template with one `<td appSkeletonCell="...">` per column (`text`, `mono`, `stacked`, `pill`, `checkbox`, `select`, `buttons` + `[count]`). Rows come from `list.skeletonRows()` (`pagedList`) or `skeletonRowsFor(n)`; max 10. `SkeletonCellComponent` is attached to the `<td>` itself because PrimeNG styles only `tbody > tr > td`.
- **Edit forms:** `@if (loading()) { <app-form-skeleton [fields]="['input', 'wide', 'textarea', 'toggle']" /> } @else { ...fields }` inside the form grid.
- `PermissionMatrixComponent` takes `[pending]` so the parent can keep it in skeleton state while its record loads.

## 5. Rules and Conventions

- **Never** put the database connection string or any password in `appsettings*.json`. Use user-secrets (dev) or `ConnectionStrings__DefaultConnection` (prod).
- **Never** send SignalR events or invalidate the permission cache directly from a service — always go through outbox rows in the same transaction. Outbox handlers must stay idempotent (delivery is at-least-once).
- **Never** trust identity, branch, or scope values sent by the client; load them from server-side data.
- The server authorizes every REST call; frontend guards are UX only, never a security boundary.
- Keep the permission set's comparer case-insensitive after deserialization from Redis.
- Controllers stay thin; logic belongs in Application services.

## 6. Cross-Project Sync Points

These are duplicated across backend and frontend and must be changed together:

| Concept | Backend | Frontend |
|---|---|---|
| Permission keys | `Domain/Authorization/PermissionKeys.cs` + seed/migration SQL (grant to `SYSTEM_ADMIN`) | `core/auth/permissions.ts` |
| Password & user-name rules | `Application/Common/Validation/UserInputValidator.cs` | `shared/validators/*.ts` |
| SignalR event names/payloads | `Api/Realtime/HubContract.cs` | `core/realtime/realtime.models.ts` |
| Paged response shape | `Application/Common/Paging/PagedResult.cs` | `shared/models/paged.models.ts` |
