# Phase A — Pre-Implementation Package (execution readiness)

- **Status:** PRESENTED before implementation, as the owner required (P-0014, 2026-12-11). Implementation proceeds **only** within the approved Phase A scope ([phase-a-implementation-plan.md](phase-a-implementation-plan.md)) and **not** into Relationships, Imports or Mobile.
- **Owner decisions applied:** see [decision-register.md §7](../architecture/decision-register.md). Conditions → where satisfied: §8 below.

## 0. Progress (updated undefined)
**Steps 0, 1 (code) and 2 are DONE; implementation is paused at Checkpoint 1.** Evidence: 53 tests green, 0 warnings, 0 vulnerable packages, format gate clean, lock files committed (9), migration script idempotent, guard verified on the real server. Waiting for: your review, running scripts 01 to 03, repository-platform confirmation, approval to continue with A3.

## 1. Exact implementation sequence
| Step | Work | Needs owner action? | Review checkpoint |
|---|---|---|---|
| **0** | Backup of `backend/` outside the repo (done); decision records, ADR-0014/15/16 (Proposed), release-blocker list, security docs; SQL scripts prepared **and tested on a disposable LocalDB instance** | — | — |
| **1 = A1 (code)** | Startup guard (fail if login is sysadmin / db_owner / db_ddladmin / has CONTROL SERVER), separate migrator connection string, migration runner, test overrides | **You run scripts 01 → 03** to provision logins, then change user-secrets (§6) | — |
| **2 = A2** | Central package management + lock files, `.editorconfig` (formatting gate), `ci.yml`, `dependabot.yml`, test connection from env var; every CI command proven locally | none (repo platform confirmation pending; **no `git init`, no remote**) | **Checkpoint 1 (owner review) — implementation pauses here** |
| 3 = A3 | `Session` table, revocation, session endpoints, key-rotation overlap | after cp1; run `02` is not needed | |
| 4 = A4 | `AuditEntry` + port + events | **run script 02** after the migration | |
| 5 = A5 | Idempotency | — | **Checkpoint 2** |
| 6 = A6 | Account deletion + ledger | run script 02 again | |
| 7 = A7 | OpenAPI export, drift gate, sandbox type generation | — | |
| 8 = A8 | Docs/ADR/test-evidence close-out | — | **Checkpoint 3** |
**This session's scope:** Steps 0, 1 (code side) and 2 — then stop at Checkpoint 1.

## 2. Files and database objects expected to change
| Step | Files (new = N, edited = E) | Database objects |
|---|---|---|
| 0 | N: `deploy/environments/dev/sql/{00-README.md,01,02,03,99}`; docs, ADRs | none |
| 1 | E: `Program.cs`, `Identity.Infrastructure/DependencyInjection.cs`, `appsettings*.json`, `ApiFactory.cs`; N: `Persistence/DatabaseSecurityGuard.cs`, `Persistence/IdentityMigrator.cs`; tests N: guard + migrator tests | none (permissions only via your scripts) |
| 2 | N: `backend/Directory.Packages.props`, `backend/.editorconfig`, `packages.lock.json` per project, `.github/workflows/ci.yml`, `.github/dependabot.yml`; E: all `*.csproj` (versions removed to central file); source formatting normalised by `dotnet format` | none |
| 3 | Domain/Application/Infrastructure/Api (sessions); tests | Migration `A3_AddSessions`: table `identity.Session`; FK `RefreshToken.SessionId → Session`; backfill |
| 4 | audit port/entity/events | `identity.AuditEntry` (migration `A4`) + script 02 |
| 5 | filter, store, config | `identity.IdempotencyRecord` (`A5`) |
| 6 | deletion service/endpoints | `identity.DeletionRequest` (`A6`) |
| 7 | `backend/openapi/v1.json`, Api metadata, CI job | none |

## 3. Packages and infrastructure
| Step | Additional NuGet packages | Other tools / infrastructure |
|---|---|---|
| 1, 2 | **none new** (package *management* changes only) | GitHub Actions + Dependabot **files** (no remote created); CI runs `dotnet format`, `dotnet list package --vulnerable`, gitleaks, SQL Server 2022 service container **in CI only** |
| 3 | `Microsoft.Extensions.Caching.Memory` 10.0.x (session cache) | — |
| 7 | `Microsoft.Extensions.ApiDescription.Server` 10.0.x | `openapi-typescript`/`openapi-fetch` (npm) **in a sandbox only**; OpenAPI diff tool in CI only |
No MediatR, FluentValidation, Argon2 or other D-10-gated packages.

## 4. Migration and rollback procedures (confirmed)
| Aspect | Procedure |
|---|---|
| Migration style | expand → backfill → contract; one concern per migration (A3, A4, A5, A6); reviewed as generated SQL; idempotent script produced in CI and applied to an empty DB and to the previous-schema DB |
| Who applies | Development: the **migrator** login (startup migrate only in Development). Production: explicit deployment step with the migrator; never at app start |
| Backup point | A copy of the source tree exists (outside the repo); before A3 I will ask you to take a database backup of `UnfollowersDev` (command provided) |
| Rollback per step | A1: restore previous user-secrets, script 99. A2: delete workflow/props files. A3–A6: feature flag off (`Identity:SessionChecks`, `Idempotency:Mode`, `Identity:SelfDeletion`) and EF `Down` (dev) / forward-fix + restore (production). A7: revert spec file |
| Irreversible | a completed account deletion (by design) |

## 5. Security-sensitive scripts **you must run manually** (administrator, Windows authentication — no `sa` password needed or wanted)
| Script | Purpose | When | Tested |
|---|---|---|---|
| `01-provision-logins.sql` | creates `unfollowers_app` and `unfollowers_migrator`, grants/denies | before switching the API to the new logins | ✔ on throw-away LocalDB, run twice (idempotent) |
| `02-post-migration-grants.sql` | denies the API login `UPDATE/DELETE` on `AuditEntry`; denies `DELETE` on `DeletionRequest` | after migrations A4 and A6 | ✔ |
| `03-verify.sql` | read-only; prints OK/FAIL for each permission | after 01 and 02 | ✔ (11 checks pass) |
| `99-rollback-drop-logins.sql` | removes the principals only | to undo | ✔ |
Your instructions: `deploy/environments/dev/sql/00-README.md` (generate passwords locally, pass as sqlcmd variables, store only in user-secrets, rotate `sa`, credential recovery table). **The scripts contain no passwords or credentials; I never need them.** Testing found and fixed two defects in my first draft (a `DENY CONTROL` that blocked all DML, and an invalid `DENY CREATE DATABASE`) — which is why scripts are tested before you run them.
**Not verifiable by me:** a real SQL-authentication connection by these logins on your server (LocalDB has no SQL logins); script 03 and the API's startup guard are your confirmation.

## 6. Cut-over from `sa` (what changes for you after running the scripts)
1. Run 01 → set the two connection strings in user-secrets (README steps) → run 03.
2. Start the API: the new guard requires the login to be non-privileged; **until you cut over, the current `sa` secret will make the API refuse to start** (intended; override only for tests via `Security:AllowPrivilegedLogin=true`, which is never set in non-test configuration and is logged loudly if enabled).
3. Rotate `sa`.
4. Migrations now run with `ConnectionStrings:IdentityMigrations` (migrator).

## 7. Open items affecting Phase A
- Repository platform: GitHub Actions is the direction; **repo creation/`git init` awaits your explicit approval** — until then CI files exist but cannot run remotely. Local equivalents of every CI step are executed and reported.
- D-09 remains open: audit/idempotency tables are **provisional** ([ADR-0014](../adr/0014-idempotency-key-design.md), [security/audit-trail.md](../security/audit-trail.md)).
- Consent/age gate: deferred, tracked in [release-blockers.md](release-blockers.md).

## 8. Owner conditions → where satisfied
| # | Condition | Satisfied in |
|---|---|---|
| 1 | Provisional storage + how to move it, D-09 not approved | ADR-0014 §6, ADR-0012 note, decision register |
| 2 | Two logins; API login no DDL/audit modification; startup fails on sysadmin; manual admin script; no credentials anywhere; rotation/recovery | §5–6, `deploy/.../sql/*`, guard (Step 1), `security/audit-trail.md` |
| 3 | GitHub Actions direction; no repo init; CI covers build/format/tests/scans/OpenAPI/migrations | Step 2, ci.yml |
| 4 | Session design & tests (revoked, expired, disabled, concurrent) | A3 plan + ADR-0015 |
| 5 | Audit integrity wording (not "absolutely immutable"), access, retention, admin access, failure behaviour | `security/audit-trail.md` |
| 6 | Idempotency documentation incl. external side effects | ADR-0014 |
| 7 | Deletion status endpoint hardening; Phase D completes | ADR-0016 |
| 8 | T7 approved independently; OpenAPI version-controlled, reproducible, drift gate | decision register D-10/T7; A7 |
| 9 | Consent/age gate deferred but visible | release-blockers.md |
| 10 | Present sequence/files/packages/rollback/scripts | this document |
