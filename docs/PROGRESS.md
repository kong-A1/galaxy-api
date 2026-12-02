# galaxy-api progress

Last updated: 2026-11-29

Branch and pull request status below is as of this date. Check git and GitHub again.

## Current status

- PRs #1–#19 are merged.
- Branch `feat/auth-login` (login, refresh and logout) was created from `main` after the Master menu API (PR #21) and the menu migration were merged; the migration and the `menu:*` permissions are applied to `galaxy_dev`. A pull request into `main` is to be opened from it; check its state on GitHub.
- An earlier attempt with `Result<T>` was dropped at the user's request because it was hard to follow. It is kept only on the local machine (branch `backup/error-handling-refactor` and a git stash) and is not used.
- **Next task:** enforce authentication (`[Authorize]` and permission checks on every endpoint, remove the Development-only `MapControllers()`), then the "my menus" endpoint, change/reset password, and a seeded first login user.

## Decisions (current)

- New database design; the old Laravel schema is not reused. This means data must be migrated (ETL) and customers switched over one at a time.
- **Each customer has its own API and its own database** (one repo, many deployments). **There is no central database** and no code that picks a database per request.
  - No customer-specific conditions in code. Differences live in config or data.
  - When JWT is added, each customer needs its own signing key, and `issuer` and `audience` must be validated.
  - The Control DB idea and using `tenant_id` in the JWT to choose a database are **cancelled**.
- Structure is Controller + Service + DTO, following the conventions in `CLAUDE.md`.
- **Test layout** (decided 2026-11-29, built): the app stays at the repo root and tests are in `tests/galaxy-api.Tests`; the app project excludes `tests/**`. The earlier plan to move the app into `src/` was dropped by the user. Tests use a local PostgreSQL database `galaxy_test` (Docker/Testcontainers not used).
- **Route style (all topics):** URLs use nouns and the HTTP method states the action: `GET /roles`, `POST /roles`, `GET`/`PUT`/`DELETE /roles/{id}`. No `list` or `create` words in URLs. `POST /roles` creates **one** item; creating several at once uses `POST /roles/batch` with `{ "roles": [...] }` (changed 2026-11-29 at the user's request; batch used to be `POST /roles`).
- Single items are looked up by `id` (`/roles/{id}`), not by `code`. The user considered `code` and chose `id` because the URL stays stable and codes can be reused after a soft delete. Neither replaces permission checks.
- **Names in two languages:** `roles` and `permissions` have `name_th` (required) and `name_en` (optional). The role API fields are `nameTh` and `nameEn`; a blank `nameEn` is saved as `null`. There is no permission API yet.
  - On 2026-11-29 all earlier migrations were **squashed** so that database column order matches the design spreadsheet (a column added later always goes to the end of a PostgreSQL table). This was acceptable only because there is no production database. The migrations are now `Initial` and `AddUsersEmailLowerIndex`.
  - `AddUsersEmailLowerIndex` holds hand-written SQL for the unique `lower(email)` index, which EF cannot generate. The user approved this exception to the "never edit migrations by hand" rule. **Keep this SQL if migrations are ever regenerated.**
  - Do not squash again once any real database exists. Another machine with the old history must drop and recreate its database.
  - `master_menus.name_en` is optional and `route` is unique among menus that are not deleted (migration `MenuNameEnOptionalAndUniqueRoute`).
- **Listing roles:** `GET /roles?q=...&isActive=...&page=...&pageSize=...`. `q` (trimmed, at most 50 characters) matches any part of `code`, `nameTh` or `nameEn`, ignoring letter case (PostgreSQL `ILIKE`); `%` and `_` are searched literally. `isActive` filters by status; leaving it out returns all. `meta.total` counts only matching roles. Results are ordered by `code`. A contains search cannot use an index; fine for `roles`.
- Batch creation (`POST /roles/batch`) is all or nothing. Single creation uses the same rules and the same service code: 1–50 roles per request, no repeated codes within a request, and a code that already exists returns `409` listing the duplicates.
- The create request accepts only `code`, `nameTh` and `nameEn`. `isActive` and `isSuperAdmin` were removed for now ("option A"). Do not let callers set `is_super_admin` or `is_system`.
- **Updating a role (`PUT /roles/{id}`):** the request replaces `nameTh`, `nameEn` and `isActive`. `nameTh` and `isActive` are required (`isActive` is `bool?` with `[Required]`, so leaving it out is a `400` instead of disabling the role). Leaving out `nameEn` clears it. `code`, `isSuperAdmin` and `isSystem` cannot be changed. A system role cannot be edited, and a super admin role cannot be disabled. This second rule is a simple safeguard until user management exists; it does not yet guarantee that an active super admin **user** exists.
  - Status codes: `200` updated, `404` not found, `409` for both rule violations.
- **API responses** (decided 2026-11-29, built):
  - Success `{ status, message, description?, data, meta? }`; errors `{ status, code, message, description?, errors?, traceId }`. `ProblemDetails` is no longer returned.
  - `code` values are shared by all topics (for example `NOT_FOUND`), and the message names the topic ("ไม่พบบทบาท" / "Role not found"), following common public API practice. Codes: `BAD_REQUEST`, `VALIDATION_FAILED`, `UNAUTHORIZED`, `FORBIDDEN`, `NOT_FOUND`, `METHOD_NOT_ALLOWED`, `ALREADY_EXISTS`, `SYSTEM_PROTECTED`, `SUPER_ADMIN_PROTECTED`, `IN_USE`, `UNSUPPORTED_MEDIA_TYPE`, `TOO_MANY_REQUESTS`, `INTERNAL_ERROR`.
  - Language by `Accept-Language`: `th` (default, also used for unsupported languages) or `en`. Success and error messages, validation messages and field names are all translated. Swagger has a language selector.
  - `DELETE` returns `200` with `data` = the deleted item as it was before deletion (no longer `204`; changed from `data: null` on 2026-11-29 at the user's request). `POST` returns `201`.
  - `GET /roles` is paged: `page` (default 1, 1–100000) and `pageSize` (default 10, 1–100); `meta` is `{ page, pageSize, total }`, where `total` counts all roles.
  - `500` does not reveal exception details, even in Development; the full exception is logged with the `traceId`.
  - Services still return enums; `Result<T>`, repositories, MediatR and base services are not used.
- **Role business-rule failures return `409`** (decided 2026-11-29): the request is valid but conflicts with the state of the data. `400` is for request validation errors.
- **Deleting a role (`DELETE /roles/{id}`):** soft delete through the interceptor; returns `200` with the deleted role in `data`. A missing or already deleted role returns `404`. System roles, super admin roles, and roles still assigned to a user who is not soft deleted return `409`. Rows in `user_roles` and `permission_role` are kept. Do not use `ExecuteDeleteAsync`, which bypasses the interceptor. The check for assigned users and the delete are separate steps, so a user assigned at the same moment is not guarded against; revisit when the role assignment API is built.
- Role codes accept only `a-z`, `0-9` and `_` (enforced by the API, not by the database). The design spreadsheet still shows an uppercase example (`ADMIN`).
- DTOs may be grouped by topic in one file (for example, all role request classes in `Dtos/Requests/RoleRequest.cs`).
- All columns have database comments through `HasComment()`. Making this a rule for new columns was proposed but not confirmed.
- A user can have several roles, and permissions are combined (union). `is_super_admin` skips permission checks, and at least one active super admin must always exist. Roles with `is_system` cannot be edited or deleted from the UI.
- Menus: a menu is visible if the user has at least one of its linked permissions. A menu with no linked permission is visible to super admins only. Maximum depth is 2.
- **User API** (decided 2026-11-29, built): `GET /users?q=&isActive=&page=&pageSize=` (q on name and email), `GET /users/{id}`, `POST /users`, `PUT /users/{id}`, `DELETE /users/{id}` (soft delete, returns the deleted user in `data`).
  - `POST` takes `name`, `email`, `password` (8–128 characters) and `roleIds`; the user is created active with `mustChangePassword = true`. Passwords are hashed with ASP.NET Core Identity `PasswordHasher` (PBKDF2). `PUT` replaces `name`, `email`, `isActive` and the full `roleIds` set; it cannot change the password. Rows in `user_roles` for roles that are already deleted are left untouched.
  - Responses never contain `password_hash`. Each user includes its roles that are not deleted (`id`, `code`, `nameTh`, `nameEn`, `isActive`, `isSuperAdmin`).
  - Emails are trimmed and unique ignoring letter case among users that are not deleted (`ux_users_email_lower`); a duplicate returns `409 ALREADY_EXISTS`. Unknown or deleted role ids return `400 VALIDATION_FAILED` with `errors.RoleIds` ("ไม่พบบทบาท: id").
  - The system user is invisible to the API: not listed and `404` on get, update and delete. Its email cannot be reused.
  - **At least one active super admin user must remain:** disabling, deleting or removing the super admin role from the last one returns `409 LAST_SUPER_ADMIN`. An active super admin user is a user that is active, not deleted, not the system user, and holds an active super admin role that is not deleted. Two requests at the same moment are not guarded against.
- **Names are camelCase everywhere** (decided 2026-11-29 at the user's request, for every endpoint with `q`): Swagger shows query parameters as `q`, `isActive`, `module`, `page`, `pageSize` (other casing is still accepted), and `errors` keys are `nameTh`, `roles[0].code`, `roleIds` and so on instead of the C# names. Type errors in a JSON body still use JSON paths such as `$.isActive`.
- **Service results and errors** (decided and built 2026-12-02): `Dtos/Common/ErrorStatus.cs` lists every error once (code + HTTP status) and replaces `ErrorCodes`. `ExceptionHandlers/ErrorHandling.cs` (a singleton, because the `500` handler is one) builds every error response, so the `traceId` and message logic exist once instead of four times. Services return `ServiceResult<T>` by plain `return data;` or `return ErrorStatus.X;` (implicit conversions; no `Ok`/`Fail` in services); `ApiController.Respond` decides the response. `[ApiErrors]` now takes `nameof(ErrorStatus.X)` because attributes only accept constants. The old `Create/Update/Delete...Status` enums, `RolesResult.cs`, `UsersResult.cs`, `ErrorCodes.cs`, `StatusOf`, `SuccessCreated` and every `Fail*` helper were removed (`Fail(ErrorStatus)` remains for controllers). A new error needs its line in `ErrorStatus` and translations in both `.resx` files; tests check uniqueness, the 4xx/5xx range and translations. API responses did not change.
- **Permission API** (decided 2026-11-29, built): permissions are added or removed **only through seed data**, because their codes are checked in code. `GET /permissions?q=&module=&isActive=&page=&pageSize=` (q on code and names, `module` exact, ordered by module then code), `GET /permissions/{id}`, `PUT /permissions/{id}` (only `nameTh`, `nameEn`, `description`, `isActive`). There is no `POST` or `DELETE` (`405`).
  - `PUT /roles/{id}/permissions` with `{ "permissionIds": [...] }` replaces the role's permissions (repeated ids are ignored; unknown ids return `400` with `errors.PermissionIds`; a system role returns `409 SYSTEM_PROTECTED`). `GET /roles/{id}` now also returns `permissions`; the list endpoint does not.
- **Master menu API** (built in `feat/menus-api`, routes under `/master-menus`): `GET /master-menus` as a tree (children in `children`, ordered by `sortOrder` then `code`), `GET /master-menus/{id}`, `POST`, `PUT` (replaces everything, including `isActive` and `permissionIds`), `DELETE` (soft delete, returns the deleted menu). `code` unique with the same format as role codes; at most two levels (the parent must be a top-level menu and a menu with children cannot become a child) with errors on `parentId`; a menu with children cannot be deleted (`409 IN_USE`); unknown `permissionIds` return `400`; duplicate `code` or `route` return `409` with the value in `description`. New permissions `menu:read/create/update/delete` come from the seed. A "my menus" endpoint (filtered by the user's permissions) waits for authentication.
- **Authentication** (built in `feat/auth-login`, routes under `/auth`, not enforced on other endpoints yet): `POST /auth/login` (email is case-insensitive; response has `accessToken`, `refreshToken`, `expiresIn` in seconds and `user`), `POST /auth/refresh` (a refresh token works once and is rotated; reusing an old one revokes the whole login family), `POST /auth/logout` (revokes the family; always `200`, even for an unknown token). Settings are in `appsettings.json` section `Jwt` (access 15 minutes, refresh 7 days, lock after 5 wrong passwords for 15 minutes); the signing key `Jwt:Key` (at least 32 characters) must be in User Secrets or an environment variable and is never committed. The access token (HMAC-SHA256) carries `sub`, `email`, `name`, `jti`, `role`, `permission` and `super_admin`; the refresh token is 256 random bits and only its SHA-256 hash is stored. New errors: `INVALID_CREDENTIALS` (401, also for unknown email and inactive users), `SESSION_EXPIRED` (401), `ACCOUNT_LOCKED` (423, chosen to differ from 401; can be changed in `ErrorStatus`). Permissions in the token are loaded at login and refresh, so a role change takes effect within 15 minutes.
- **Seed data** (decided 2026-11-29, built): `dotnet run -- seed` (or `dotnet galaxy-api.dll seed` after deploy) runs after `dotnet ef database update` and adds only missing rows; ids come from the database. The user chose this over `HasData` because they wanted generated ids.
  - System user: email `system@galaxy.local`, name `System`, `is_active = false`, `password_hash = "!"` (never a valid hash). It has **no fixed UUID**; code that needs it must look it up by email. (An earlier note said it would have a fixed UUID; that is replaced.)
  - Role `superadmin`: `is_super_admin` and `is_system` true, created by the system user. If a role with that code already exists it is left as is.
  - Permissions: `role:read/create/update/delete`, `user:read/create/update/delete`, `permission:read/update` (10). Add new ones in `SeedData.Permissions` whenever an API is added.
  - No login user is seeded yet; create one with `POST /users` (it must change the password on first login, but no endpoint for that exists yet).
- `users` are soft deleted, and anonymized when personal data must be removed.

## Done

- 10 database tables: `users`, `roles`, `permissions`, `user_roles`, `permission_role`, `master_menus`, `menu_permissions`, `refresh_tokens`, `password_reset_tokens`, `audit_logs` (created by the `Initial` migration; all migrations are applied to `galaxy_dev`)
- `AuditInterceptor` (timestamps, `*_by`, soft delete)
- Structure refactor to match the conventions
- List roles, `GET /roles` (merged in PR #5)
- Batch role creation, `POST /roles`
- Get one role, `GET /roles/{id}` (merged in PR #8)
- Two-language names in code and database (merged in PR #9); `dotnet build` passes with no warnings.
- Update a role, `PUT /roles/{id}` (merged in PR #10)
- Delete a role, `DELETE /roles/{id}` (merged in PR #11)
- Response shape, error codes, Thai/English messages, paging, central `500` and empty-body error handling, Swagger error examples (branch `feat/error-handling`)
- Create one role `POST /roles` and batch `POST /roles/batch` (merged in PR #13)
- Search roles `GET /roles?q=&isActive=` (branch `feat/search-roles`)
- Column comments on all tables (now part of `Initial`)

## Tested / not tested

- Tested against `galaxy_dev` inside a rolled-back transaction: role soft delete, timestamp updates, a tracked `permission_role` row is not deleted, and a duplicate email that differs only in letter case is rejected.
- Verified against `galaxy_dev` over HTTP: creating two roles returns `201` with database-generated ids; `isSuperAdmin: true` in the request is ignored; repeated codes in one request return `400`; one new plus one existing code returns `409` and the new one is not saved; the list returns the created roles.
- `galaxy_dev` was recreated on 2026-11-29, so earlier test roles are gone and the tables started empty. The unexplained `isActive: false` seen on two old test roles was never diagnosed; watch for it.
- Squash check: the SQL of the old migrations and the new ones was compared. Columns (types, defaults, nullability), constraints, indexes and comments match, the EF model snapshot is identical, and column order from the SQL matches the spreadsheet. The database was not inspected with a database client. After recreating, `GET /roles` returned `200` with `[]`.
- Two-language names were checked over HTTP on the recreated database: `GET /roles` and `GET /roles/{id}` return `nameTh` and `nameEn` (three roles saved with both names, Thai text intact); a request without `nameTh` returns `400`.
- **Not tested:** creating a role without `nameEn` (expected `201` with `nameEn: null`).
- `galaxy_dev` currently has the test roles `admin`, `staff` and `superadmin`; `test` was soft deleted during delete testing. `superadmin` has `is_super_admin = true` and `is_system = true`; the API only reads these columns, so they were changed directly in the database.
- `PUT /roles/{id}`: on 2026-11-29 the user tested these cases in Swagger and reported that all passed: update names; omit `nameEn`; omit `isActive`; unknown id; edit a system role; disable a super admin. The individual responses were not reviewed by the assistant. An earlier `200` on the system role case happened while `is_system` had been set to `false` in the database.
- `DELETE /roles/{id}`: on 2026-11-29 the user ran the test steps and reported that they passed. The assistant confirmed afterwards that the running API exposes `DELETE`, the `test` role is gone from `GET /roles`, `GET /roles/{id}` for it returns `404`, and `superadmin` still exists. The assistant did not see the individual responses or the database row, and it was not stated whether deleting a super admin role that is not a system role was tried.
- `feat/error-handling`, checked on 2026-11-29 against `galaxy_dev` over HTTP in both languages: list with paging and `meta`, invalid `page`/`pageSize`, get by id, `404`, validation `400` (missing fields, too long, wrong code format, empty list, null item, repeated codes, bad JSON, wrong type, no body), `409` duplicate code and system role on update and delete, unknown URL `404`, `405`, `415`, and `500` (by pointing the app at an unreachable database for the test only). With test roles `test_refactor_a` and `test_refactor_b`: create (`201`, names trimmed, blank `nameEn` saved as `null`), update (`200`), clearing `nameEn`, delete (`200`, soft delete confirmed by the SQL `UPDATE ... deleted_at`), delete again and get after delete (`404`). The two test roles remain soft deleted in `galaxy_dev`.
- `feat/create-single-role`, checked on 2026-11-29 against `galaxy_dev`: `POST /roles` creates one role (`201`, names trimmed, missing `nameEn` is `null`), a duplicate code returns `409`, the old list body returns `400`; `POST /roles/batch` creates two roles and still returns `409`/`400` as before. The four test roles (`test_single`, `test_single_b`, `test_batch_a`, `test_batch_b`) were soft deleted afterwards.
- `feat/search-roles`, checked on 2026-11-29 against `galaxy_dev` (roles `admin`, `staff`, `superadmin`): `q` on code, Thai name and English name, letter case, trimming, `_` and `%` searched literally, no match, `isActive=true/false`, combined with paging (`total` counts matches), `q` over 50 characters and `isActive=abc` return `400`. Read-only; no data changed.
- **Not tested:** `SUPER_ADMIN_PROTECTED` and `IN_USE`, which need data changed directly in the database. The Swagger page was checked through the OpenAPI document, not viewed in a browser.
- Earlier HTTP results were recorded when the field was `name`.
- **All results below were recorded on the database before it was recreated.**
- `GET /roles/{id}` was verified against `galaxy_dev`: both existing ids return `200`, an unknown id returns `404`, and a non-GUID value returns `404`. A soft-deleted role has not been tested.
- Not verified against a real database: other validation cases (they were tested only with a simulated database), list ordering with more varied data, and hiding soft-deleted roles through the HTTP endpoint.
- Before the squash, the comment migration SQL was checked: only `COMMENT ON` statements plus migration history, covering every column. The comments were not viewed in a database client afterwards.
- Not tested: deleting a user that has related data against a real database, and `*_by` values with a real user.
- **Automated tests** (`dotnet test tests/galaxy-api.Tests`, 56 tests including 4 for the seed command, all passing on 2026-11-29, also when run twice in a row): every `ErrorCodes`/`MessageKeys` name has a Thai and English translation and no translation is unused; Role API over HTTP against `galaxy_test`: list, paging, search and filter (including `_` and `%` literal), invalid query, create (trim, blank `nameEn`, ignored `isSuperAdmin`/`isSystem`, duplicate, reuse of a soft-deleted code, validation, English messages), batch (all created, all or nothing, validation), get by id, update (including `SYSTEM_PROTECTED`, `SUPER_ADMIN_PROTECTED`, renaming a super admin role), delete (soft delete checked in the database, `SYSTEM_PROTECTED`, `SUPER_ADMIN_PROTECTED`, `IN_USE`, user already soft deleted), unknown URL, `405`, `415`. `galaxy_dev` was not changed by the tests. The safety check refusing a database not ending in `_test` was confirmed.
- Seed on `galaxy_dev` (2026-11-29): the first run created the system user and the 4 permissions and kept the existing `superadmin` role; the second run created nothing. The existing `superadmin` role was created by hand earlier, so its `created_by` is empty.
- `feat/users-api` (2026-11-29): `dotnet test` 82 tests pass, including 26 User API tests (create, hashing verified with the hasher, email case and reuse after delete, system user email, unknown and deleted roles, validation, list hiding the system user with search, filter and paging, deleted roles hidden, update with role replacement, own email, another user's email, system user `404`, missing `isActive`, the three `LAST_SUPER_ADMIN` cases and the allowed case, soft delete, and a deleted user no longer blocking role delete). On `galaxy_dev` only read-only calls were made.
- `feat/permissions-api` (2026-11-29): `dotnet test` 97 tests pass (tests updated to camelCase `errors` keys; they caught that the batch `Validate()` still used `Roles`, now fixed), including 15 for permissions (list order, search, module filter, get, update, 404, validation, `405` for create/delete, replacing role permissions, unknown permission leaves data unchanged, system role, unknown role). Seed on `galaxy_dev` added the 6 new permissions; other calls were read-only.
- `refactor/service-result` (2026-12-02): `dotnet test` 99 tests pass. Responses were compared with `main` on 27 requests that cannot write data (reads, not found, validation, system role, duplicate code, wrong method), run against `galaxy_dev` with both builds: status codes and bodies were identical. `500` was checked in both languages by pointing the app at an unreachable database for the test only (the error is logged with its `traceId`), and the Swagger error examples of all 16 endpoints were checked. A first attempt crashed at startup because a singleton handler used a scoped service; fixed by making `ErrorHandling` a singleton. An earlier comparison attempt was invalid: it sent a create that succeeded because `galaxy_dev` no longer had the `admin` role; that stray role was soft deleted. `galaxy_dev` seems to have been recreated since 2026-11-29 (the `superadmin` id is different and `admin`/`staff` are gone).
- `feat/menus-schema` (2026-12-02): migration SQL reviewed (no `DROP`: `ALTER COLUMN name_en DROP NOT NULL`, a unique index on `route` for menus that are not deleted, and two column comments). `dotnet test` 104 tests pass on `galaxy_test`, including 5 new schema tests (English name optional, `is_active = false` stored, duplicate route rejected, several menus without a route allowed, route reusable after a soft delete). Not applied to `galaxy_dev` yet.
- `feat/menus-api` (2026-12-02): `dotnet test` 114 tests pass on `galaxy_test`, including 10 new API tests (create with permissions, tree order, duplicate code and route, invalid parent or permission, validation errors, update replaces everything, parent rules on update, delete with children then reuse of the code, unknown id). The existing search test `q=VIEW` now expects 4 because `menu:read` is named "View menus". Not run against `galaxy_dev` (migration not applied there) and Swagger was not viewed in a browser.
- Not covered by tests: `500` (checked manually earlier), Swagger output.
- `feat/auth-login` (2026-12-02): `dotnet test` 127 tests pass on `galaxy_test`, including new tests for token creation (3), login (5), refresh (4) and logout (1): token claims and signature, only the refresh hash stored, same answer for unknown email / wrong password / inactive user, lock after 5 wrong passwords and unlock after the time passes, rotation, reuse revoking the family, expired or unknown token. Not tested: against `galaxy_dev` (no login user there yet), two refresh requests at the same moment (the update is conditional on `revoked_at IS NULL`, but no concurrent test was run), clock changes, Swagger in a browser.

## Remaining work (proposed order)

1. ~~Set up the test layout and start writing tests~~ (done on `feat/test-setup`).
2. ~~Seed data~~ (done on `feat/seed-data`).
3. Enforce authentication: `[Authorize]` and permission checks (the access token already carries `permission` and `super_admin` claims), remove the Development-only condition around `MapControllers()`, add `Fail*` methods for specific `401` causes, a "my menus" endpoint, and password change/reset.
4. Per-customer deployment steps (config, migrations, CI/CD)
5. Later: other CRUD, background jobs, integrations, point and tier engine, data migration and cutover

**Waiting for the user to confirm:** a note from an earlier session (October 2026) gives the order Database → Auth → User/Role/Permission → connect CMS → Test/CI/CD → Deploy → LINE. That **puts Auth before the Role API**, unlike the list above, which starts with the Role API. Which one to follow has not been discussed.

## Open items

- `RoleService` read queries now select every column and map in memory (through a `ToResponse` helper), because EF cannot translate the helper. Fine for `roles`; revisit for large tables.
- Swagger shows `200` for `POST /roles` although it returns `201`. Swagger `400` examples show only the first field rule and do not go inside lists.
- `[ApiErrors]` on each endpoint must be kept in sync with the errors the code returns.
- The create response has no `Location` header any more.
- `is_active` on `users`, `roles` and `permissions` now uses `HasSentinel(true)`, which fixes a hidden bug: inserting a row with `is_active = false` used to store `true`. Other boolean columns with a `false` default are not affected.
- No endpoint to change or reset a password yet; it comes with authentication.
- `galaxy-api.http` still calls the removed `/weatherforecast` endpoint.
- Index on `users.is_active`
- Delete rules and `audit_logs` writing are not fully implemented in code, and database permissions do not yet make `audit_logs` append-only.
- `audit_logs.platform_actor_id` and `actor_type = 'platform'` were meant for the cancelled central database and need review.
- No job cleans up expired tokens yet.
- The design spreadsheet `Galaxy_Database_Schema_Template_v2.xlsx` is at the repo root on the local machine and is **not committed**. Its Control DB sheets are outdated. The file without `_v2` is an old version. Its `roles` and `permissions` sheets were updated with `name_th` and `name_en` on 2026-11-29.
- VS Code go-to-definition is broken (2026-11-26): C# Dev Kit 3.40.215 failed to open the multi-folder workspace (`SolutionData service` error). Version 11.11.115 was installed, but the result after restarting VS Code has not been confirmed. The user parked this. Do not add a `.sln` next to `galaxy-api.csproj` without agreement. VS Code may not show the test project until it is opened or a solution exists; `dotnet test` works without it.

## Setting up a new machine

1. Install .NET SDK 10 and PostgreSQL, then create the `galaxy_dev` database.
2. Install `dotnet-ef`.
3. `dotnet user-secrets set "ConnectionStrings:Default" "<connection string>"`
   and the JWT signing key (at least 32 characters, different per machine): `dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 48)"`
4. `dotnet ef database update`
5. `dotnet run --launch-profile http -- seed`
