# ADR-0016: Account deletion foundation (Phase A) and completion in Phase D

- **Date/time:** 2026-12-11 (IST), prompt P-0014
- **Status:** **Proposed** — owner approved the Phase A foundation and ledger (P-0014 §7).
- **Plan:** [phase-a-implementation-plan.md §9](../development/phase-a-implementation-plan.md). **Relates:** ADR-0011 (deletion design, D-11 open), ADR-0012 (fan-out, D-09 open), SRS F-DEL-*.

## Decision
**Phase A (Identity only):** `DELETE /v1/users/me` (password re-authentication + `Idempotency-Key`) → one transaction: ledger row (`identity.DeletionRequest`, no personal data), revoke sessions, hard-delete Identity data of the user, mark completed, audit events → `202 {deletionRequestId}`. Admin deletion uses the same service. Last active admin protected. Irreversible.
**Status endpoint** `GET /v1/account-deletions/{id}` (anonymous because the deleted user cannot authenticate) — hardened as the owner required: **unguessable identifier** (random GUID v4/128-bit, not time-ordered), **rate limiting** (per IP, strict), **minimal output** (`status`, `requestedAt`, `completedAt` only), **uniform 404** for unknown ids, no user id/email/roles ever returned, `Cache-Control: no-store`, ledger rows pruned per retention.
**Phase D must complete** (explicit, not optional): `UserDeletionRequested` fan-out to every module; each module hides then purges its data; **verification** of deletion of **uploaded files (server and the device copy rules), caches (server caches; device cache wiped on revocation), snapshots, imports, idempotency records, audit PII, subscriptions links, backups ageing**, and confirmation events back to Identity before status becomes `Completed`; ledger replay after restore; out-of-app deletion route; deletion of store-subscription warning (F-SUB-11); proof by end-to-end tests that scan all stores for the user's data.
**Compatibility:** Phase A returns 202 and a status resource so clients need no change when Phase D makes completion asynchronous.

## Consequences / risks
Until Phase D, "delete my account" removes Identity data only — acceptable because no other user data exists yet; **this must not ship publicly before Phase D** (listed in release-blockers). Open: D-11 (pending-purge) and D-09 govern the fan-out design.
