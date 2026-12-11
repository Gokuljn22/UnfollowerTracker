# Backend Architecture — Clean Architecture, SOLID, Security, API Standards (Baseline Principle 1)

- **Status:** PROPOSED DESIGN — owner-approved *direction*; details await review. **Nothing is implemented.**
- **Date:** 2026-12-10 (IST) · Prompt P-0007 · ADR: [ADR-0009](../adr/0009-backend-clean-architecture-security-api.md)
- Technology named below is a **proposal** except ASP.NET Core / C# / EF Core / SQL Server, which the owner stated (SRS C-02; SQL Server was an earlier proposal, see ADR-0003 and open question Q-18). Package versions are chosen at implementation ("verify at that time").

## 1. Implementation approach

### 1.1 Layers inside every module (Clean Architecture)
```
Domain          aggregates, entities, value objects, domain events, domain services. No framework references.
Application     use cases (command/query handlers), ports (interfaces), validators, DTO mapping to Contracts.
Infrastructure  EF Core, SQL, file store, store-billing client, hashing, clock; implements Application ports.
Contracts       the module's only public surface: interfaces, DTOs, integration events, ids.
Hosts (Api/Worker) composition root, HTTP endpoints, middleware, background services.
```
Dependency direction: Infrastructure → Application → Domain; nothing points outward. Module-to-module rules: [system-architecture.md §1.3](system-architecture.md) and [dependency-rules.md](dependency-rules.md). Per-module four-project layout: ADR-0007 (unchanged).

### 1.2 SOLID applied concretely
| Principle | Applied as | Enforced by |
|---|---|---|
| **S** Single responsibility | One handler per use case; one aggregate per transaction; modules own one business capability | Code review; handler size/complexity limits in analysers |
| **O** Open/closed | New export-format variants = new `IExportFormatReader` implementation registered in a list (no edits to the parser pipeline); new plan limits = configuration | Parser corpus tests; configuration tests |
| **L** Liskov | Ports have behavioural contract tests that every implementation (real and fake) must pass (e.g. `IUploadStore`, `IClock`, `IBillingStoreClient`) | Shared contract-test suites |
| **I** Interface segregation | Ports are small and defined where consumed (e.g. `IEntitlementCheck`, not `IBillingService`) | Review; no "service" interfaces with > 5 members |
| **D** Dependency inversion | Application defines ports; Infrastructure implements; composition in Hosts | Architecture tests (SA-T1) |

### 1.3 Use-case pipeline (no mediator library)
Handlers implement `ICommandHandler<TCommand,TResult>` / `IQueryHandler<TQuery,TResult>`. Cross-cutting behaviour is applied by **decorators** registered in the composition root, in this order:
`logging/trace → authorization → validation → idempotency (commands) → transaction (commands) → handler`.
*Why no MediatR:* its licence terms changed (commercial for recent versions — verify) and the benefit over ~100 lines of own dispatch + decorators is small; an in-house pipeline adds no dependency risk and stays trivially testable.
Results: expected business failures are returned as `Result<T>` with a stable error code (never exceptions); unexpected failures throw and are handled centrally (§1.6).

### 1.4 Authentication and authorization
**Sign-in methods remain open (Q-1).** The design isolates them behind `IAuthenticator` so email+password, an external identity provider, or both can be added without changing token issuance.

**Passwords (if used).** Hash with a memory-hard algorithm — proposal: **Argon2id** (parameters tuned to ≈ 250–500 ms on production hardware, per OWASP guidance; verify current recommendation) behind `IPasswordHasher`; fallback PBKDF2 via ASP.NET Core Identity's hasher with ≥ the current OWASP iteration count. Per-user salt; upgrade-on-login when parameters rise. Breached-password check (k-anonymity range lookup) is recommended; it is an outbound call, so it needs privacy review before adoption (Q-new: D-05).

**Access token (JWT).**
| Property | Proposal |
|---|---|
| Lifetime | 15 minutes (`ACCESS_TTL_MIN`, SRS §12) |
| Signing | **Asymmetric** (ES256 or RS256) with key id (`kid`); private key in the secret store; public keys published for validation — chosen over a shared secret so a future extracted service can validate tokens without holding the signing key |
| Claims | `sub` (UserId), `sid` (session id = refresh-token family), `jti`, `iss`, `aud`, `iat`, `exp`. **No plan/entitlement claim** (entitlements are checked server-side per request; a stale token must never grant premium) |
| Validation | issuer, audience, signature, `exp` with ≤ 60 s skew, algorithm allow-list (reject `none`/unexpected algs) |
| Revocation | Short TTL plus a **session-revocation check on `sid`** for sensitive operations (purchase verification, deletion, password change) and cached ≤ 60 s elsewhere |

**Refresh token.**
| Property | Proposal |
|---|---|
| Form | Opaque random 256-bit value (not a JWT); only its **hash** is stored server-side |
| Rotation | Every use issues a new refresh token and invalidates the old one |
| Reuse detection | Presenting an already-rotated token revokes the **whole family** (`sid`) and requires fresh login — **except** the *replay-tolerance* rule below |
| Replay tolerance (important for offline/flaky networks) | If the response carrying a new token is lost, the client retries with the old one. The server remembers the immediate successor for `REFRESH_REPLAY_SECONDS` (proposal 60) and returns the **same** successor again for the **same device id**; later reuse = theft → revoke family |
| Lifetime | Idle 30 days, absolute 90 days (`SESSION_MAX_AGE`, to confirm) |
| Binding | Device id recorded; family revoked on logout, password change, deletion; "log out everywhere" revokes all families |
| Client storage | Keystore-backed secure storage only ([frontend §1.5](frontend-architecture.md)) |
| Abuse | Refresh/login endpoints rate-limited and covered by lockout (S-AUTH-03) |

**Authorization.** Policy-based: `Authenticated`, `HasEntitlement(<capability>)`, plus resource-scoped checks. `UserId` is taken **only** from the validated token (never from a request field). Every repository method takes the current user scope; EF Core global query filters add `UserId` predicates; see [database-architecture.md §10](../database/database-architecture.md) for defence in depth. Support/Admin role does not exist until Q-22 is answered.

### 1.5 API standards
| Topic | Standard |
|---|---|
| Style | REST over HTTPS, JSON, camelCase, ISO-8601 UTC timestamps |
| Versioning | URL segment `/v1`; additive changes within a version; the app sends its version and a minimum-supported-version policy is applied (Q-43) |
| Resource ids | Opaque, non-guessable GUIDs externally (S-ISO-02); not-yours and not-found are indistinguishable (404) |
| Errors | RFC 9457 `application/problem+json`; fields: `type`, `title`, `status`, `code` (stable machine code from a published catalogue, e.g. `import.not_a_zip`), `traceId`, optional `errors[]` for field validation. No stack traces/internals |
| Validation | Edge: model binding + FluentValidation (Apache-2.0) per command; domain invariants re-checked in the Domain. Validation failure → 422 with field errors; malformed → 400 |
| Pagination | **Keyset** (cursor) pagination: `limit` (server max 200) + opaque `cursor`; response has `nextCursor`; stable ordering required; no offset paging on large lists |
| Idempotency | All state-changing endpoints require `Idempotency-Key` (client UUID). Server stores `(UserId, key) → request hash + response` for 7 days; same key + same hash → replay stored response; same key + different hash → 422 `idempotency.key_reuse`. Details: [offline-and-sync.md](offline-and-sync.md) |
| Conditional reads | Read-model endpoints support `ETag`/`If-None-Match` (304) |
| Rate limiting | Per user and per IP, strict on auth/upload/purchase; `429` with `Retry-After`; values in SRS §12 |
| Uploads | Resumable upload session with chunk size `UPLOAD_CHUNK_BYTES` (proposal 2 MiB), SHA-256 verified at completion; 202 + import id; status resource |
| Correlation | `traceparent`/`X-Request-Id` in and out; included in problem details |
| Contract | OpenAPI generated from code; the mobile client types are generated from it (drift is a CI failure) |
| Deprecation | `Deprecation`/`Sunset` headers; support window per Q-43 |

### 1.6 Centralised exception handling
One exception-handling middleware maps: `ValidationException`→422; `Result` failure codes→mapped statuses via a single table; optimistic-concurrency conflict→409 `conflict.concurrent_update`; `OperationCanceled`→client-closed; everything else→500 `server.unexpected` (generic message, `traceId`). Logging is structured with redaction (S-LOG-01): a destructuring policy removes usernames, tokens and request bodies of upload endpoints.

### 1.7 Cross-cutting infrastructure (in-process, no new servers)
| Concern | Proposal |
|---|---|
| Config/secrets | Typed options validated at startup (fail fast); secrets from the host's secret store (Q-18) |
| Observability | OpenTelemetry traces/metrics/logs; business metrics from NF-OBS-01 (import success by failure category, processing time, outbox lag, job age, entitlement lag) — never list data |
| Health | Liveness and readiness (DB reachable, migrations applied, job lease heartbeat) |
| Caching | `ICache` abstraction, in-memory first (ADR-0006); candidates: entitlement decision (TTL ≤ 60 s, invalidated by event), session revocation set |
| Time | `IClock` everywhere (no `DateTime.UtcNow` in domain/application) for testability |
| Upload store | `IUploadStore` port; local disk in development; shared/object storage when >1 Worker or Api instance (Q-18). Files are private, randomly named, never executed, deleted at terminal import state |
| Worker isolation | Resource-limited container, read-only root filesystem, no network egress except DB/secret store, one import per slot (S-UPL-04) |

### 1.8 Archive and parsing design constraints (architecture level)
Stream entries from the archive without writing to disk; whitelist by recognised structure, never by trusting names; enforce limits while reading (declared sizes are not trusted); parse JSON with a streaming reader and depth limit; deduplicate using a sorted/hashed set sized by `MAX_*` limits. Parser reads via the `IExportFormatReader` list (open/closed). Detail of each limit: SRS F-IMP-10.

## 2. Trade-offs
| Decision | Benefit | Cost / what we give up |
|---|---|---|
| Own handler pipeline instead of MediatR | No licence/dependency risk, explicit flow | We maintain ~100 lines; less community familiarity |
| `Result<T>` for business failures | Predictable flow, cheap, testable | More code than throwing; discipline needed |
| Asymmetric JWT signing | Extraction-ready; key rotation via `kid` | Slightly heavier than a shared secret; key management needed |
| No plan claim in JWT | Entitlement changes are immediate; no stale premium | One cached lookup per request |
| Refresh replay tolerance | Survives lost responses on mobile networks | A 60 s window in which a stolen old token could be replayed (bounded to same device id; detected afterwards) |
| Rotating, hashed refresh tokens | DB leak does not reveal usable tokens | State to store; refresh endpoint is a hot, security-critical path |
| Argon2id | Best-in-class resistance | Needs a vetted library and memory sizing on small hosts |
| Keyset pagination | Stable, O(log n) deep pages | No "jump to page N"; cursor design effort |
| Idempotency store | Safe retries (essential for offline) | Extra table and TTL purge job |
| Controllers/endpoints in host (ADR-0007) | Fewer projects | Endpoint code not physically inside module |

## 3. Risks
| ID | Risk | L | I | Mitigation |
|---|---|---|---|---|
| BE-R1 | Refresh-token race (two parallel refreshes) logs the user out | High | Medium | Client single-flight refresh + server replay tolerance (above) |
| BE-R2 | Signing-key compromise or loss | Low | High | Key rotation runbook, `kid`, short TTL, revoke-all capability |
| BE-R3 | Idempotency record missing/expired while a very old client retries | Medium | Medium | 7-day TTL ≥ longest offline retry window `OUTBOX_MAX_AGE_DAYS` (proposal 7); beyond it the client discards the command with a user message |
| BE-R4 | Authorization gaps (missing scope filter) | Medium | Critical | Global query filters + isolation test suite covering every query (AC-ISO-01) + RLS defence in depth |
| BE-R5 | Parser denial-of-service via crafted archive | Medium | High | Limits, streaming, Worker isolation, hostile corpus (RD-07…10) |
| BE-R6 | Result/exception inconsistency across modules | Medium | Low | Single error-code catalogue test: every code mapped; analyser bans throwing for business failures |
| BE-R7 | Over-abstraction (ports with one implementation) | Medium | Low | Port only when there is a second implementation, a test seam, or an infrastructure boundary |
| BE-R8 | Third-party package licence/maintenance changes | Medium | Medium | Minimal dependency list; licence check in CI |

## 4. Testing requirements
| ID | Test | Gate |
|---|---|---|
| BE-T1 | Architecture tests (layering, DAG) — [system-architecture.md SA-T1/2](system-architecture.md) | CI |
| BE-T2 | **Domain unit tests**: set operations (SRS §2.5 worked example), snapshot ordering, entitlement rules; property-based tests for set algebra (idempotence, commutativity, partition: M∪NFB∪YDFB reconstructs F∪G) | CI |
| BE-T3 | **Handler tests with fakes** for each use case incl. every failure code | CI |
| BE-T4 | **Pipeline tests**: order of decorators; no handler runs unauthenticated; commands without idempotency key rejected | CI |
| BE-T5 | **Token lifecycle tests**: expiry, wrong alg/`none`, wrong audience, tampered claims, rotation, reuse → family revocation, replay within window returns same successor, replay outside window revokes, logout/password-change/deletion revoke, clock-skew boundaries | CI |
| BE-T6 | **Authorization/isolation suite**: for every endpoint, user B cannot read/modify user A's objects; 404 indistinguishable; global filter cannot be bypassed (AC-ISO-01) | CI, mandatory |
| BE-T7 | **Error-contract tests**: every error code appears in the catalogue and in OpenAPI; problem-details shape; no stack trace leakage; field-error format | CI |
| BE-T8 | **API contract tests**: OpenAPI diff gate — breaking change to `/v1` fails the build | CI |
| BE-T9 | **Rate-limit and lockout tests** (AC-ACC-03) | CI |
| BE-T10 | **Security tests**: dependency vulnerability scan; secret scan; hostile archive corpus; log-redaction scan after RD-03 import (AC-SEC-02) | CI + pre-release pen-test (S-VUL-01) |
| BE-T11 | **Performance baselines** for import and key endpoints against NF-PERF targets (on reference environment) | scheduled + release gate |
| BE-T12 | **Resilience tests**: fault injection at each import step (AC-IMP-07) | integration |
