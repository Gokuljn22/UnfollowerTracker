# ADR-0004: Snapshot storage model and Imports → Relationships hand-off

- **Date/time:** 2026-12-10 14:35 IST
- **Status:** Proposed — **open question; not decided. Needs a measured spike before acceptance.**
- **Update P-0008:** owner confirmed the normalised baseline (D-06) and that blob storage needs measured evidence plus a new ADR. Status remains *superseded in part, pending acceptance of ADR-0011/0012*.
- **Update 2026-12-10 15:51 IST (P-0007):** **Superseded in part (pending acceptance):** storage lean toward blobs is demoted to an alternative by [ADR-0011](0011-relational-database-architecture.md) (normalised baseline, measured gate SP-1); hand-off option 'Y' is replaced by a synchronous Imports→Relationships contract in [ADR-0012](0012-modular-monolith-system-architecture.md). Text below is kept for history.

## Context
This is the largest scalability risk in the system. Back-of-envelope (assumptions, not measurements): a user has ~1,000 followers and ~1,000 following; some have 100k+. At 1M users × 5 retained snapshots, a row-per-entry design means about **10 billion rows** (1M × 5 × 2,000) in one table, with large indexes and slow deletes (users can request deletion).

Second problem: Imports parses the lists, Relationships needs them. A list can be thousands of usernames, so it must not travel inside an event, and Relationships must not read Imports' tables.

## Options considered
**Storage**
- A. Row per (snapshot, direction, username).
- B. **One compressed, sorted binary blob per snapshot list** (e.g. MessagePack + Brotli, with a stored hash and count). Diffs are computed in memory by merging two sorted lists. A cache holds the decoded current snapshot.
- C. Hybrid: blob per snapshot for history, plus rows only for the *current* snapshot to support server-side search and paging.

**Hand-off**
- X. Event carries the lists (rejected: size).
- Y. **Event `ImportParsed(importId, userId)` is small; Relationships pulls the normalized lists through Imports' `Contracts/PublicApi` (streamed), then Imports deletes its staging data.**
- Z. Imports writes directly into Relationships tables (rejected: breaks ownership).

## Decision (proposed)
Leaning B (or C if search/paging on large lists needs it) with Y. Final choice requires a spike: generate synthetic users (1k, 10k, 100k entries), measure storage size, diff time, and memory.

## Reasons
Blobs reduce row count roughly 1000× and make per-user deletion a single-row delete per snapshot. Pull-based hand-off keeps events small and ownership intact.

## Advantages / Disadvantages
- (+) Small DB, cheap deletion and retention, fast diffs.
- (−) No ad-hoc SQL over entries; large lists need paging done in memory/cache.
- (−) Format versioning of the blob is required forever.

## Consequences
Domain model must treat a snapshot's list as a value (sorted set of normalized usernames + metadata), not as child rows. EF mapping is a value converter/`varbinary(max)` column.

## Future considerations
Move big blobs to object storage when the DB size warrants it; retention limits per plan keep volume bounded.
