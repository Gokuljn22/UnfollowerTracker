# SP-1 Results — Database: normalised snapshot model

- **Executed:** 2026-12-10, about 16:15–17:19 IST. **Status:** executed; evidence below is **directional** (see §5). Plan: [SP-1-database.md](SP-1-database.md). Protocol: [README.md](README.md).
- **Isolation compliance:** disposable SQL Server LocalDB instance `SP1Spike` (created and **deleted** by the spike); all scripts, data and outputs in the session scratchpad outside the repository; **no** change to `backend/`, `mobile/`, `deploy/`, `.github/`, configuration, any existing database or any production schema; no package installed (only tools already present on the machine were used). Data files deleted; scripts and raw outputs remain in the scratchpad until you accept this report. Verified: no files outside `Docs/` were created in the project.
- **Environment:** Windows 11, 12th-gen Core i5-1235U (8 CPUs visible to the engine), 15.7 GB RAM, SSD; SQL Server 2019 (15.0.4382) **Express-edition engine via LocalDB**; RCSI on; PAGE compression as stated; IDE and other desktop software running concurrently (not a quiet machine).

## 1. Objective and hypotheses
As planned: does the normalised membership model (row per snapshot/direction/account, username dictionary, composite same-account foreign keys) meet targets with **no denormalisation and no performance indexes beyond baseline constraints**?

## 2. Scenarios and data
Synthetic generator (set-based, deterministic): username dictionary ≈ 1.6 × list size per tracked account, hash-derived lowercase names of 10–28 chars (avg 20) with `.`/`_`; follow dates; per-snapshot churn ≈ 7.5 % (new/lost followers each ≈ 7.5k of 98k). Three model variants: **V1** composite FK with GUID account id (the proposal), **V2** composite FK with int surrogate, **V3** simple FKs only. Datasets: reference tenant 100k/100k × 5 snapshots (978,051 rows per variant); one tenant 1,000,000/1,000,000 × 2 snapshots; one tenant 100k × 60 snapshots; 1,000 tenants of 1k × 5 snapshots; (table total reached ≈ 27 M rows). Every query was run 5–10 times warm (and cold where stated); actual plans captured.

## 3. Measured results

### 3.1 Storage (H6, H7)
| Variant | Uncompressed bytes/row (membership only) | Uncompressed incl. required dictionary indexes (B/entry) | **PAGE-compressed incl. dictionary (B/entry)** |
|---|---|---|---|
| V1 composite FK, GUID | 63.5 | 98.8 | **26.0** |
| V2 composite FK, int | 51.3 | 80.6 | 25.9 |
| V3 simple FKs | 46.9 | 70.9 | 23.9 |
Compression ratio ≈ 3.7–4.5×; PAGE rebuild of ~1M rows ≈ 1.3–1.6 s. **Cost of the same-account composite FK after compression: ≈ 2 B/entry (≈ 9 %)**; V2's int key brings no benefit once compressed.
*Extrapolation (assumption-based, not measured at scale):* the SRS launch-load assumption (100,000 users × 5 snapshots × ~2,000 entries = 10⁹ membership rows) ≈ **26 GB** at 26 B/entry; 10× ≈ 260 GB. Real username lengths and list sizes will move this; SP-3/Q-13 data needed. Express-class limits (10 GB) mean this spike was **not** a capacity test.

### 3.2 Query latency at 100k entries per list (H2, H3, H8) — V1, compressed, warm
| Query | p50 / p95 (ms) | Plan | Target | Verdict |
|---|---|---|---|---|
| DQ-01 NFB first page — **formulation A** (join to dictionary, sort by username) | 236 / 280 | sort + spills, clustered scan | ≤ 150 | **FAIL** |
| DQ-01 NFB first page — **formulation B** (dictionary-ordered keyset: seek on `(TrackedAccountId, Username)` unique index, anti-semi-join into membership) | **0.8 / 8.9**; deep page 0.6 / 3.5; last page 0.1 / 2.4 | seeks only, no sort/spill | ≤ 150 | **PASS** |
| DQ-01 sparse category (new followers, 4.7 % density) first page | 2.1 / 8.2 | seeks | ≤ 150 | PASS |
| DQ-01 worst case (valid but empty category, walks all 160k dictionary rows) | 1,094 / 1,174 | seek/loop | ≤ 150 | **FAIL for a degenerate case** |
| DQ-02 NFB count (compressed / uncompressed) | 53 / 96 · 16 / 19 | merge join | ≤ 200 | PASS |
| DQ-02b dashboard (5 metrics, one batch) | 220 / 292 | merge joins | ≤ 200 | marginal (p50 over by 10 %) |
| **DQ-03 comparison summary, 8 set differences** | **307 / 766** | merge joins, no spill | ≤ 3,000 | **PASS** (4× headroom) |
| DQ-03b new-followers list (7.5k rows, joined to names) | 117 / 153 (cold re-test 54–56) | merge join + sort | — | OK; one unexplained 127 s cold outlier on first run |
| DQ-04 latest + predecessor | 0.2 / 2.6 | seek | ≤ 10 | PASS |
| DQ-11 substring search in NFB | 110 / 177 | scan | ≤ 300 | PASS (scan, as expected) |
| DQ-05 timeline, 5 snapshots × 100k (computed, not stored) | 141 (compressed) – 377 (under load) | scan | ≤ 300 | borderline |
| DQ-05 timeline, **60 snapshots × 100k** (11.7 M rows) | **3,670 / 5,014**; latest 12 only: 721 | scan | ≤ 300 | **FAIL for the extreme case**; 1k × 60 snapshots: 25 ms PASS |
Typical tenants (200 random tenants of the 1,000-tenant population, 27 M-row table): NFB first page p50 6.9 / p95 11 ms; NFB count 2.8 / 5; two-diff comparison 4.5 / 8.3.

### 3.3 One tenant at 1,000,000 entries per list
Load (set-based) 320 s. NFB first page 2.6 ms (p95 53). NFB count p50 5.5 s (p95 21 s); 8-diff comparison summary p50 7.5 s (p95 25 s); new-followers list p50 0.8 s (p95 **130 s**); full NFB stream (≈ 380k rows) 0.97 s. **Very high variance** — likely memory/buffer pressure on an Express-class engine with other software running, but **not diagnosed**. NF-PERF-03 (≤ 5 min for 1M import) is not threatened; interactive targets are only defined to 100k.

### 3.4 Write path (H1, H4, H5, H9)
| Test | Result | Verdict |
|---|---|---|
| H1 bulk stage ≈ 195k membership rows (`SqlBulkCopy`, FK-checked) | 46–270 ms in a first set of runs; ≈ 0.94–1.1 s in a second set (machine busier); plus ≈ 0.2–0.35 s client-side batch building; commit step (status flip + application lock) 1–10 ms | **PASS** (≤ 10 s) |
| H4 purge ~195k rows, single statement | 0.4–1.1 s; log growth ≈ 26 MB | fast but **blocks/stalls readers** |
| H4 purge in 10k batches | 1.8–2.2 s (21 batches); log growth ≈ 28 MB (FULL recovery, no log backups) | |
| H4 smaller batches / pauses | 2k batches 7.4 s; 5k + 50 ms pause 4.1 s | slower |
| H4 reader impact during purge (RCSI on; reader = NFB count) | Baseline p50 ≈ 27 ms, p95 ≈ 40–56 ms but with unrelated spikes up to ≈ 0.8 s. During purge: p95 ≈ 0.5–2.2 s (3–34 samples per case); pauses/smaller batches gave the lowest stalls (p95 ≈ 0.5–0.7 s) | **Threshold "reader p95 degradation < 20 %" NOT met / not demonstrable** (sample counts small, noisy baseline) |
| H5 10 racing commits, same content hash | 1 inserted, 9 "exists"; 1 snapshot added | **PASS** (unique constraint + application lock) |
| H5 20 racing commits, different hashes, out-of-order dates, one account | 20 inserted, 0 errors | **PASS** |
| H5 50 parallel ingests, **Snapshot row + bulk data in one transaction** | **49 of 50 failed as deadlock victims** (deadlock on `Snapshot` composite unique index: FK validation of one bulk insert vs other ingests' uncommitted Snapshot rows) | **FAIL for that design** |
| H5 same, **two-transaction staging** (Snapshot row committed as `Staged` first, then bulk data, then short commit) — the design in db §8 | **0 errors**, wall 3.6 s, per-ingest p50 550 / p95 731 ms, 50/50 visible | **PASS** — and it shows the staging rule is *mandatory* |
| 1,000 tenants loaded by 8 parallel workers (generator path) | 147 s, 0 deadlocks | OK |

### 3.5 Other
| Test | Result |
|---|---|
| H10 row-level security, 50k point lookups, interleaved OFF/ON ×5 | medians 435 vs 432 ms → **≈ 0 % overhead** (first single run showed −45 %, discarded as noise). Isolation check: wrong-user session context → **0 rows**. Large-scan cost **not measured** |
| Job claim (D-09), 1M-row table, 3,000 ready | **no extra index: p50 235 ms (scan)**; with filtered index (0.09 MB): **0.2 ms**. 8 workers × claims: 3,000 unique, **0 duplicate claims**, ≈ 4,300 claims/s → **candidate I-2 justified by measurement** |
| Outbox poll, 1M rows, 200 pending | 0.1 ms without index — **but my data placed pending rows at the start of the table (best case)**, so this is **not** evidence against I-3; with filtered index 0.4 ms. I-3 remains unproven either way |
| Parameter sniffing (plan compiled for 100k tenant reused for a 1k tenant) | 0.6 ms with the big plan vs 1.8 ms with `RECOMPILE` — no harm observed |
| Page compression CPU cost | counts +60 %, timeline +36 % (25 vs 16 ms; 141 vs 103 ms) in exchange for 4× less storage |

## 4. Performance observations
1. **Query formulation matters more than indexes:** formulation A failed its target, B passed by two orders of magnitude on the *same* schema with no added index. The keyset order must be the dictionary's unique-index order (a baseline constraint), not "sort by username after joining".
2. The merge-join design works as intended: comparison summaries at 100k are ≈ 0.3 s without any stored comparison.
3. Stored counts (candidate D-1) are justified **only** for very long histories of very large lists (60 × 100k = 3.7 s); at typical sizes the computed timeline is fast. Whether the plan limit makes that case reachable depends on Q-5/Q-26.
4. Deletion strategy trades speed for reader impact; `PendingPurge` hiding (D-11) removes the need for deletion to be fast.
5. Compression is effectively mandatory for storage economy (≈ 4×).

## 5. Limitations and risks of this experiment
Express-class LocalDB engine on a busy laptop (memory-capped, no enterprise features, shared CPU); synthetic names and uniform churn; single machine, no network, no real tenancy skew; reader-impact sample counts small and baseline noisy; 1M results highly variable and undiagnosed; tempdb/version-store load (H9) **not measured**; log behaviour measured only for FULL recovery without log backups; RLS large-scan cost, partitioning and the interval/blob alternatives **not tested** (not needed because the baseline did not fail on size); no multi-day soak; the 10⁹-row figure is an extrapolation. Results must be re-run on the production-class environment before any capacity claim (release gate DB-T6).

## 6. Recommendation based on evidence
**Confidence: moderate for the model, low for absolute numbers.**
1. **Keep the normalised row-per-membership baseline (D-06).** No hypothesis about the *model* failed; the failures were in query formulation (fixed), an ingest transaction pattern (fixed by the already-designed two-transaction staging), and an extreme-history timeline (needs a limit decision, not yet a denormalisation).
2. **Make three design rules mandatory:** (a) two-transaction staging with a committed `Staged` snapshot before bulk data; (b) keyset pagination in dictionary order; (c) PAGE compression on membership and dictionary indexes.
3. **Keep V1 (GUID composite FK)**: after compression it costs ≈ 2 B/entry more than V3 and gives database-enforced same-account integrity; V2 gives no advantage.
4. **Indexes:** add **I-2** (filtered job-ready index) — measured justification (235 ms → 0.2 ms; 0.09 MB). **Do not add** I-1, I-3…I-6 or D-2 (no evidence). **D-1** stays unused unless the owner's history limit allows ~60 snapshots of 100k-entry lists.
5. **Needs follow-up before ADR-0011 acceptance:** (i) purge impact on readers on a production-class server (and a purge policy: small batches off-peak with pauses, hidden by `PendingPurge`); (ii) the 1M-entry variance; (iii) tempdb/version-store measurement; (iv) re-run of the key queries on the target engine/edition once hosting (Q-18) is chosen.
6. **Whether this is "sufficient evidence" to accept ADR-0011 is your decision.** My assessment: sufficient to confirm the *direction* and the rules above; **not** sufficient for capacity numbers or the purge-impact threshold.

## 7. Impact on proposed ADRs (no ADR changed by the spike itself)
| ADR | Proposed change after your review |
|---|---|
| **0011** | Keep D1–D3 as stated; **promote** two-transaction staging, dictionary-ordered keyset and PAGE compression from "design notes" to explicit decisions; record I-2 as **justified**, I-1/I-3…6 and D-2 as **not justified**, D-1 as **conditional on the history limit**; add acceptance gates (i)–(iv) above; D-07 supported (RLS ≈ no cost on point lookups); D-11 supported (purge must not be synchronous for big snapshots) |
| **0012** | `ISnapshotIngestion.Stage` must commit the staged snapshot row before streaming membership data (confirms the Stage/Commit split); D-09 job claim evidence (see I-2) |
| **0013** | No direct change; pack-size assumptions unaffected |
| **0003** | Page compression and filtered-index use are SQL Server-specific → isolate in Infrastructure; edition availability to be verified on the chosen host |
