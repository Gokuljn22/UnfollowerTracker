# Bounded Contexts and Module Boundaries

> **Update (P-0007, 2026-12-10):** parts of this document are superseded by the Step 3 architecture set — see [architecture-baseline.md](architecture-baseline.md) (conflicts and decisions), [system-architecture.md](system-architecture.md) and ADR-0009…0013. Unchanged sections remain valid as proposals.

> The 'Publishes/Consumes' columns for Imports and Relationships are replaced by the leveled graph and the `ISnapshotIngestion` contract in system-architecture.md §1.3–1.6.

> Status: PLANNED ([ADR-0002](../adr/0002-bounded-contexts-and-modules.md), Proposed). No module code exists yet.

| Module | Owns (data/invariants) | Publishes (integration events, planned) | Public API (sync, planned) | Consumes |
|---|---|---|---|---|
| **Identity** | accounts, credentials, sessions/refresh tokens, profile | `UserRegistered`, `UserDeletionRequested` | none | — |
| **Imports** | import jobs, upload intake, validation, parsed staging data | `ImportParsed`, `ImportFailed` | read parsed lists (streamed) for Relationships | `UserDeletionRequested` |
| **Relationships** | snapshots, follower/following sets, comparisons, categories, ignore list, dashboard read models | `SnapshotCreated` | none (queries are served by its own endpoints) | `ImportParsed`, `UserDeletionRequested` |
| **Billing** | plans, subscriptions, entitlements, Play purchase verification | `SubscriptionChanged` | `IEntitlementsQuery` (plan limits) | `UserRegistered`, `UserDeletionRequested` |
| **Notifications** | preferences, delivery log | — | none | `SnapshotCreated`, `ImportFailed`, `SubscriptionChanged` |
| **Audit** | append-only audit entries | — | none | security-relevant events from all modules |

Event and interface names above are provisional and become final when each module is designed.

## Rules of the boundary
1. A module reads and writes **only its own schema**.
2. Other modules see only `Contracts` (events, small interfaces, id types). Never Domain, Application or Infrastructure.
3. Cross-module references are by id; no foreign keys across schemas.
4. Cross-module consistency is eventual, delivered by outbox events with idempotent handlers.
5. Entitlement checks go through `Billing.Contracts`; **the server enforces plan limits**, never only the client.
6. Account deletion: Identity emits `UserDeletionRequested`; every module deletes its own user data and (where required) confirms.

## Notes on specific boundaries
- *Imports vs Relationships:* Imports understands the export file format; Relationships understands relationship semantics. The hand-off of large lists is an open decision ([ADR-0004](../adr/0004-snapshot-storage-and-import-handoff.md)).
- *Relationships internals:* organized by aggregate (Snapshots, Comparisons, IgnoredAccounts). Dashboard/analytics are queries within this module, not a separate module.
- *Audit* is deliberately separate: different retention, append-only, must survive module data deletion rules (audit stores minimal, non-sensitive facts).
