# Cross-Module Data Consistency — Guarantees and Failure Recovery

- **Status:** PROPOSED — documents the owner-approved compromise (P-0008 item 3 / decision D-01): **foreign-key integrity inside each module; explicit contracts plus reconciliation for references between modules.**
- **Related:** [database-architecture.md](../database/database-architecture.md) (R10), [system-architecture.md §1.4–1.5](system-architecture.md), [module-contracts.md](module-contracts.md), [ADR-0011](../adr/0011-relational-database-architecture.md), [ADR-0012](../adr/0012-modular-monolith-system-architecture.md).

## 1. Principle
Within a module, the database enforces integrity (PK, FK, unique, check — including the composite foreign keys that prevent cross-account links). Across modules there are **no database foreign keys**; a reference is an opaque id whose validity is established **at write time through the owner's contract** and kept honest **afterwards by events and reconciliation**.

## 2. Inventory of cross-module references
| # | Reference (holder → owner) | Established by | Why it can go stale | Handling |
|---|---|---|---|---|
| X1 | Every module's `UserId` → Identity.User | Taken from the validated token (a live session proves the user existed) | User deleted; fan-out incomplete | `UserDeletionRequested` fan-out; reconciliation via `IUserDirectory.FilterExisting` |
| X2 | `Imports.Import.TrackedAccountId` → Relationships.TrackedAccount | `ITrackedAccounts.AssertOwned` at import creation | Tracked account deleted while an import is running | `TrackedAccountDeleted` event (lower → higher) cancels active imports; `Stage` returns `Rejected(tracked_account_gone)` |
| X3 | `Relationships.Snapshot.ImportId` → Imports.Import | Passed by Imports in `Stage` | Import record purged earlier | Used only for idempotency/traceability; dangling reference is harmless; reported by reconciliation, never user-visible |
| X4 | `Imports.Import.SnapshotPublicId` → Relationships.Snapshot | Returned by `Commit` | Snapshot later deleted | `SnapshotDeleted` event annotates the import; UI resolves through Relationships (404 → "snapshot deleted") |
| X5 | `Billing.Subscription.UserId` → User | token / `UserRegistered` | user deleted | deletion fan-out; subscription records kept only as long as legally required (Q-12/Q-17) in a non-identifying form |
| X6 | `Audit.ActorUserId` → User | event payload | user deleted | intentionally pseudonymous; no integrity requirement; minimal facts only |
| X7 | `Notifications.Preference.UserId` → User | token | user deleted | deletion fan-out |

## 3. Consistency guarantees (what a developer and a user can rely on)
| # | Guarantee |
|---|---|
| G1 | **Atomic within a module:** every command changes one module's data and writes that module's outbox events in **one transaction** — a state change without its event (or vice versa) cannot exist |
| G2 | **No distributed transactions:** cross-module effects are eventually consistent; no operation depends on two modules committing atomically |
| G3 | **At-least-once, idempotent delivery:** events may arrive more than once or late; every handler de-duplicates by message id (inbox) and is safe to repeat |
| G4 | **Per-aggregate ordering:** events about one aggregate are dispatched in order; no ordering across aggregates |
| G5 | **Bounded lag (target):** outbox dispatch p95 ≤ `OUTBOX_DISPATCH_LAG_P95_SECONDS` (5 s); alert when exceeded |
| G6 | **Orphans are never user-visible:** every user-facing read goes through the owning module with its user/account scope; a dangling reference yields "not found", never another user's data |
| G7 | **Snapshots are never partially visible:** ingest is stage-then-commit (db §8); visibility flips atomically |
| G8 | **Deletion converges:** each module hides data immediately and purges in batches; the request is "complete" only when every module has confirmed (F-DEL-04) |
| G9 | **Detectability:** any cross-module inconsistency that G1–G8 do not prevent is found by reconciliation within `RECONCILIATION_INTERVAL_HOURS` (24 h) |
| G10 | **Fail closed:** if Billing is unreachable, new work is limited to Free-level; premium is never granted on doubt |

## 4. Reconciliation job
| Aspect | Design |
|---|---|
| Owner | One job per module, in the Worker; each module checks **its own** references against the owner's contract (`FilterExisting`-style read-only queries) — never by reading another schema |
| Frequency | Daily (`RECONCILIATION_INTERVAL_HOURS`), plus a **mandatory run after every database restore** |
| Output | Counts of orphans by reference id (X1…X7) as metrics; sample ids (never usernames) in the operator log |
| Auto-repair | Only the safe class: data belonging to a user who is absent from Identity (or flagged deleted) is routed into the normal deletion path (hide → purge). Everything else is reported for an operator decision |
| Alert | Any non-zero X1/X2/X4 count on two consecutive runs; any X3 count above a threshold |
| Privacy | Reconciliation handles ids and counts only |

## 5. Failure scenarios and recovery
| # | Failure | Effect | Recovery behaviour |
|---|---|---|---|
| F1 | Crash after `Commit` but before Imports records `Completed` | Snapshot visible; import still "Processing" | Job lease expires → job re-runs `Commit(importId)` → idempotent, returns the same snapshot → status set; no duplicate (unique `(TrackedAccountId, ContentHash)` + importId) |
| F2 | Crash during `Stage` | Staged rows exist, invisible | Re-run `Stage` is idempotent; staged orphans purged after `CONFIRM_TTL` + grace |
| F3 | Dispatcher down | Notifications/Audit lag; snapshots unaffected | Backlog metric + alert; dispatcher resumes from the unsent outbox rows |
| F4 | Consumer fails repeatedly (poison message) | One subscriber blocked on that message | After `POISON_MESSAGE_MAX_ATTEMPTS` (10) the message moves to a dead-letter table with an alert; other messages continue; operator can replay after a fix |
| F5 | Duplicate delivery | Handler invoked twice | Inbox de-duplication; no double effect |
| F6 | Tracked account deleted while import running | Import cannot finish | `Rejected(tracked_account_gone)` → import `Failed(target_gone)`; upload file deleted; user informed |
| F7 | Deletion fan-out partially fails | Some modules still hold data (hidden) | Status "in progress"; failed module retried; user told; never reported complete early |
| F8 | Restore from backup | Deleted users reappear; recent events lost | Runbook: replay the **deletion ledger**, run reconciliation in all modules, re-dispatch from outbox rows present, accept loss of data after the restore point (RPO) and tell affected users when their last import is newer than the restore point |
| F9 | Billing unavailable during import | Limits unknown | Fail closed to Free-level limits for new imports; existing data untouched |
| F10 | Entitlement changes mid-import | Import accepted under old limits | Decision made at import creation is final for that import; next import re-checks |
| F11 | Reconciliation finds an unexplained orphan | Data inconsistency | Alert; operator decision; root-cause ticket; never silently deleted |
| F12 | Two commits race for one tracked account | Ordering conflict | Per-tracked-account application lock + unique constraints (db §8) |

## 6. Why not cross-schema foreign keys
They would couple module schemas (migrations, extraction, independent testing), force joint deploy order, and make "deletion by module" a cascading cross-module operation. The cost of the chosen approach is a reconciliation job and discipline at write time; the benefit is that Principle 4's extraction path stays real. If the owner later prefers the stricter alternative, the fallback is FK references to a single `identity.User` table only (loses extraction independence for every module) — not recommended.

## 7. Testing requirements
| ID | Test |
|---|---|
| CM-T1 | Kill the process after every step of Stage/Commit/status update: end state is consistent and idempotent (covers F1, F2) |
| CM-T2 | Inject duplicate, delayed and reordered events: single effect per message; per-aggregate order kept |
| CM-T3 | Poison message: dead-letter after N attempts, other traffic flows, replay works |
| CM-T4 | Create synthetic orphans of each kind X1…X7: reconciliation detects each; auto-repairs only the safe class; alerts fire |
| CM-T5 | Deletion fan-out with each module killed mid-way (AC-DEL-03) |
| CM-T6 | Restore drill including ledger replay and mandatory reconciliation (DB-T11) |
| CM-T7 | Billing outage: new imports limited to Free-level; no premium grant (G10) |
| CM-T8 | Architecture test: no module references another's schema; no cross-schema FK in migrations (SA-T1, DB-T1) |
