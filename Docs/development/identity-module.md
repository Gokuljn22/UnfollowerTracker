# Identity Module — Implementation Record (first development slice)

- **Status:** IMPLEMENTED and tested locally (2026-12-10, prompt P-0010). Scope: **users CRUD, roles CRUD, authentication with JWT access + rotating refresh tokens.** Nothing else (no import, snapshots, billing, mobile) exists yet.
- **Authority:** the owner's instruction in P-0010 ("start development: role management CRUD, user management CRUD, JWT, required packages from nuget.org"). It is the first slice after the architecture phase; **ADRs remain Proposed** — this code follows them where possible and the deviations are listed in §4.

## 1. What exists
| Area | Detail |
|---|---|
| Solution | `backend/Unfollowers.sln`, `net10.0`, nullable + warnings-as-errors (`backend/Directory.Build.props`) |
| Projects | `BuildingBlocks/SharedKernel` (Result/Error, IClock) · `Modules/Identity/{Domain, Application, Infrastructure, Contracts}` · `Hosts/Api` · tests: `Modules/Identity/UnitTests`, `Architecture`, `Api.IntegrationTests` |
| Domain | `User`, `Role`, `UserRole`, `RefreshToken` (lockout, role assignment, token family/rotation state) |
| Application | `IAuthService`, `IUserService`, `IRoleService` + ports (`IUserRepository`, `IRoleRepository`, `IRefreshTokenRepository`, `IPasswordHasher`, `ITokenService`, `IUnitOfWork`), validation, `Result<T>` error codes |
| Infrastructure | EF Core 10 `IdentityDbContext` (schema `identity`), repositories, PBKDF2 hasher, ES256 JWT creation, idempotent seeder, migration `InitialIdentity` |
| API | Minimal-API endpoints under `/v1`, JWT bearer validation, `AdminOnly` policy, RFC 9457 problem details with stable `code`, global exception handler, auth rate limiting, health check, OpenAPI (Development) |

## 2. NuGet packages (all from nuget.org; vulnerability audit on, 0 known vulnerabilities at install)
| Project | Package | Version | Why |
|---|---|---|---|
| Infrastructure | Microsoft.EntityFrameworkCore.SqlServer | 10.0.16 | SQL Server persistence |
| Infrastructure | Microsoft.Extensions.Identity.Core | 10.0.16 | PBKDF2 `PasswordHasher` only (not ASP.NET Identity's user store) |
| Infrastructure | Microsoft.IdentityModel.JsonWebTokens | 8.25.0 | JWT creation (ES256) |
| Infrastructure | Microsoft.Extensions.Options.ConfigurationExtensions | 10.0.16 | Options binding |
| Infrastructure, Api | Microsoft.Bcl.Cryptography | 10.0.16 | **Pinned to patch a transitive high-severity advisory** (GHSA-jhxf-6qff-p2jg in 10.0.2) found by the NuGet audit |
| Application | Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.16 | DI registration extension |
| Api | Microsoft.AspNetCore.Authentication.JwtBearer | 10.0.16 | JWT validation |
| Api | Microsoft.AspNetCore.OpenApi | 10.0.16 | OpenAPI document |
| Api | Microsoft.EntityFrameworkCore.Design | 10.0.16 | Migrations tooling (design-time only) |
| Api | Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore | 10.0.16 | DB health check |
| Tests | xunit 2.9.3, Microsoft.NET.Test.Sdk, NSubstitute (unit project, currently unused), Microsoft.AspNetCore.Mvc.Testing 10.0.16, EF SqlServer (integration) | | testing |
| Tool | dotnet-ef 10.0.16 (local tool, `backend/dotnet-tools.json`) | | migrations |
Packages were pinned to the 10.0.x line to match `net10.0`; the first unpinned install had pulled 11.x packages. No MediatR/FluentValidation/Argon2 package was added (decisions D-10 still open).

## 3. API (v1) — full catalogue in [../api/overview.md](../api/overview.md)
Auth: `POST /v1/auth/{register,login,refresh,logout,change-password}`. Users: `GET /v1/users/me`; admin-only `GET/POST /v1/users`, `GET/PUT/DELETE /v1/users/{id}`, `PUT /v1/users/{id}/roles`. Roles (admin-only): `GET/POST /v1/roles`, `GET/PUT/DELETE /v1/roles/{id}`.

### Business rules implemented
- Email unique, case-insensitive; password ≥ 10 chars (max 128); generic login error (same for unknown user and wrong password, with equalised hashing time); lockout after 5 failures for 15 min.
- Registration gives the `User` role. System roles `Admin` and `User` cannot be renamed or deleted; a role in use cannot be deleted; role names unique case-insensitively.
- An admin cannot delete, disable or demote themself; the **last active Admin** cannot be deleted, disabled or demoted.
- Disabling a user revokes all their refresh tokens; deleting a user hard-deletes the user and tokens (no soft delete, ADR-0003); changing a password revokes all sessions.
- Access token: ES256 JWT, 15 min, claims `sub`, `jti`, `sid`, `role`; **no plan/entitlement claim**. Refresh token: 256-bit random, only SHA-256 hash stored, rotated on every use, reuse outside the replay window (or from another device) revokes the whole session family.
- Keyset pagination (`limit` ≤ 100, opaque cursor) on the user list.

## 4. Deviations and decisions taken (please review)
| # | Item | What I did | Why / status |
|---|---|---|---|
| 1 | **Roles/admin are not in the SRS** | Implemented RBAC with roles `Admin` and `User`; role/user management is Admin-only | Your request. SRS Q-22 (does an admin exist?) and §3 roles table need updating (SRS amendment) |
| 2 | Handlers vs services | Application uses one service per area (`AuthService`, `UserService`, `RoleService`) instead of one handler per use case with a decorator pipeline (ADR-0009 D2) | Smaller for a first slice; pipeline can be introduced when more modules exist. **Needs your confirmation** |
| 3 | Password hashing | PBKDF2 (ASP.NET Core hasher, rehash-on-login supported) behind `IPasswordHasher` | Argon2id is decision D-10/T2, still open; PBKDF2 is the documented fallback |
| 4 | Refresh replay tolerance | The design said "return the same successor again"; impossible when only hashes are stored. Implemented: inside 60 s from the **same device id**, issue a **new** successor and revoke the orphaned one | Correction to ADR-0009 D5 wording; **requires clients to send a stable `deviceId`** (without it, any reuse revokes the session) |
| 5 | Not yet implemented from ADR-0009 | `Idempotency-Key` handling, ETag, OpenAPI-generated client gate, session-revocation check on access tokens (a disabled user's access token stays valid ≤ 15 min), Argon2id, outbox/events, audit | Deferred; listed in §6 |
| 6 | Signing key | ES256 key from `Jwt:SigningKeyPem` (secret store); **ephemeral key only when `Jwt:AllowEphemeralKey=true`** (Development) — the app refuses to start without a key otherwise | Key management/rotation runbook still needed |
| 7 | Database | Development uses SQL Server **LocalDB** (`UnfollowersDev`), created by migrations on startup **only when `Identity:MigrateOnStartup=true`** (Development). Production must apply an idempotent script | Hosting is still undecided (Q-18). This is a development database, not a production schema |
| 8 | EF-generated FK indexes | `IX_RefreshToken_UserId`, `IX_UserRole_RoleId` exist (EF convention for FK columns); they back revoke/delete and role-use counts | Index-evidence rule: justify with measurement or drop at the next DB review (candidate I-6) |
| 9 | Registration | Open self-registration with email+password; no email verification, no CAPTCHA, no age gate | Q-1 (sign-in methods), Q-14 still open |

## 5. Configuration (no secrets in source)
| Key | Purpose |
|---|---|
| `ConnectionStrings:Identity` | SQL Server connection (Development: LocalDB in `appsettings.Development.json`) |
| `Jwt:SigningKeyPem` | ECDSA P-256 private key (PEM) — **secret store / user-secrets / environment, never committed** |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:AccessTokenMinutes`, `Jwt:KeyId` | token settings |
| `Identity:BootstrapAdmin:Email` / `:Password` | creates the first Admin **only if configured and no Admin exists**; set via user-secrets/environment, then remove |
| `Identity:MigrateOnStartup`, `Identity:SeedOnStartup` | startup behaviour |
| `RateLimiting:AuthPermitPerMinute` | per-IP limit on `/v1/auth/*` (read per request) |
Run locally: `cd backend/src/Hosts/Api; dotnet user-secrets init; dotnet user-secrets set "Identity:BootstrapAdmin:Email" "<email>"; dotnet user-secrets set "Identity:BootstrapAdmin:Password" "<password>"; dotnet run` (Development; HTTPS dev certificate may need `dotnet dev-certs https --trust`). *Run manually on 2026-12-11 (P-0011) against a local SQL Server 2022: database `UnfollowersDev` created by the migration, roles and bootstrap admin seeded, health/login/roles/me verified over HTTP. Connection string and admin credential are kept in user-secrets, not in the repository.*
Generate a key: `openssl ecparam -genkey -name prime256v1 -noout | openssl pkcs8 -topk8 -nocrypt` (or any tool producing a PKCS#8 EC P-256 PEM).

## 6. Test evidence (2026-12-10)
`dotnet test backend/Unfollowers.sln`: **44 passed, 0 failed** — 24 unit (auth, lockout, rotation, replay window, reuse revocation, last-admin and self-protection, keyset paging, role rules), 6 architecture (dependency rules as executable tests), 14 integration against a real SQL Server LocalDB database created per run and dropped afterwards (anonymous 401 / non-admin 403 / admin 200, register/login/me, problem-details codes, refresh rotation and theft detection, logout, tampered and `alg:none` tokens rejected, role CRUD with system-role protection, user CRUD incl. role grant taking effect at next login, paging, change-password, password stored as PBKDF2 hash, **429 rate limiting**). `dotnet list package --vulnerable`: none.
**Not covered:** performance/load, concurrency races on user/role edits (`RowVersion` columns exist but concurrent-update tests are not written), manual run of the host, Swagger/OpenAPI content checks, key rotation, mobile client, CI pipeline.

## 6b. Phase A changes so far (P-0014)
- **Startup privilege guard:** the API refuses to start if its database login is sysadmin, db_owner, db_ddladmin or has CONTROL SERVER (`Security:AllowPrivilegedLogin` exists for automated tests only and is logged loudly).
- **Separate migration login:** migrations use `ConnectionStrings:IdentityMigrations` (falls back to the runtime string with a warning); production applies an idempotent script.
- **Dependency governance:** central package versions (`Directory.Packages.props`), lock files, NuGet audit as errors, `.editorconfig` formatting gate; tests now **53**.
- **Run path changed:** after the logins are provisioned (deploy/environments/dev/sql/00-README.md) set both connection strings in user-secrets; the old `sa` secret no longer starts the API.

## 7. Next steps (need your direction)
Confirm deviations 1–2 and 4; decide Q-1/D-10; add `Idempotency-Key`, session-revocation check, audit events, account self-deletion; CI workflow; then the next module (Relationships/Imports) per the approved slice order.
