# Database Documentation

> **Update (P-0007):** the logical model, index policy, concurrency, migration, backup and deletion design are in [database-architecture.md](database-architecture.md) (ADR-0011, Proposed, blocked on spike SP-1). The statements 'no cross-schema FKs' and 'soft delete is not used' below are under owner review (conflicts C-01, C-10 in [architecture-baseline.md](../architecture/architecture-baseline.md)).

> **Status: PLANNED — no schema, tables, ERD or migrations exist.** This file records the agreed principles; the ERD, table catalogue, index strategy and migration history are added when each module's data model is designed and implemented.

## Platform
Microsoft SQL Server, accessed through Entity Framework Core ([ADR-0003](../adr/0003-sql-server-schema-per-module.md)).

## Ownership (planned)
| Schema | Owner module |
|---|---|
| `identity` | Identity |
| `imports` | Imports |
| `relationships` | Relationships |
| `billing` | Billing |
| `notifications` | Notifications |
| `audit` | Audit |

Outbox/inbox table placement (per module vs `shared`): open, decided at implementation.

## Rules
- One DbContext per module, mapping only its schema; separate migration history per module.
- No cross-schema foreign keys, joins or views. References between modules are plain ids.
- Every user-owned table has `UserId`; all queries are scoped by it centrally.
- Timestamps in UTC. Soft delete is **not** used for user data (deletion must be real).

## Open design question
Snapshot storage volume and format: [ADR-0004](../adr/0004-snapshot-storage-and-import-handoff.md).

## Sections to be added as work happens
- ERD (Mermaid) per module — *pending*
- Table/column catalogue with PK/FK — *pending*
- Indexing strategy and query decisions — *pending*
- Migration history log — *pending (no migrations yet)*
- Retention policy — *pending; direction: no raw uploaded file retained after processing; snapshot count bounded by plan; full deletion on request*
- Backup and recovery — *pending; to be defined with the hosting decision (RPO/RTO, restore tests)*
