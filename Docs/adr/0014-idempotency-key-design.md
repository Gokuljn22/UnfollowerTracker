# ADR-0014: Idempotency-Key — transactional design, scope and provisional storage

- **Date/time:** 2026-12-11 (IST), prompt P-0014
- **Status:** **Proposed.** Owner approved the *approach* for Phase A (P-0014 §6) and accepted **provisional** storage in the Identity schema. **D-09 (outbox/queue architecture) is NOT approved by this ADR.**
- **Plan:** [phase-a-implementation-plan.md §7](../development/phase-a-implementation-plan.md). **Relates:** ADR-0009 (API standards), ADR-0011 (database), ADR-0012 (outbox, open D-09), ADR-0013 (offline retry).

## Context
Clients (especially the offline outbox) retry. State-changing calls must have **effectively-once database effects** when retried or duplicated.

## Decision
1. **Scope and uniqueness.** Key = `(authenticated UserId, Idempotency-Key)`, 16–64 chars `[A-Za-z0-9_-]`. Primary key of the record. A key can never match another user's record (no cross-user replay or probing).
2. **Request fingerprint.** SHA-256 over `method + route template + canonical JSON body` (properties sorted, whitespace insignificant, route values included). Same key + different fingerprint → `422 idempotency.key_reuse`. Bodies are **not** stored, only the hash.
3. **Exactly-once mechanism.** The endpoint filter executes the handler inside **one database transaction** (inside the EF execution strategy because retry-on-failure is on) that also inserts the idempotency record; a transaction-scoped `sp_getapplock` on `hash(userId,key)` serialises concurrent duplicates. Business change and record commit or roll back together.
4. **Concurrent duplicates.** The second request waits on the lock (≤ 10 s), then replays the completed result; if the first is still running → `409 idempotency.in_progress` with `Retry-After`. A unique-key violation (a race around the lock) rolls back and replays.
5. **Retry behaviour / what is stored.** Stored: `2xx` and deterministic `404/409/422`. **Not stored** (key released, retry re-executes): `5xx`, `401`, `403`, `429`, cancelled requests, unexpected exceptions (the transaction rolled back, so nothing happened).
6. **Failed transactions.** Any failure rolls back business change and record together; no "recorded but not applied" or "applied but not recorded" state is possible for database effects.
7. **Replay authorization.** The filter runs **after** authentication and authorization on the *current* request; a replay is returned only if the caller is still authenticated, still authorized for the route, and owns the key. A user who lost the Admin role cannot replay an earlier admin result.
8. **Minimal personal data.** Records store `ResponseStatus`, content type, `ResourceKind` + `ResourceId` (for created/updated resources) and, for problem responses, only `code` and `title`. **User/Role representations are not stored**; on replay the current representation is re-read (so replay never resurrects stale or deleted personal data; if the resource no longer exists, the replay returns the stored status and `Location` without a body). **Token-bearing endpoints (register, login, refresh) are excluded entirely.**
9. **Expiry and cleanup.** TTL per endpoint group, default **24 h** for Identity admin/user endpoints (7 days is reserved for offline-queued user commands in later modules). Opportunistic batched cleanup (≤ 500 expired rows on 1 in 50 inserts and at startup) until a worker exists; `ExpiresAt` index only if measured necessary. Per-user cap on live records (default 1,000) → `429`.
10. **Modes.** `Idempotency:Mode = Off | Optional | Enforce` (default Enforce in Development/CI); missing key under Enforce → `400 idempotency.key_required`.
11. **External side effects are NOT covered.** Database effects are effectively-once. **Emails, push notifications, store calls and background jobs are outside this transaction**; each must have its own deduplication: a deterministic **message/deduplication id derived from the command's idempotency key** stored with the outbox/job row and checked by the consumer/provider (inbox), and "at-least-once delivery, idempotent handler" semantics. Phase A has no external side effects; this rule binds the outbox/worker design (D-09) and every later module.

## 6. Provisional ownership and how it can move
The table `identity.IdempotencyRecord` (and `identity.AuditEntry`, see security/audit-trail.md) is placed in the Identity schema **provisionally**, consistent with the per-module direction of ADR-0011/0012 but **without approving D-09**. If D-09 ends up with a shared/infrastructure schema or a different queue/outbox shape:
| Change | Procedure |
|---|---|
| Move table to another schema/module | expand → copy rows (`INSERT…SELECT`, ≤ 24 h of data, or simply let records expire) → switch the store adapter → drop old table; no API change |
| Replace with a shared building-block store | the store is behind `IIdempotencyStore`; only the Infrastructure adapter and mapping change |
| Records use `UserId` as a plain id (no cross-schema FK) | no relational change needed when relocating |
| Short TTL (24 h) | data loss during a move is bounded and harmless (worst case: a duplicate request re-executes within the move window) |

## Options considered
A) reserve → execute → complete (leaves in-progress rows after a crash; needs timeouts; can double-execute) — rejected; B) same-transaction record (chosen); C) database-level only via natural unique constraints (insufficient for generic endpoints); D) store full responses (rejected: personal data).

## Consequences / risks
Transaction wrapper + EF retry interaction (dedicated fault-injection tests); lock wait adds latency under duplicate bursts (bounded 10 s); enforcement is a behavioural change to unreleased v1 (no clients yet).

## Testing requirements
Decision table (all outcomes), canonicalisation property tests, 50 concurrent identical requests → one effect, fault injection after business write / before commit, cross-user key isolation, replay after role removal, no PII/tokens in table, TTL/cleanup/cap, mode switches.
