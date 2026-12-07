# বাংলা Implementation Guide

1. **Database:** `001_Schema.sql` সব RBAC, ABAC, RefreshToken ও Outbox টেবিল তৈরি করে। Assignment table-এর CHECK constraint একজন User-কে Direct Role অথবা RoleGroup—একটি মাত্র assignment দেয়।
2. **Role/Permission:** RolePermissions-এ Role-এর permission থাকে। RoleGroupRoles দিয়ে একাধিক Role Group-এ যুক্ত হয়। PermissionRepository দুই পথের যেকোনো একটি থেকে effective permission তৈরি করে।
3. **Login:** PasswordHasher দিয়ে password যাচাই হয়। JWT-তে UserId থাকে, Permission থাকে না। Refresh token random; DB-তে শুধু SHA-256 hash থাকে।
4. **Refresh rotation:** পুরোনো refresh token revoke করে একই transaction-এ নতুন token insert হয়। Revoked token পুনরায় ব্যবহার হলে User-এর সব refresh token revoke হয়।
5. **Redis:** User permission snapshot Redis-এ থাকে। AuthorizationVersion SQL-এ মিলিয়ে cache stale হলে নতুন snapshot তৈরি হয়। Cache/DB failure হলে access grant হয় না।
6. **Dynamic authorization:** `[PermissionAuthorize("Sales.ProformaInvoice.Update")]` থেকে PolicyProvider dynamic policy বানায়। Handler User Active, RBAC permission এবং ABAC policy যাচাই করে।
7. **ABAC:** শুধু allow-listed SubjectAttribute ও operator ব্যবহার করো। DB-তে arbitrary SQL/C# expression কখনো execute করবে না।
8. **Cache invalidation:** Role/permission/assignment mutation-এর একই SQL transaction-এ affected users-এর AuthorizationVersion increment এবং OutboxEvents insert করতে হবে। Worker Redis key delete করবে।
9. **DataScope:** Own/Team/Branch/Company/All scope business repository query-তে enforce করতে হবে। শুধু endpoint permission row-level data security নয়।
10. **Production:** login rate limit, lockout, MFA, audit, signing-key rotation, secure HttpOnly cookie, CSRF protection, health check ও integration test যোগ করো।

## Authorization Management API (added)

সব management endpoint JWT authenticated এবং প্রতিটি endpoint-এ আলাদা permission key check হয়। Seed script `Authorization` module-এর admin permissions এবং `SYSTEM_ADMIN` role তৈরি করে। প্রথম admin user তৈরি করার পর নিচের SQL দিয়ে একবার assignment দিতে হবে:

```sql
INSERT dbo.UserAuthorizationAssignments(UserId,RoleId)
VALUES ('<admin-user-guid>','aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3');
```

এরপর admin token নিয়ে endpoint ব্যবহার করুন:

| Method | Endpoint | Required permission |
|---|---|---|
| GET | `/api/authorization/permissions` | `Authorization.Permission.List` |
| GET | `/api/authorization/roles` | `Authorization.Role.List` |
| POST | `/api/authorization/roles` | `Authorization.Role.Create` |
| PUT | `/api/authorization/roles/{id}` | `Authorization.Role.Update` |
| GET | `/api/authorization/role-groups` | `Authorization.RoleGroup.List` |
| POST | `/api/authorization/role-groups` | `Authorization.RoleGroup.Create` |
| PUT | `/api/authorization/role-groups/{id}` | `Authorization.RoleGroup.Update` |
| GET | `/api/authorization/users/{userId}/assignment` | `Authorization.UserAssignment.Manage` |
| PUT | `/api/authorization/users/{userId}/assignment` | `Authorization.UserAssignment.Manage` |
| DELETE | `/api/authorization/users/{userId}/assignment` | `Authorization.UserAssignment.Manage` |

### Example request bodies

Create role:
```json
{
  "roleCode": "SALES_MANAGER",
  "roleName": "Sales Manager",
  "description": "Branch sales manager",
  "permissions": [
    { "permissionId": "<permission-guid>", "dataScope": "Branch" }
  ]
}
```

Create role group:
```json
{
  "groupCode": "SALES_AND_ACCOUNTS",
  "groupName": "Sales and Accounts",
  "roleIds": ["<sales-role-guid>", "<accounts-role-guid>"]
}
```

Assign exactly one direct role OR one role group:
```json
{ "roleId": "<role-guid>", "roleGroupId": null }
```
Or:
```json
{ "roleId": null, "roleGroupId": "<role-group-guid>" }
```

Role permission changes, role-group membership changes and user assignment changes write cache-invalidation outbox rows inside the same SQL transaction as the mutation. The hosted worker removes affected users' Redis snapshots. Do not manually mutate these tables in production; use the API/service transaction path or implement the same outbox pattern in your own application service.

## Server-side pagination (নতুন)

Authorization list API-গুলো এখন database-level pagination ব্যবহার করে। Query parameter:

- `pageNumber`: পৃষ্ঠা নম্বর (default 1)
- `pageSize`: প্রতি পৃষ্ঠায় record (default 10, maximum 100)
- `search`: RoleCode/RoleName/Description, GroupCode/GroupName, PermissionKey/Module/Resource/Action অথবা UserName-এ search
- `isActive`: `true` অথবা `false`; Role, RoleGroup এবং User list-এ প্রযোজ্য

উদাহরণ:

```http
GET /api/authorization/roles?pageNumber=1&pageSize=20&search=sales&isActive=true
GET /api/authorization/role-groups?pageNumber=2&pageSize=10&search=branch
GET /api/authorization/permissions?pageNumber=1&pageSize=50&search=Invoice
GET /api/authorization/users?pageNumber=1&pageSize=20&search=habib&isActive=true
```

Response envelope:

```json
{
  "items": [],
  "pageNumber": 1,
  "pageSize": 20,
  "totalCount": 125,
  "totalPages": 7,
  "hasPreviousPage": false,
  "hasNextPage": true
}
```

নতুন database হলে `001_Schema.sql` execute করো। আগের database থাকলে `003_ServerSidePagination_Indexes.sql` execute করো। SQL query-তে `OFFSET/FETCH` আছে; পুরো table frontend-এ load করা হয় না।

## Realtime SignalR (নতুন)

1. Role / RoleGroup / User assignment পরিবর্তন হলে SQL transaction-এর মধ্যে `OutboxEvents` লেখা হয় (আগের মতোই)।
2. Controller commit-এর পর `OutboxSignal.Notify()` call করে → `OutboxInvalidationWorker` সাথে সাথে জেগে ওঠে (৩ সেকেন্ড polling শুধু fallback)।
3. Worker Redis snapshot মুছে affected user-কে SignalR দিয়ে `permissionsChanged` পাঠায়। Angular `/api/auth/me` আবার call করে — menu, button, route guard সাথে সাথে বদলায়।
4. Admin-দের list screen refresh করতে `entityChanged` যায় (`roles`, `role-groups`, `users`)।
5. Hub শুধু notification channel। প্রতিটি REST request-এ server permission আবার যাচাই করে, তাই UI পুরোনো থাকলেও access বাড়ে না।
6. একাধিক server হলে Redis backplane (`AddStackExchangeRedis`) ব্যবহার হচ্ছে।


## ইউজার ম্যানেজমেন্ট, অডিট লগ ও HttpOnly কুকি (নতুন)

১. **আগে `Database/003_UserManagement_AuditLog.sql` একবার চালান।** এটি নতুন permission যোগ করে ও SYSTEM_ADMIN-কে দেয়।
২. ইউজার তৈরি, সক্রিয়/নিষ্ক্রিয়, পাসওয়ার্ড রিসেট ও মুছে ফেলা — প্রতিটির আলাদা permission আছে। নিজের অ্যাকাউন্ট মোছা বা নিষ্ক্রিয় করা যায় না।
৩. নিষ্ক্রিয়, মোছা বা পাসওয়ার্ড রিসেট করলে সব refresh token বাতিল হয় এবং SignalR `forceLogout` দিয়ে ইউজার সঙ্গে সঙ্গে লগআউট হয়ে যায়।
৪. প্রতিটি পরিবর্তন `AuthorizationAuditLogs`-এ লেখা হয়। লগইন সফল/ব্যর্থ ও লগআউটও লেখা হয়। অডিট স্ক্রিনে সার্চ, action ও তারিখ ফিল্টার আছে।
৫. Refresh token এখন শুধু HttpOnly কুকিতে থাকে (`erp_rt`, path `/api/auth`)। JSON উত্তরে শুধু access token আসে, তাই XSS হলেও refresh token চুরি করা যায় না।
৬. CSRF সুরক্ষা: SameSite কুকি + বাধ্যতামূলক `X-Requested-With` হেডার।

## Permission check-এ আর প্রতি request-এ DB নয় (নতুন)

- আগে প্রতিটি request-এ ৩টি SQL query চলত (ইউজার active কি না, snapshot-এর version, ABAC policy)। এখন সাধারণ অবস্থায় **০টি**।
- দুই স্তরের cache: ১) server-এর মেমোরি (১০ সেকেন্ড), ২) Redis (১০ মিনিট, সব server-এর জন্য এক)। মিস হলে তবেই DB, তাও প্রতি ইউজারে একবার (single-flight)।
- Snapshot-এ এখন `IsActive` আছে, তাই আলাদা "active কি না" query লাগে না।
- Cache পুরনো হয় না, কারণ পরিবর্তন হলেই outbox → worker → Redis key মোছে + Redis pub/sub দিয়ে **সব server**-এর মেমোরি-cache মোছে + SignalR দিয়ে ইউজারকে জানায়।
- Redis বন্ধ থাকলে DB থেকে পড়ে (ধীর কিন্তু সঠিক)। কঠোর মোড (`Authorization:Cache:Mode = Strict`) চাইলে প্রতি request-এ ১টি হালকা query চলে।

## Outbox আরও নির্ভরযোগ্য (নতুন)

১. **আগে `Database/004_Outbox_Reliability.sql` চালান**, তারপর নতুন backend চালু করুন।
২. ব্যর্থ ইভেন্ট আবার চেষ্টা হয় ক্রমবর্ধমান বিরতিতে (২, ৪, ৮… সেকেন্ড, সর্বোচ্চ ৫ মিনিট)। ৮ বারের পর সারিটি `FailedAt` দিয়ে dead letter হয় এবং Critical লগ পড়ে।
৩. একাধিক server থাকলে সারি "দখল" (claim) করা হয় (`UPDLOCK, READPAST` + lease), তাই একই ইভেন্ট সাধারণত একটি server-ই প্রসেস করে। server বন্ধ হলে lease শেষে অন্যটি ধরে।
৪. `forceLogout` ও `entityChanged` এখন outbox সারি, মূল পরিবর্তনের **একই SQL transaction-এ** লেখা হয়। commit-এর পর server বন্ধ হলেও এগুলো হারায় না।
৫. প্রসেস হওয়া সারি ৭ দিন পর এবং dead letter ৩০ দিন পর প্রতি ঘণ্টার job মুছে দেয়।
