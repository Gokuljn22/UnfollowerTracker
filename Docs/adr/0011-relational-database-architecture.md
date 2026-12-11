# ADR-0011: Relational database architecture — normalised, measured, isolated

- **Date/time:** 2026-12-10 15:51 IST (prompt P-0007)
- **Status:** Proposed — direction, D-01 (FK compromise), D-06 (normalised baseline) and the SP-1 gate approved by the owner. **Not Accepted:** the owner requires sufficient SP-1 evidence first; D-07, D-09, D-11 and Q-9/Q-13/Q-18/Q-6 open.
- **Detail document:** [database-architecture.md](../database/database-architecture.md)
- **Supersedes in part:** [ADR-0004](0004-snapshot-storage-and-import-handoff.md) (storage lean toward blobs; hand-off option "Y" — see ADR-0012). **Refines:** [ADR-0003](0003-sql-server-schema-per-module.md).

## Context
Owner baseline: correct relationships; PK/FK integrity; appropriate normalisation; transaction integrity; concurrency control; query-plan analysis; carefully designed indexes; efficient pagination; isolation between users; migration and backup strategies; historical data management; retention and deletion. **No index or denormalisation without measurable justification.**

## Decision (approach)
| # | Decision |
|---|---|
| D1 | Third-normal-form logical model; one schema and DbContext per module (ADR-0003); membership stored one row per (snapshot, direction, account) with a per-tracked-account username dictionary |
| D2 | Integrity by constraints: PKs, uniques, in-schema FKs, **composite FKs** that make cross-account links impossible, CHECKs |
| D3 | Comparisons, counts and category lists are **derived**, not stored; each possible stored derivation is a named CANDIDATE gated by evidence |
| D4 | Index policy: only PK/clustering/unique constraints at baseline; everything else a CANDIDATE with a logged trigger, plan and cost evidence |
| D5 | Transactions: two-phase ingest (stage, then short commit under a per-tracked-account application lock), RCSI, rowversion optimistic concurrency, compare-and-set status transitions, deadlock retry |
| D6 | Keyset pagination with signed opaque cursors |
| D7 | Isolation: UserId on top-level tables, FK chains below, EF global filters, row-level security as CANDIDATE defence in depth, mandatory isolation tests |
| D8 | Migrations per module, idempotent scripts, expand/contract, never auto-migrate in production |
| D9 | Deletion: pending-purge marker (instant inaccessibility) + batched physical purge + **deletion ledger** replayed after restores; backups age out in `DELETE_BACKUP_DAYS` |
| D10 | Backup targets RPO ≤ 1 h, RTO ≤ 4 h (pending Q-40), encrypted, restore drills |

## Options considered
Row-per-membership (chosen baseline) · interval/episode model · blob per snapshot (previous lean) · partitioning/compression (first remedy) · schema-per-user (rejected: unmanageable) · cross-schema FKs (see conflict C-01 — **owner choice**).

## Trade-offs
Largest table ≈ 10⁹ rows at the launch-load *assumption*; read-time computation instead of stored results; composite-FK storage cost; RCSI tempdb load; pending-purge needs a precise definition versus the "no soft delete" rule. See database §13.

## Risks
DB-R1…R10 in database §14. Highest: volume (DB-R1), isolation bug (DB-R6), restore resurrects deleted users (DB-R7).

## Testing requirements
Database §15 (DB-T1…T12): schema-ownership test; real-SQL-Server integration tests for constraints and concurrency; isolation at SQL level; **execution-plan tests for DQ-01…12**; spike thresholds as release gate; ingest atomicity under kill; pagination stability; migration upgrade/overlap tests; deletion and ledger-replay tests; monthly restore drill; retention job tests.

## Consequences
No schema DDL is written until this ADR is accepted. ADR-0004 status becomes *Superseded in part*. Open questions that gate acceptance: Q-9 (normalisation/collation), Q-13 (scale), Q-18 (hosting), Q-6 (retention), Q-5/Q-26/Q-27 (limits), C-01 (cross-module FK policy).

## Owner approval needed
D-01 (cross-module FK policy), D-06 (row-per-membership baseline with measurement gates), D-07 (logical isolation interpretation), D-11 (pending-purge marker vs "no soft delete").

## Owner decisions 2026-12-10 (P-0008)
- **D-01 approved:** FK integrity inside each module; explicit contracts plus reconciliation across modules — see [cross-module-consistency.md](../architecture/cross-module-consistency.md) (guarantees G1–G10, failure scenarios F1–F12).
- **D-06 approved:** normalised snapshot records are the baseline. **No blob storage or denormalisation without measured evidence and a documented ADR** (candidates D-1/D-2 remain gated).
- **D-16 approved:** *"SP-1 must provide sufficient evidence before ADR-0011 can be accepted."* Plan: [SP-1-database.md](../spikes/SP-1-database.md) (approved as an isolated, throw-away experiment; not executed).
- Open: D-07 (isolation interpretation), D-11 (pending-purge vs "no soft delete"), D-09 (outbox/idempotency tables), Q-9, Q-13, Q-18, Q-6.

## Spike SP-1 executed — P-0009 (2026-12-10)
Report: [SP-1-results.md](../spikes/SP-1-results.md). **Status stays Proposed** pending the owner's judgement of sufficiency. Evidence: model direction holds (comparison 100k ≈ 0.3 s; keyset first page < 10 ms; ≈ 26 B/entry compressed); proposed rule changes — two-transaction staging (mandatory; single transaction deadlocked 49/50), dictionary-ordered keyset, PAGE compression, filtered job-ready index I-2 justified, I-1/I-3…I-6/D-2 not justified, D-1 conditional on history limit. Gaps: purge impact on readers inconclusive, 1M variance undiagnosed, tempdb unmeasured, Express-class engine.
