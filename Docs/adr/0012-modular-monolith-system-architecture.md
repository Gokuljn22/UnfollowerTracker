# ADR-0012: Modular monolith — leveled module graph, contracts, per-module outbox, synchronous ingestion

- **Date/time:** 2026-12-10 15:51 IST (prompt P-0007)
- **Status:** Proposed — direction approved by the owner (Principle 4); D-08 approved in principle and **verified** (cycle-free). **Not Accepted:** D-09 open; owner confirmation of the contract catalogue pending.
- **Detail document:** [system-architecture.md](../architecture/system-architecture.md)
- **Refines:** [ADR-0001](0001-modular-monolith-first.md), [ADR-0002](0002-bounded-contexts-and-modules.md), [ADR-0005](0005-api-and-worker-hosts.md), [ADR-0006](0006-defer-redis-broker-gateway.md). **Supersedes the hand-off part of** [ADR-0004](0004-snapshot-storage-and-import-handoff.md).

## Context
Owner baseline: well-structured modular monolith; independent modules; clear contracts; **no circular dependencies**; controlled cross-module communication; independent testing; future extraction; no premature distributed infrastructure.

A review of the earlier proposal found a **latent cycle**: Relationships consuming Imports' events while Imports needs Relationships' answers (tracked-account ownership, size-anomaly confirmation, snapshot outcome).

## Decision (approach)
| # | Decision |
|---|---|
| D1 | Six modules unchanged (ADR-0002) arranged in **levels**: Identity 0 → Billing 1 → Relationships 2 → Imports 3 → Notifications/Audit 4; a module references only lower-level `Contracts` |
| D2 | **Imports calls Relationships synchronously** through `Relationships.Contracts.ISnapshotIngestion` (`Stage`/`Commit`, idempotent on `ImportId`); lists stream in-process, with no staging copy in Imports; replaces "event + pull" |
| D3 | Facts travel as integration events via a **per-module outbox** (same transaction as state) and per-consumer **inbox**; one dispatcher in the Worker |
| D4 | Background jobs: **SQL-backed durable job tables with leases** (no broker, no library); behind `IBackgroundJobs` |
| D5 | Deletion fan-out via `UserDeletionRequested` and one generic upward `ModuleDeletionCompleted` event defined in SharedKernel |
| D6 | Hosts are the composition roots; one documented composition-only exception (`Sync` manifest aggregator) |
| D7 | Architecture tests (project refs, DAG/no-cycle, Contracts purity, schema ownership, endpoint folders) are the first CI stage |
| D8 | Extraction only on measured triggers (system-architecture §6); no Redis, broker or gateway until then |

## Options considered
Event-only hand-off (cycle risk) · synchronous contract call (chosen) · a separate "Workflow" module (extra module, rejected) · shared outbox table (rejected: couples modules) · broker now (rejected, ADR-0006) · microservices now (rejected, ADR-0001).

## Trade-offs
Imports and Relationships release together and a later split turns a call into a network call; per-module outbox means several tables to poll; SQL job queue limits job throughput (revisit by measure). See system-architecture §2.

## Risks
SA-R1…R7 in system-architecture §3. Highest: boundary erosion (SA-R1), single-database blast radius (SA-R3), Worker memory pressure (SA-R5).

## Testing requirements
System-architecture §4 (SA-T1…T9): architecture and no-cycle tests; module isolation with fakes; contract tests with public-surface snapshots; outbox/inbox crash tests; job lease tests; ingestion idempotency; deletion fan-out under module kill; periodic extraction rehearsal.

## Consequences
`dependency-rules.md` and `bounded-contexts.md` must be updated on acceptance. Outbox placement resolved (per module). The "Sync" composition endpoint is a recorded exception.

## Owner approval needed
D2 (new hand-off; conflict C-08), D3/D4 (per-module outbox, SQL job queue).

## Owner decisions 2026-12-10 (P-0008)
- **D-08 approved in principle** ("acceptable; verify no cycles and clear contracts"). Verification performed: [module-contracts.md §4](../architecture/module-contracts.md) — 14 edges, acyclic, 0 level violations, negative test confirms the old event-pull design was cyclic; contract catalogue in the same document.
- D-09 (per-module outbox/inbox/idempotency tables, SQL-backed job queue) not addressed — open.
- Consistency guarantees and recovery: [cross-module-consistency.md](../architecture/cross-module-consistency.md).

## Spike SP-1 finding — P-0009 (2026-12-10)
`ISnapshotIngestion.Stage` must commit the staged snapshot row **before** streaming membership data; a one-transaction variant deadlocked in 49 of 50 parallel ingests (SP-1 §3.4). Job-claim measurements support D-09 (0 duplicate claims; filtered index justified). D-09 remains open.

## Note — Phase A / P-0014
Interim, Identity-local `AuditEntry` and `IdempotencyRecord` tables are **provisional** and do not approve D-09; relocation procedure in [ADR-0014 §6](0014-idempotency-key-design.md) and [security/audit-trail.md](../security/audit-trail.md).
