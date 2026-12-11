# Module Contracts and Dependency Verification

- **Status:** PROPOSED — records the contract catalogue and the result of the dependency-cycle verification requested by the owner (P-0008 item 8). Names are provisional until each module is designed.
- **Related:** [system-architecture.md](system-architecture.md), [ADR-0012](../adr/0012-modular-monolith-system-architecture.md), [dependency-rules.md](dependency-rules.md).

## 1. Contract rules
1. A module's `Contracts` project is its only public surface: interfaces (synchronous calls), DTOs/records, integration events, id types. No logic, no references to other `Contracts` projects.
2. **Synchronous contracts** are owned by the **lower-level** module that implements them; callers are higher-level.
3. **Events** flow from lower-level publishers to higher-level subscribers. The one upward message is `ModuleDeletionCompleted`, defined in `SharedKernel` (no module-to-module reference).
4. Every synchronous command is idempotent on a caller-supplied key; every event carries a message id (inbox de-duplication), a type + schema version, `occurredAt`, and only identifiers and counts — **never username lists**.
5. Contracts evolve additively (new optional fields/new event versions); breaking changes need a new interface/event version and a deprecation period. A public-surface snapshot test enforces this (SA-T4).
6. Error semantics are part of the contract: each call returns a `Result` with stable error codes listed here.

## 2. Contract catalogue (provisional names)

### 2.1 Level 0 — Identity
| Kind | Name | Purpose | Callers / subscribers | Failure semantics |
|---|---|---|---|---|
| Query | `IUserDirectory.FilterExisting(userIds)` | Reconciliation: which ids belong to live (or deleting) users | all modules (reconciliation jobs) | read-only; unavailable → job retries |
| Event | `UserRegistered` | New account | Billing (default plan), Audit | at-least-once |
| Event | `UserDeletionRequested(userId, requestId)` | Start of deletion fan-out | **all modules** | handler idempotent on `requestId` |
| Event | `SessionRevoked(userId, sessionId, reason)` | Logout, reuse detection, password change | Audit; Notifications (optional) | — |
| SharedKernel event | `ModuleDeletionCompleted(module, requestId)` | Deletion progress | Identity | — |

### 2.2 Level 1 — Billing
| Kind | Name | Purpose | Callers | Failure semantics |
|---|---|---|---|---|
| Query | `IEntitlements.Get(userId)` → plan, limits, capabilities, state | Gate features and size/rate limits | Relationships, Imports, hosts | Unavailable → fail closed to Free-level limits for **new** work, never grant premium |
| Query (Slice 3) | `IEntitlementLease.Issue(userId, deviceId, sessionId)` | Signed offline lease (proposal) | Api host | See offline §9 |
| Event | `SubscriptionChanged(userId, state, effectiveAt)` | Entitlement change | Relationships (view limits), Notifications, Audit | at-least-once; consumers recompute from `IEntitlements` rather than trusting payload |

### 2.3 Level 2 — Relationships
| Kind | Name | Purpose | Callers | Failure semantics |
|---|---|---|---|---|
| Query | `ITrackedAccounts.AssertOwned(userId, trackedAccountId)` | Ownership and limit check at import creation | Imports | `tracked_account.not_found` (indistinguishable from not-owned) |
| Command | `ISnapshotIngestion.Stage(importId, userId, trackedAccountId, exportDate, lists stream)` → `Staged`/`NoChange`/`Anomaly`/`Rejected(code)` | Write a staged snapshot (invisible) | Imports (Worker) | Idempotent on `importId`; stream abort ⇒ nothing visible |
| Command | `ISnapshotIngestion.Commit(importId)` → `snapshotPublicId` | Atomically make staged snapshot visible | Imports | Idempotent: repeat returns same snapshot |
| Command | `ISnapshotIngestion.Discard(importId)` | Remove staged data | Imports | Idempotent |
| Query | `IRelationshipsVersions.Get(userId)` | Per-tracked-account version stamps for the sync manifest | Api `Sync` composition endpoint | read-only |
| Event | `SnapshotCommitted(userId, trackedAccountId, snapshotPublicId, importId, counts)` | Fact | Notifications, Audit | at-least-once |
| Event | `SnapshotDeleted(...)`, `TrackedAccountDeleted(...)` | Deletion facts | Imports (cancel/annotate), Audit | at-least-once |

### 2.4 Level 3 — Imports
| Kind | Name | Purpose | Callers | Failure semantics |
|---|---|---|---|---|
| Query | `IImportStatuses.Get(userId, …)` | Status stamps for sync manifest | Api `Sync` endpoint | read-only |
| Event | `ImportCompleted`, `ImportFailed(category)`, `ImportAwaitingConfirmation` | Facts | Notifications, Audit | at-least-once; no list data |

### 2.5 Level 4 — Notifications, Audit
No `Contracts` required (nobody depends on them); they subscribe to events only. Audit writes only minimal facts.

### 2.6 Host-level composition exceptions (documented, no business logic)
`Api/Endpoints/Sync` aggregates version stamps by calling `IRelationshipsVersions`, `IImportStatuses`, `IEntitlements` (and the lease issuer in Slice 3).

## 3. Event schema rules
Envelope: `messageId`, `type`, `schemaVersion`, `occurredAt`, `userId`, `correlationId`, payload (ids/counts/enums). Ordering is guaranteed **per aggregate id** only. Consumers must tolerate duplicates and out-of-order delivery across aggregates.

## 4. Dependency verification (requested by the owner)
**Method:** the module graph (synchronous contract references **and** event subscriptions) was encoded and analysed with a small throw-away script kept outside the repository (documentation tooling only; no product code). Checks: topological sort (cycle detection), the "reference only lower-level modules" rule, the leaf rule for Notifications/Audit, and a negative test using the previous design.

**Result (run 2026-12-10):**
| Check | Result |
|---|---|
| Edges analysed | 14 (calls + event subscriptions) |
| Topological order | Identity → Billing → Relationships → Imports → Notifications → Audit |
| **Cycle free** | **Yes** |
| Edges that violate "depend only on a lower level" | 0 |
| Level-4 modules depended on by others | 0 |
| Negative test: previous event-pull design (Relationships consuming Imports while Imports consumes Relationships) | **Detected as cyclic** — confirms the checker works and confirms why the design changed (C-08) |

**Limits of this verification:** it checks the *designed* graph, not code (none exists). From implementation onward the same rules are enforced by architecture tests SA-T1/SA-T2 in CI; the first CI stage must fail the build on any cycle, upward reference, or Contracts-to-Contracts reference.

## 5. Contract clarity — remaining gaps
Exact DTO shapes, error-code lists and event payloads are written when each module is designed in detail (after approval). Open design points: payload of `Anomaly` (counts only), the `Sync` composition endpoint's ownership, and whether `IUserDirectory` is better named `IUserExistence` (naming only).
