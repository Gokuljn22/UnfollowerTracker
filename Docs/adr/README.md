# Architecture Decision Records

ADRs capture significant technical decisions. An **Accepted** ADR is never edited in substance; to change a decision, write a new ADR that supersedes it and mark the old one **Superseded** (with a link).

Statuses: `Proposed` · `Accepted` · `Rejected` · `Superseded`.
Only the project owner moves an ADR from Proposed to Accepted.

| # | Title | Status | Date (IST) |
|---|-------|--------|------------|
| [0001](0001-modular-monolith-first.md) | Modular monolith first, microservices-ready | Proposed | 2026-12-10 14:35 |
| [0002](0002-bounded-contexts-and-modules.md) | Six bounded contexts / modules | Proposed | 2026-12-10 14:35 |
| [0003](0003-sql-server-schema-per-module.md) | SQL Server: one database, schema and DbContext per module | Proposed | 2026-12-10 14:35 |
| [0004](0004-snapshot-storage-and-import-handoff.md) | Snapshot storage model and Imports → Relationships hand-off | Proposed (open question) | 2026-12-10 14:35 |
| [0005](0005-api-and-worker-hosts.md) | Two hosts from one codebase: Api and Worker | Proposed | 2026-12-10 14:35 |
| [0006](0006-defer-redis-broker-gateway.md) | Defer Redis, message broker and API gateway; in-process events with transactional outbox | Proposed | 2026-12-10 14:35 |
| [0007](0007-project-layout-per-module.md) | Four projects per module; controllers live in the host | Proposed | 2026-12-10 14:35 |
| [0008](0008-mobile-feature-architecture.md) | Mobile: feature-based, three layers per feature | Proposed | 2026-12-10 14:35 |
| [0009](0009-backend-clean-architecture-security-api.md) | Backend: Clean Architecture, SOLID, token security, API standards (Principle 1) | Proposed — direction approved; D-05/D-10 open | 2026-12-10 15:51 |
| [0010](0010-mobile-feature-architecture-state-offline.md) | Mobile: feature architecture, state, offline-aware data access (Principle 2) | Proposed — direction approved; needs SP-2 | 2026-12-10 15:51 |
| [0011](0011-relational-database-architecture.md) | Relational database: normalised, measured, isolated (Principle 3) | Proposed — D-01, D-06 approved; **blocked on SP-1 evidence** | 2026-12-10 15:51 |
| [0012](0012-modular-monolith-system-architecture.md) | Modular monolith: leveled graph, contracts, outbox, synchronous ingestion (Principle 4) | Proposed — D-08 approved in principle, cycle-free verified | 2026-12-10 15:51 |
| [0013](0013-offline-and-synchronization.md) | Offline-first: server of record, read models, intent outbox (Principle 5) | Proposed — slices (D-12) approved; lease proposal only | 2026-12-10 15:51 |

Note (P-0007): ADR-0004 is *superseded in part* by 0011/0012. ADRs 0009–0013 record the owner's five architecture principles; 'direction approved' is the owner's baseline, the detailed decisions inside each still need explicit acceptance. See [architecture-baseline.md](../architecture/architecture-baseline.md).

Update (P-0008): **no ADR is Accepted.** Owner responses and acceptance conditions: [decision-register.md](../architecture/decision-register.md), [architecture-acceptance-checklist.md](../architecture/architecture-acceptance-checklist.md).

| [0014](0014-idempotency-key-design.md) | Idempotency-Key: transactional design, scope, provisional storage | Proposed (D-09 not approved) | 2026-12-11 |
| [0015](0015-session-model-and-revocation.md) | Session model, revocation, key-rotation overlap | Proposed | 2026-12-11 |
| [0016](0016-account-deletion-foundation.md) | Account deletion foundation (Phase A) and completion in Phase D | Proposed | 2026-12-11 |

Update (P-0009): SP-1 executed, SP-2 partial; ADR-0011 still Proposed pending the owner's sufficiency judgement; ADR-0013 D10 (lease) stays Proposed. See [consolidated-decision-review.md](../architecture/consolidated-decision-review.md).

## Template

```
# ADR-NNNN: Title
- Date/time:
- Status:
## Context
## Options considered
## Decision
## Reasons
## Advantages / Disadvantages
## Consequences
## Future considerations
```
