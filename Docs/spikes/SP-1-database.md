# SP-1 — Database: normalised snapshot model at scale

- **Status:** EXECUTED 2026-12-10 — see [SP-1-results.md](SP-1-results.md). **Gates ADR-0011** (owner: "SP-1 must provide sufficient evidence before ADR-0011 can be accepted").
- **Protocol:** [README.md](README.md) (isolation rules and report structure apply in full).
- **Related:** [database-architecture.md §5–§8](../database/database-architecture.md), ADR-0011, ADR-0012.

## 1. Objective and hypotheses
Determine whether the **normalised membership model** (one row per snapshot/direction/account with a username dictionary and composite same-account foreign keys) meets the product's performance, storage and operability targets, with **no denormalisation and no performance indexes beyond baseline constraints** (owner decisions D-06/D-16).

| H | Hypothesis (falsifiable) | Pass threshold (proposed; owner may amend) |
|---|---|---|
| H1 | Bulk-staging 100k membership rows completes quickly | ≤ 10 s (p95 over ≥ 10 runs) |
| H2 | Comparison of two 100k-entry snapshots by set differences uses merge joins and meets NF-PERF-08 | ≤ 3 s p95, no sort/hash spill in actual plan |
| H3 | First page of a category list (e.g. not-following-back) at 100k | ≤ 150 ms p95 (DQ-01) |
| H4 | Deleting a 100k-row snapshot in batches does not block readers and does not bloat the log disproportionately | ≤ 30 s; reader p95 degradation < 20 %; log growth within the stated budget |
| H5 | 50 parallel ingests (different tracked accounts) and one contended account behave correctly | no deadlock storms; per-account ordering preserved; throughput recorded |
| H6 | Storage per snapshot is within the capacity budget | measured bytes/row (data+index) with and without page compression compared to the budget set by the owner (Q-13); extrapolation table to 10⁹ and 10¹⁰ rows with stated uncertainty |
| H7 | Composite same-account foreign keys are affordable | cost vs the surrogate variant A′ (db §5) in bytes/row and load time |
| H8 | Timeline query with counts computed on the fly (no stored counts) meets target | DQ-05 ≤ 300 ms at plan-limit history (candidate D-1 stays unused if met) |
| H9 | RCSI + bulk load + purge stay within tempdb/log budgets | measured |
| H10 | Row-level security (candidate) overhead is acceptable | ≤ 10 % on DQ-01/09 or recommendation to defer |

## 2. Scenarios
| ID | Scenario | Notes |
|---|---|---|
| S1 | Stage + commit one snapshot at sizes 1k, 10k, 100k, 1M per list | two directions per snapshot |
| S2 | Category lists DQ-01/02 at each size, cold and warm cache, first/deep keyset pages | |
| S3 | Comparison DQ-03 for pairs with 1 %, 10 %, 50 % churn | |
| S4 | Timeline DQ-05 with 5, 30, 60 snapshots | |
| S5 | Substring search DQ-11 (scan expectation) at 100k | alternatives noted for report |
| S6 | Batched purge DQ-12 of a snapshot, a tracked account, a user with 60 snapshots | during concurrent reads |
| S7 | Concurrency: 50 parallel stage/commit on different accounts; 10 racing on one account | tests application lock + unique constraints |
| S8 | Job/outbox/idempotency queries DQ-06…DQ-10 at 10⁵–10⁶ rows | verifies baseline needs no extra indexes |
| S9 | Population: 1,000 and 10,000 users × 5 snapshots, then scale extrapolation | |
| S10 | Variants: with/without page compression; composite FK vs surrogate; with/without RLS | |
| S11 | Recovery: kill mid-stage, mid-commit, mid-purge → consistent state | |
| S12 | Execution-plan capture for every query (actual plans, IO/time, Query Store) per plan procedure db §6.2 | |

## 3. Representative data
Synthetic generator calibrated with: list-size distribution (median ~1k, long tail to 1M — to be replaced by real distributions when Q-2/Q-13 provide data), username character distribution consistent with the assumed pattern (Q-9), realistic churn between snapshots (1–10 %), follow-timestamp presence both ways, plus adversarial skew (one huge account among many small ones to test parameter sniffing). The report must state how far the synthetic data is from real data.

## 4. Environment (to be recorded in the report)
A disposable SQL Server instance on a machine resembling the proposed production class (CPU, RAM, storage type); exact edition/version (RLS and compression availability depends on edition — **verify** against the owner's hosting decision Q-18). No shared or hosted database; no changes to `deploy/`.

## 5. Measurements
Latency percentiles (p50/p95/p99) over ≥ 10 runs per scenario, throughput, actual execution plans (operators, spills, estimated vs actual rows), logical reads, CPU, memory grants, tempdb/log growth, lock waits/deadlocks, storage (data, index, compression ratio), purge duration and reader impact.

## 6. Decision rules (what the result means)
| Outcome | Consequence |
|---|---|
| All of H1–H9 met | Recommend accepting the normalised baseline in ADR-0011 (owner decides) |
| Storage/volume fails only | Apply remedies in order: page compression → partitioning → (owner decision + ADR) validity-interval model → (owner decision + ADR) blob; each with its own measurement |
| Query targets fail | Index/plan analysis per db §7 with logged evidence; add an index or denormalised column **only** with measured benefit/cost and an ADR |
| Concurrency/deletion fail | Redesign staging/purge; re-run |
| H10 fails | Keep RLS as not adopted |

## 7. Outputs
Report per [README.md §2](README.md) with an explicit "Impact on ADRs" section covering ADR-0011 (D1–D10), ADR-0012 (ingestion contract), ADR-0013 (pack sizes); candidates I-1…I-6 and D-1/D-2 each marked *needed / not needed* with evidence; capacity estimate table for the owner's Q-13.

## 8. Risks of the spike
Synthetic data bias; hardware unlike production; engine edition differences; cache effects — mitigations: multiple runs, cold/warm separation, explicit statement of limits; re-run on the production-class environment before launch (release gate DB-T6).

## 9. Results
Executed — see [SP-1-results.md](SP-1-results.md).
