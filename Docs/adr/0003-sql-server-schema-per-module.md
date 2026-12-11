# ADR-0003: SQL Server — one database, schema and DbContext per module

- **Date/time:** 2026-12-10 14:35 IST
- **Status:** Proposed
- **Update 2026-12-10 15:51 IST (P-0007):** Refined by [ADR-0011](0011-relational-database-architecture.md): per-module outbox/inbox/idempotency tables (open item resolved), and two rules need owner re-decision — cross-schema FKs (conflict C-01) and the 'no soft delete' wording (C-10).

## Context
SQL Server and EF Core are mandated. Modules must own their data so a module can later move to its own database.

## Options considered
1. One shared DbContext and schema.
2. **One database, one schema per module, one DbContext per module.**
3. One database per module immediately.

## Decision
Option 2. Schemas: `identity`, `imports`, `relationships`, `billing`, `notifications`, `audit`, plus `shared` for the outbox/inbox tables if they are not per module (open detail; decide at implementation). Each module has its own DbContext and its own migration history table (`__EFMigrationsHistory` in the module schema).

Rules:
- No foreign keys across schemas. Cross-module references are plain ids (e.g. `UserId`).
- No cross-module joins, views or direct SQL on another module's schema. Use `Contracts`.
- Every user-owned table carries `UserId` and every query is scoped by it (see security doc).

## Reasons
Keeps local transactions and one backup/restore unit now; moving a schema to its own database later is a connection-string change plus data migration, not a redesign.

## Advantages / Disadvantages
- (+) Ownership enforced by schema and by architecture tests.
- (+) Cheap operations compared with N databases.
- (−) Cross-module consistency is eventual (events + outbox), not transactional.
- (−) A noisy module can still affect the shared database (mitigated later by extraction).

## Consequences
Cross-module reporting needs explicit read models. Account deletion is orchestrated through events handled by each module.

## Future considerations
Partitioning and compression for the largest tables ([ADR-0004](0004-snapshot-storage-and-import-handoff.md)); read replicas for Relationships queries.
