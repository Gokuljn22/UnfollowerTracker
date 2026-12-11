# Phase A — Foundation Hardening: Detailed Implementation Plan

- **Status:** PLAN for owner approval. **Nothing in this document has been implemented**; no source, package, schema or infrastructure was changed to produce it (P-0013, 2026-12-11).
- **Baseline (owner decisions, P-0013):** MVP phase sequence approved with documented amendments · dedicated SQL application login approved, **never `sa` for application connectivity** · outbox/worker skeleton **waits for D-09** · Q-9 normalisation must be documented and finalised **before Relationships implementation** (not a Phase A dependency) · Q-4 one tracked account per user (extensible) · Q-26 compute all core categories, gate premium later · React Native/Android tooling approved in an isolated environment · synthetic Instagram data until real samples are authorised · hosting provisional until a comparison is reviewed.
- **Parent plan:** [development-plan.md](development-plan.md) §3. **Current code:** [identity-module.md](identity-module.md).
- Estimates are sizes (S ≈ 2–4 working days, M ≈ 1–2 weeks), not commitments.

---
## 1. Scope and objectives

**Objective:** make the Identity foundation safe to build every other module and the mobile client on: least-privilege data access, enforceable session security, safe retries, an audit trail, automated quality gates, a machine-readable API contract, and the first half of the "right to delete".

| ID | Work item | Size | Outcome |
|---|---|---|---|
| **A1** | Dedicated SQL logins and connection hygiene | S | App no longer uses `sa`; least-privilege runtime login; separate migration login |
| **A2** | CI pipeline + dependency governance | S–M | Every change built, tested, scanned, contract-checked automatically |
| **A3** | Session model and revocation | M | Revoked/disabled/logged-out sessions are cut off at once; list/revoke sessions; log out everywhere |
| **A4** | Audit events (interim, Identity-local) | S–M | Append-only minimal security trail |
| **A5** | `Idempotency-Key` | M | Safe retries with exactly-once effect for state-changing Identity calls |
| **A6** | Account self-deletion foundation | S–M | User can delete their account; deletion ledger exists; Phase D plugs in |
| **A7** | OpenAPI contract export + generated-types pipeline | S | Versioned `v1.json`, drift gate, type generation ready for mobile |
| **A8** | Documentation, ADR and test-evidence close-out | S | Docs match code; ADRs proposed |

**Explicitly out of Phase A (needs decisions or belongs elsewhere):** outbox/inbox/worker/job tables (D-09), Argon2id (D-10/T2), breached-password lookup (D-05), email verification and sign-in methods (Q-1), age gate/consent record (F-ACC-05/06 — see §13), the Audit *module* and event-based auditing (needs outbox), Relationships/Imports, mobile screens.

**Recommended order:** A1 → A2 → A3 → A4 → A5 → A6 → A7 → A8. Rationale: A2 gates everything after it; A3 introduces the session table that A6 and the revoke logic use; A4 gives A3/A5/A6 events to emit; A5 is the riskiest and benefits from a mature test harness. **Review checkpoints** for the owner: after A2, after A5, at A8.

---
## 2. Architecture and component impact

```mermaid
flowchart LR
  subgraph Api[Hosts/Api]
    EP[Endpoints] --> IDF[Idempotency endpoint filter]
    BR[JwtBearer OnTokenValidated -> session check]
  end
  subgraph IdApp[Identity.Application]
    AS[AuthService] & US[UserService] & RS[RoleService] & DS[AccountDeletionService]
    PORTS[[Ports: ISessionRepository, IAuditLog, IIdempotencyStore, IDeletionLedger, ISessionCache]]
  end
  subgraph IdInfra[Identity.Infrastructure]
    DB[(identity schema: User, Role, UserRole, Session, RefreshToken, IdempotencyRecord, AuditEntry, DeletionRequest)]
    CACHE[In-memory session cache]
  end
  IDF --> PORTS
  BR --> CACHE --> DB
  AS & US & RS & DS --> PORTS --> DB
```

| Component | Change |
|---|---|
| `SharedKernel` | none (maybe `ICorrelation` accessor) |
| `Identity.Domain` | new `Session`; `DeletionRequest`; `AuditEntry` (value shape); `RefreshToken` references `Session` |
| `Identity.Application` | new ports; `AccountDeletionService`; `AuthService` session-aware (logout-all, list/revoke sessions); services emit audit entries through `IAuditLog` |
| `Identity.Infrastructure` | EF mappings + 3 migrations; repositories; in-memory session cache; idempotency store; second DbContext **not** introduced |
| `Hosts/Api` | idempotency endpoint filter; bearer `OnTokenValidated` session check; new endpoints; OpenAPI metadata; CORS none |
| Tests | new unit/integration/security/failure suites; `ApiFactory` connection configurable (env var) for CI |
| Repo root | `.github/workflows/ci.yml`, `dependabot.yml`, `backend/Directory.Packages.props`, `backend/openapi/v1.json`, `deploy/environments/dev/sql/*.sql` |
**ADR alignment:** the Idempotency/audit tables live in the Identity schema (per-module placement proposed in ADR-0011/0012 — D-09 open, see §13). No cross-module reference is added; the module-graph test stays green.

---
## 3. A1 — Dedicated SQL logins and connection hygiene

**Design (proposal; confirm in §13 A-D4):** two least-privilege logins on the owner's SQL Server for the development database `UnfollowersDev`:

| Login/user | Purpose | Permissions |
|---|---|---|
| `unfollowers_app` | API runtime | `CONNECT`; `SELECT, INSERT, UPDATE, DELETE` on schema `identity`; **`AuditEntry`: `SELECT, INSERT` only (`DENY UPDATE, DELETE`)**; no DDL; no server roles |
| `unfollowers_migrator` | migration step only (`dotnet ef`, startup migration in Development) | `db_ddladmin` + `db_datareader/db_datawriter` on `UnfollowersDev`; not used at runtime |
Connection strings: `ConnectionStrings:Identity` (app) and `ConnectionStrings:IdentityMigrations` (migrator) — migration code uses the second if present. `sa` is removed from user-secrets after cutover and never configured for the application again. Strong random passwords generated at provisioning, stored only in user-secrets / secret store.
**Deliverables:** `deploy/environments/dev/sql/provision-dev-logins.sql` (idempotent, parameterised passwords supplied at run time, no secrets in file); runbook section in `deploy/environments/dev/README.md`; `docs/deployment` note on production equivalents (same two-login pattern; hosting TBD).
**One-time privileged action:** provisioning must run once as a server administrator. **I will ask your explicit confirmation before using the `sa` credential for this one administrative step** (it is not application connectivity). Your `sa` password was shared in chat; rotating it is recommended regardless.
**Verification:** app login cannot `CREATE TABLE`, `DROP`, read other databases, update/delete audit rows; migrator cannot be used by the running API (config check); startup fails fast if the connection resolves to a `sysadmin` principal (guard: query `IS_SRVROLEMEMBER('sysadmin')`; refuse to start outside tests when true) — protects the "never sa" rule mechanically.
**Rollback:** keep previous secrets file backup outside repo until cutover verified; reverting = restore old secret (dev only); logins can be dropped by a companion script.

---
## 4. A2 — CI pipeline and dependency governance

**Prerequisite (A-D3):** there is **no git repository** today. A repo (and host) must exist before CI can run. `.github/workflows/` implies GitHub Actions; this plan assumes it unless told otherwise. Also pending: rename `Docs` → `docs` for Linux runners (no build dependency on it, but links/tools are case-sensitive).

**Pipeline (`ci.yml`, triggers: pull request + push to main):**
| Job | Runs on | Steps | Fails when |
|---|---|---|---|
| `build-test` | ubuntu-latest | restore (locked), `dotnet build -warnaserror`, `dotnet format --verify-no-changes`, unit + architecture tests, coverage collection | any failure; format drift |
| `integration` | ubuntu-latest + **SQL Server 2022 service container** | integration tests with `TEST_SQL_CONNECTION` env (SQL auth to the container) | any failure |
| `security` | ubuntu-latest | `dotnet list package --vulnerable --include-transitive` (fail on any), secret scan (gitleaks), dependency review on PRs | any finding |
| `contract` | ubuntu-latest | build-time OpenAPI export; diff against committed `backend/openapi/v1.json`; **fail on drift** (forces conscious contract change); breaking-change check (§11) | drift or breaking diff |
| `migrations` | ubuntu-latest + SQL container | `dotnet ef migrations has-pending-model-changes`; generate idempotent script as artifact; apply script to empty DB **and** to DB at previous migration (upgrade test) | pending model changes; script error |
| `artifacts` | on main | publish test results (trx), coverage report, migration script, openapi json | — |
Caching: NuGet cache keyed on lock files. Concurrency: cancel superseded runs. Permissions: minimal `contents: read`. Secrets: none required for CI (container SA password is a throw-away generated per run).
**Dependency governance:** adopt `Directory.Packages.props` (central package versions) + `RestorePackagesWithLockFile` (lock files) so a surprise major-version jump (the 11.x incident) cannot recur; `dependabot.yml` for NuGet weekly, grouped by `Microsoft.*`. Coverage: report only in Phase A (no threshold); threshold decision at H.
**Test-code changes required:** `ApiFactory` reads `TEST_SQL_CONNECTION` (default LocalDB for local Windows); per-test database names preserved.
**Branch protection / required checks / environments / deployment:** out of Phase A (no deploy target; hosting provisional).
**Rollback:** CI is additive; disabling = removing the workflow file.

---
## 5. A3 — Session model, revocation and authentication hardening

**Problem today:** a session exists only implicitly as a family of refresh-token rows; revoked/disabled users keep a valid **access token for up to 15 minutes**; there is no list/revoke/log-out-everywhere.

**Design:**
- New aggregate `Session` — `Id` (= JWT `sid`), `UserId`, `DeviceId?`, `CreatedAt`, `LastRefreshedAt`, `AbsoluteExpiresAt`, `RevokedAt?`, `RevokedReason?` (enum: Logout, LogoutAll, PasswordChanged, ReuseDetected, UserDisabled, UserDeleted, AdminRevoked, Expired). `RefreshToken.SessionId` becomes a real FK. Revocation = one row update.
- **Access-token validation:** `JwtBearerEvents.OnTokenValidated` loads session state by `sid`:
  - *Cached path* (all authenticated routes): in-memory cache entry `{active|revoked, absExp}` with TTL `SESSION_CACHE_SECONDS` = **30 s** (≤ the 60 s in ADR-0009); explicit invalidation on revoke performed by the same instance immediately.
  - *Uncached path* (sensitive routes — all `/v1/users*`, `/v1/roles*` mutations, change-password, account deletion, session management): direct PK lookup.
  - Revoked/unknown/expired session → 401 with `WWW-Authenticate: Bearer error="invalid_token", error_description="session_revoked"` and problem `code = auth.session_revoked` (the mobile client wipes caches on this code — see device-data-privacy.md §4).
  - **Multi-instance caveat (documented):** other instances may honour a revoked session up to 30 s; accepted; sensitive routes bypass the cache.
  - Fail-closed behaviour: DB unavailable during validation → 503 (not "allow").
- **Refresh** touches `Session.LastRefreshedAt`; absolute expiry on the session row; reuse-detection revokes the session with reason `ReuseDetected` (+ audit event).
- **User disabled / deleted / password changed** → `RevokeAllForUser` updates sessions (and tokens) in one transaction.
- **New endpoints** (see §8): list own sessions, revoke one, log out everywhere.
- **Key rotation:** support `Jwt:PreviousPublicKeysPem` (list) so tokens signed by the previous key validate during overlap; signing always with the current key (`kid` selects). Runbook documented; no JWKS endpoint yet.
- **Configuration hardening:** options validated at startup (issuer/audience present, access TTL ≤ 60 min, key P-256), fail fast.
- **Not changed:** access-token claims (no entitlement claim), PBKDF2 (D-10 open), lockout policy.

**Database change (migration `A3_AddSessions`, expand → backfill → contract):**
1. Create `identity.Session`; add nullable FK usage… (existing `RefreshToken.SessionId` values already hold session ids).
2. Backfill: one `Session` row per distinct `RefreshToken.SessionId` (UserId from token; Created = min created; Absolute = token `SessionExpiresAt`; Revoked = all tokens revoked → latest `RevokedAt`, reason `Logout`).
3. Add FK `RefreshToken.SessionId → Session.Id` (`NO ACTION`; session delete is explicit), make `Session.UserId → User.Id` `ON DELETE CASCADE` (hard delete of a user removes sessions).
4. Code switches to sessions; `RefreshToken.SessionExpiresAt` kept for one release then dropped in a later migration (contract step).
**Index policy:** `Session` PK only at baseline. `Session(UserId)` supports list-sessions/revoke-all; EF would add it by convention — **per the owner's rule it is added only after a measured test** (A-T-perf1: 1 M sessions, 10 k users, revoke-all and list queries with/without the index; keep only if the measurement shows a scan cost above target). Same decision for the existing convention indexes `IX_RefreshToken_UserId`, `IX_UserRole_RoleId` (recorded as candidate I-6 in identity-module.md): measure and keep or drop in the same migration.
**Rollback:** `Down` migration restores prior shape (dev); production: forward-fix + restore point; feature flag `Identity:SessionChecks` = `Enforce|AuditOnly|Off` for the validation step so it can be relaxed without redeploying code (default Enforce; Off only for emergency, logged at startup).

---
## 6. A4 — Audit events (interim, Identity-local)

**Dependency:** the target design is event-based (Identity → outbox → **Audit module**, level 4). The outbox waits for D-09, so Phase A implements a **module-local append-only table behind an `IAuditLog` port**, with the same event shape as the future integration events, so Phase "outbox" swaps the adapter and (optionally) backfills. **Owner confirmation needed (A-D1).**

**Event catalogue (minimal, no secrets, no lists):**
| Event | Actor | Subject | Details (enums/ids only) |
|---|---|---|---|
| `user.registered` | user | user | — |
| `user.created_by_admin`, `user.updated` (status change only), `user.deleted` | admin | user | old/new status |
| `user.roles_changed` | admin | user | added/removed role ids |
| `role.created`, `role.updated`, `role.deleted` | admin | role | — |
| `auth.login_failed_lockout` (on lock, not every failure) | — | user | — |
| `auth.password_changed` | user | user | sessions revoked count |
| `auth.session_revoked` | user/admin/system | user | session id, reason |
| `auth.refresh_reuse_detected` | — | user | session id |
| `account.deletion_requested`, `account.deletion_completed` | user/admin | user | deletion request id |
| `system.bootstrap_admin_created` | system | user | — |
**Shape:** `AuditEntry(Id bigint identity clustered, EventId guid, OccurredAt, EventType, ActorUserId?, SubjectUserId?, SubjectRoleId?, CorrelationId, DetailsJson ≤ 1 KB)`. **Never stored:** email, display name, passwords, tokens, IP address, user agent (IP is personal data; revisit with the owner if abuse investigation needs it — A-D8). Ids remain after account deletion (pseudonymous); retention default proposal 12 months (Q-37 open).
**Integrity:** written **in the same transaction** as the change (no audit without effect, no effect without audit); app login has `INSERT, SELECT` only on the table (A1); read access via a future admin tool — no endpoint in Phase A. Purge/retention job waits for the worker (D-09); until then nothing is purged (dev data only).
**Migration `A4_AddAuditEntry`:** new table, no backfill (history before Phase A is not reconstructed — stated limitation).
**Rollback:** drop table (dev) / leave in place and disable writes by port swap.

---
## 7. A5 — `Idempotency-Key`

**Dependency:** table placement per module is part of D-09 (open). Plan implements the owner-approved *per-module* direction provisionally; if D-09 is decided otherwise, the table moves by migration (A-D2).

**Scope (A-D6 to confirm):**
| Endpoint class | Behaviour |
|---|---|
| `POST/PUT/DELETE` on `/v1/users*`, `/v1/roles*`, `POST /v1/auth/change-password`, `DELETE /v1/users/me`, `DELETE /v1/auth/sessions/*`, `POST /v1/auth/logout-all` | key **required** (`400 idempotency.key_required` when mode = Enforce) |
| `POST /v1/auth/register` | **excluded** — response carries tokens, which must never be stored; duplicate protection is the unique email constraint (409) |
| `login`, `refresh`, `logout` | **excluded** — security flows with their own replay rules (refresh replay window); `logout` is naturally idempotent |
| `GET` | not applicable |
Rollout mode `Idempotency:Mode` = `Off | Optional | Enforce` (default `Enforce` in Development/CI; no mobile client exists yet so the change to v1 is not breaking for anyone — recorded in the API change history).

**Contract:** header `Idempotency-Key`: 16–64 chars `[A-Za-z0-9_-]` (UUID recommended). Scope = `(authenticated UserId, key)`; additionally bound to `method + route template + canonical body hash (SHA-256)`.
| Situation | Response |
|---|---|
| New key | execute, store outcome, return normally |
| Same key, same request, completed | **replay** stored status + body, header `Idempotency-Replayed: true` |
| Same key, same request, still executing | wait on the key lock (≤ 10 s), then replay; otherwise `409 idempotency.in_progress` + `Retry-After: 2` |
| Same key, different request | `422 idempotency.key_reuse` |
| Missing / malformed key | `400 idempotency.key_required` / `idempotency.key_invalid` |
| Outcome `5xx`, `401/403`, `429`, or client abort | **not stored**; key released so a retry executes |
| Outcome `2xx` or deterministic `4xx` (404/409/422) | stored |

**Exactly-once mechanism (chosen design — Option B):** the endpoint filter runs the handler inside **one database transaction** (wrapped in the EF execution strategy because retry-on-failure is enabled) that also inserts the `IdempotencyRecord`; the key is serialised with a transaction-scoped `sp_getapplock` on `hash(userId,key)`. Business change and idempotency record therefore commit or roll back **together** — a crash can never leave "changed but not recorded" or the reverse. A unique violation (a racing duplicate that bypassed the lock) rolls back and falls through to replay.
*Rejected — Option A* (reserve row, run, then complete): leaves an `InProgress` window after a crash needing timeouts and risking double execution.
**Stored data and privacy:** `IdempotencyRecord(UserId, Key, RequestHash, Method, Route, ResponseStatus, ResponseContentType, ResponseBody ≤ 32 KB, CreatedAt, ExpiresAt)` — PK `(UserId, Key)`. Responses for user endpoints contain the subject's email/display name, so TTL for Identity admin endpoints is **24 h** (`Idempotency:IdentityTtlHours`; the general 7-day figure in ADR-0009 is for offline-queued user commands in later modules). Never stored: token-bearing responses (excluded endpoints), request bodies (only the hash). Per-user cap of live records (default 1,000) → `429`.
**Cleanup without a worker:** opportunistic batched delete of expired rows (≤ 500) on each insert with probability 1/50, plus on startup; replaced by a scheduled job when the worker exists (D-09). `ExpiresAt` index is a **candidate only** — added if the measured purge cost exceeds target (A-T-perf2).
**Migration `A5_AddIdempotencyRecord`:** new table only.
**Failure behaviour:** DB deadlock/transient → execution strategy retries the whole unit; if handler throws unexpected error → rollback, no record, 500 problem (traceId).
**Rollback:** `Idempotency:Mode = Off` disables the filter instantly (clients still send keys harmlessly); table can remain.

---
## 8. API contracts (v1 — additions and changes)

All errors are RFC 9457 `application/problem+json` with stable `code`.

| Method & path | Auth | Request → Success | New/changed error codes |
|---|---|---|---|
| `GET /v1/auth/sessions` | bearer | → 200 `[{id, deviceId, createdAt, lastRefreshedAt, expiresAt, isCurrent}]` | — |
| `DELETE /v1/auth/sessions/{id}` | bearer + `Idempotency-Key` | → 204 (only own sessions; others → 404) | `session.not_found` |
| `POST /v1/auth/logout-all` | bearer + key | → 204 (revokes every session incl. current) | — |
| `DELETE /v1/users/me` | bearer + key | `{password}` → **202** `{deletionRequestId, status}` | `user.current_password_wrong`, `user.last_admin` |
| `GET /v1/account-deletions/{id}` | **anonymous** (unguessable id, A-D5) | → 200 `{status, requestedAt, completedAt}` — no personal data | `deletion.not_found` |
| `DELETE /v1/users/{id}` (admin) | admin + key | now routes through the same deletion service/ledger | unchanged |
| all state-changing users/roles endpoints | + `Idempotency-Key` header | unchanged bodies | `idempotency.*` (above) |
| any bearer route | — | — | **401 `auth.session_revoked`** with `WWW-Authenticate … session_revoked` |
`change-password` behaviour unchanged (revokes all sessions, now with reason `PasswordChanged`). `register/login/refresh/logout` unchanged. OpenAPI documents every code above (§11).

---
## 9. A6 — Account self-deletion foundation and its relationship to Phase D

**Phase A delivers (Identity-only, real deletion):**
1. `DELETE /v1/users/me` with **re-authentication by current password** and idempotency key.
2. `identity.DeletionRequest(Id, UserId /*no FK — survives user row*/, RequestedAt, RequestedBy (self|admin), Status{Requested, Completed}, CompletedAt)` — the **deletion ledger** (contains no personal data).
3. In one transaction: write ledger row → revoke all sessions → hard-delete user, roles links, refresh tokens, sessions, idempotency records for that user → mark `Completed` → audit entries `account.deletion_requested/completed`. Because no other module holds user data yet, deletion completes immediately; the API still returns **202** so clients are written for the asynchronous Phase D behaviour.
4. Safeguards: last active admin cannot self-delete; deletion is irreversible (no undo, per SRS F-DEL-08 default).
5. `AccountDeletionService` is the **only** deletion path (admin delete refactored onto it).
6. Contract type `UserDeletionRequested(userId, requestId)` is **declared** in `Identity.Contracts` but **not published** (no outbox).

**Phase D completes:** add `ModuleDeletionStatus` table; publish `UserDeletionRequested` via the outbox; each module hides data (pending-purge, **D-11 open**) then purges in batches and emits `ModuleDeletionCompleted`; Identity marks the request `Completed` only when all registered modules confirm (SRS F-DEL-04); status becomes truly asynchronous (`AwaitingModules`); ledger **replay after restore** tool; out-of-app deletion route (F-DEL-05); store-subscription warning (F-SUB-11); retention values (Q-6).
**Compatibility guarantee:** clients written against Phase A (202 + status resource) need no change when Phase D makes completion asynchronous.
**Migration `A6_AddDeletionLedger`:** new table.
**Edge cases handled/tested:** double submit (idempotent), crash mid-way (single transaction → all or nothing), wrong password (nothing changes, audited as failure? **no** — only lockout is audited), concurrent deletion + login, deletion while refresh in flight.

---
## 10. Database changes and migration strategy (summary)
| Migration | Content | Risk | Rollback |
|---|---|---|---|
| `A3_AddSessions` | `Session` table, backfill, FK from `RefreshToken`; measured index decisions | backfill correctness | Down (dev); forward-fix + restore point (prod) |
| `A4_AddAuditEntry` | `AuditEntry` (+ DENY update/delete in provisioning script) | none | drop table |
| `A5_AddIdempotencyRecord` | table, PK `(UserId, Key)` | none | drop table / Mode=Off |
| `A6_AddDeletionLedger` | `DeletionRequest` | none | drop table |
| `A3b_DropRefreshTokenSessionExpiresAt` (later release) | contract step | ensure no readers | restore column from backup |
**Strategy:** expand → backfill → contract; one concern per migration; EF migrations reviewed as SQL (idempotent script generated in CI and applied to an empty DB and to the previous-schema DB); production applies the script via the migrator login in an explicit step (never at startup); startup-migrate only in Development. Constraints/uniques are integrity (allowed); every other index follows the evidence rule with a logged decision in `Docs/database/decision-log.md` (to be created in A8).
**Data protection:** no migration deletes user data; backfill is read-then-insert and verified by row-count/consistency queries in the migration test.

---
## 11. A7 — Generated mobile API types

1. **OpenAPI quality pass:** operation ids, tags, summaries, request/response types (`Produces`/`ProducesProblem` for every documented code), bearer security scheme, `Idempotency-Key` parameter, enums as strings, nullable fields correct, error-code catalogue as documented enum/extension.
2. **Build-time export:** `Microsoft.Extensions.ApiDescription.Server` writes `openapi/v1.json` during build; the file is **committed** and CI fails on drift (§4). A `breaking-change` check compares against the previous committed version (additive-only inside `/v1`: removed paths/fields, changed types/required-ness fail the build) using an OpenAPI diff tool run in CI only.
3. **Type generation:** `openapi-typescript` (types) + `openapi-fetch` (typed client) are the proposed tools; generated output goes to `mobile/src/core/api/generated/` and is **never edited by hand**. Phase A validates the pipeline in an isolated sandbox with the current spec (proof it compiles); **the committed generated file and its CI drift check arrive with the mobile scaffold (M1)**.
4. Problem-details and the `code` catalogue are included so the client can map errors exhaustively.
**Dependency:** generated types are item T7 of **D-10** (still open) — **A-D7: please confirm T7** so the plan can include it as approved scope. Spec export and drift gate stand on their own regardless.

---
## 12. Dependencies and packages (none installed now)
| Item | Needed for | Notes |
|---|---|---|
| `Microsoft.Extensions.ApiDescription.Server` 10.0.x | A7 build-time OpenAPI | NuGet |
| `Microsoft.Extensions.Caching.Memory` 10.0.x | A3 session cache in Infrastructure | NuGet |
| `Directory.Packages.props` + lock files | A2 | repo files, no package |
| GitHub Actions workflow, Dependabot config, gitleaks action, SQL Server container image | A2 | CI-side, nothing installed locally |
| `openapi-typescript`, `openapi-fetch` (npm) | A7/M1 | **sandbox only in Phase A** |
| OpenAPI diff tool (CI-only) | A7 | CI-side |
| SQL Server provisioning script | A1 | needs one privileged run |
No new packages for idempotency, audit, deletion, session logic (EF Core + existing libraries).

---
## 13. Unresolved decisions and ADR dependencies

| ID | Question | Why it matters | Recommended default | Blocks |
|---|---|---|---|---|
| **A-D1** | Interim **Identity-local audit table** (vs waiting for outbox/Audit module, D-09/ADR-0012)? | Audit trail now vs strict ADR-0002 separation | Interim table behind a port; migrate when outbox lands | A4 |
| **A-D2** | Idempotency table **per module** (D-09 part) accepted provisionally? | Table placement/migration if D-09 changes | Yes, provisional | A5 |
| **A-D3** | **Repository host and CI platform**; `git init`; rename `Docs`→`docs` | CI cannot exist without a repo | GitHub + Actions | A2 |
| **A-D4** | Two logins (app + migrator) and permission to use `sa` **once** for provisioning | A1 | Approve both; rotate `sa` | A1 |
| **A-D5** | Unauthenticated `GET /v1/account-deletions/{id}` (unguessable id, no PII) | User cannot authenticate after deletion; privacy/security review | Approve (rate-limited) | A6 |
| **A-D6** | Idempotency scope and `Enforce` mode as listed in §7 | API behaviour | As §7 | A5 |
| **A-D7** | Confirm D-10/T7 (generated API types); other D-10 items stay open | A7 scope | Confirm T7 only | A7 |
| **A-D8** | Audit: no IP/user-agent stored; retention 12 months (Q-37) | privacy vs investigability | As proposed | A4 |
| **A-D9** | Session cache TTL 30 s and its multi-instance caveat | security vs load | Accept | A3 |
| **A-D10** | Add **consent record (F-ACC-05)** and **age gate (F-ACC-06)** to Phase A? needs Q-14 policy and Terms/Privacy document versions | SRS MVP requirements not yet implemented | Defer to a dedicated slice once Q-14/Terms text exist | optional |
**Items that remain unresolved and are NOT in Phase A:** D-09 (outbox, worker, retention jobs, event-based audit, deletion fan-out), D-10 other items (Argon2id T2 ⇒ password hashing stays PBKDF2), D-05, D-11 (pending-purge), D-13, D-14, D-17, Q-1 (sign-in methods, email verification), Q-37, Q-14.
**Q-9 / Q-4 / Q-26 are Phase B inputs:** Q-9 normalisation rules will be written as a specification document and presented for **finalisation before any Relationships code**; they do not affect Phase A.

---
## 14. Testing plan

### 14.1 Unit
Session lifecycle & revocation reasons; cache TTL/invalidation logic; idempotency decision table (all rows of §7); request-hash canonicalisation (property tests: key order, whitespace); deletion service rules (last admin, wrong password, idempotent repeat); audit entry builder (rejects forbidden fields: email/token/password patterns); options validation (bad key size, TTLs).
### 14.2 Integration (real SQL Server)
| ID | Scenario |
|---|---|
| A-I1 | Revoked session: access token rejected immediately on sensitive route, within TTL on cached route; `auth.session_revoked` + header |
| A-I2 | Disable/delete user ⇒ their sessions cut off; logout-all; revoke single session; list sessions shows `isCurrent` |
| A-I3 | Refresh reuse ⇒ session revoked with reason; audit entry written |
| A-I4 | Idempotency: replay returns identical body + `Idempotency-Replayed`; reuse with different body ⇒ 422; missing key ⇒ 400; excluded endpoints unaffected; 5xx not stored |
| A-I5 | **50 concurrent identical requests ⇒ exactly one effect** (one user created, one audit row, 49 replays) |
| A-I6 | Idempotency TTL expiry and opportunistic cleanup; per-user cap |
| A-I7 | Account deletion end-to-end: ledger row, user/tokens/sessions/idempotency gone, audit entries present, status endpoint, login impossible, admin path uses same service |
| A-I8 | Migration tests: apply to empty DB; apply to previous-schema DB with sample data (backfill correctness: session counts, revoked states); re-run idempotent script |
| A-I9 | Permission tests with the app login: DDL denied; `UPDATE/DELETE AuditEntry` denied; cross-database access denied; startup refuses a sysadmin principal |
### 14.3 Security
Session fixation/replay: old access token after logout; tampered `sid`; token for deleted user; `alg:none`/alg-confusion (existing, retained); idempotency key cross-user isolation (user B cannot replay user A's key); key guessing/enumeration yields no information; stored responses never contain tokens; audit table contains no forbidden data (scan after full test run); unauthenticated deletion-status endpoint leaks nothing and is rate-limited; log scan for `Idempotency-Key`-adjacent secrets (none) and passwords; dependency + secret scanning in CI; authorization matrix test for every endpoint (anonymous/user/admin).
### 14.4 Failure recovery
Fault injection (throw after business write, before commit): no partial effect, no idempotency record; crash/kill during deletion transaction: all-or-nothing; DB unavailable: validation returns 503 (fail closed), health unhealthy, recovery without restart; deadlock/transient retry path; cache stale after revoke on another "instance" (simulated) bounded by TTL; migration failure mid-way leaves schema at last good migration; CI container start failure surfaces as failure not skip.
### 14.5 Performance (evidence for the index rule)
A-T-perf1 session queries at 1 M rows; A-T-perf2 idempotency purge cost at 1 M rows; validation-path overhead per request with/without cache (target p95 ≤ 5 ms added); idempotency overhead (target ≤ 15 ms p95 added for writes). Results logged in `Docs/database/decision-log.md`.

---
## 15. Acceptance criteria (measurable)
| # | Criterion |
|---|---|
| AC-A1 | App runs with `unfollowers_app`; `sa` appears in no configuration; app login cannot run DDL or modify/delete audit rows (tests A-I9 pass); startup refuses a sysadmin connection |
| AC-A2 | CI runs on every PR; build, format, tests, vulnerability and secret scans, contract-drift and migration checks all required and green; a deliberately injected vulnerable package, format error, API change without spec update, and pending model change each fail the pipeline (demonstrated once) |
| AC-A3 | After logout/disable/delete/password change/revoke, the next sensitive request with the old access token returns 401 `auth.session_revoked` (≤ 0 s), and cached routes within ≤ 30 s; list/revoke/logout-all work; 100 % of backfilled sessions consistent in the migration test |
| AC-A4 | Every event in the catalogue is written transactionally with its change; no audit row contains email, name, password, token, IP; app login cannot alter audit rows |
| AC-A5 | 50 concurrent identical requests produce exactly one effect; replays byte-identical; reuse/missing/malformed keys return the documented errors; no token-bearing response is ever stored; cleanup keeps table within cap; `Mode=Off` disables behaviour |
| AC-A6 | `DELETE /v1/users/me` removes all Identity data of the user in one transaction, writes ledger + audit, returns 202; status endpoint returns `Completed`; repeating with the same key replays; last admin protected |
| AC-A7 | `openapi/v1.json` committed, complete (all endpoints, codes, security, `Idempotency-Key`), drift gate active; types generate and compile in sandbox |
| AC-A8 | All suites green (target: existing 44 + new tests, no skipped); 0 build warnings; 0 vulnerable packages; docs/ADRs updated; owner review checklist signed |
| AC-A9 | Performance targets of §14.5 met or measured exceptions documented |

---
## 16. Rollback and recovery strategy
| Item | Switch / action | Data impact |
|---|---|---|
| A1 | Restore previous secrets; drop logins via companion script | none |
| A2 | Remove workflow file; revert `Directory.Packages.props` | none |
| A3 | `Identity:SessionChecks=AuditOnly/Off`; `Down` migration (dev) or forward fix | sessions table retained |
| A4 | Swap `IAuditLog` to no-op adapter | audit rows retained |
| A5 | `Idempotency:Mode=Off` | records retained, ignored |
| A6 | Disable endpoint by flag `Identity:SelfDeletion=false` | **a completed deletion cannot be undone** (by design); ledger retained |
| A7 | Revert spec file; drift gate off | none |
Release approach: each work item merges separately behind its flag; migrations applied before code that needs them (expand first); backups/restore point of the dev database taken before A3 (script provided). Disaster recovery for the dev DB: restore backup, then replay the deletion ledger (procedure is documented in A8 and finalised in Phase D).

---
## 17. Documentation and ADR updates required
| Document | Update |
|---|---|
| **New ADR-0014** Idempotency design (transactional Option B, scope, TTL, exclusions) | Proposed |
| **New ADR-0015** Session model and revocation (Session table, validation, cache TTL, fail-closed, key rotation) | Proposed |
| **New ADR-0016** Account deletion foundation and ledger (Phase A/D split, compatibility guarantee) | Proposed |
| ADR-0009 | Addendum: refresh replay behaviour correction (deviation #4), service-per-area, idempotency exclusions; ADR-0011 note: audit/idempotency tables; ADR-0012 note: interim audit adapter |
| `api/overview.md` | new endpoints, headers, error codes, change history |
| `database/` | Identity as-implemented ERD, migrations log (`migration-history.md`), `decision-log.md` (index evidence) |
| `security/overview.md` + `device-data-privacy.md` | session revocation contract, `auth.session_revoked` client behaviour, audit minimisation |
| `development/` | identity-module.md, testing-strategy.md (new suites + CI), status.md, CI runbook, `deploy/environments/dev/README.md` |
| Requirements | SRS amendment proposals: S-AUTH-04 (revocation), F-DEL-01(c) foundation, F-SUP… audit; change-history entry; decision register (A-D1…A-D10) |
| Prompt history, indexes | per task |

---
## 18. Risks
| Risk | Mitigation |
|---|---|
| Idempotency transaction wrapper interacts badly with EF retry-on-failure | design uses execution strategy unit-of-work; dedicated fault-injection tests (A-I5, failure suite) before merge |
| Session check adds latency / DB load | 30 s cache; PK lookups; measured budget AC-A9 |
| Revocation lag across instances | documented 30 s bound; sensitive routes uncached |
| No git repo / CI platform undecided delays A2 | decide A-D3 first |
| Sessions backfill errors | migration test with realistic data; restore point |
| Interim audit table diverges from future Audit module | same event shape; port-based; migration plan |
| Admin-visible stored responses hold PII | 24 h TTL, 32 KB cap, deletion of subject doesn't clear admin's record (≤ 24 h exposure; documented) |
| Provisioning requires privileged credential | one-time, explicit permission, rotation recommended |

---
## 19. Approval requested
Approve (or amend) this plan **and** answer A-D1…A-D10 (accept the recommended defaults where noted). I will not start implementation until you explicitly approve.
