# Decision Reviews — D-05, D-07, D-09, D-10, D-11, D-13, D-14 (kept OPEN)

- **Status:** Prepared for owner review (P-0009). **None of these is approved.** Each review follows the owner's seven-point format. Spike evidence cited is from [SP-1-results.md](../spikes/SP-1-results.md) / [SP-2-results.md](../spikes/SP-2-results.md); it was produced on a laptop-class LocalDB (Express engine) and is directional, not production proof.
- Related: [decision-register.md](decision-register.md), [architecture-acceptance-checklist.md](architecture-acceptance-checklist.md).

---
## D-05 — Breached-password lookup
1. **Exact proposal:** at registration and password change (only if password sign-in exists, Q-1), check the candidate password against a breached-password service using a k-anonymity range query (only the first 5 hex characters of the SHA-1 hash leave the server); reject known-breached passwords. Called from the server, never the device.
2. **Alternatives:** (a) external range lookup (above); (b) self-hosted offline list of breached hashes loaded into the database/file; (c) local checks only (length, common-password blocklist, no composition rules); (d) none.
3. **Recommendation:** **(c) at MVP, upgrade to (b) later**; adopt (a) only if the owner accepts an outbound dependency. Justification: (c) meets baseline NIST-style guidance cheaply with no third party; (b) gives most of the protection with zero data leaving; (a) is simplest but adds an availability and privacy-review dependency for little extra gain.
4. **Implications:** *Security:* (a)/(b) materially reduce credential-stuffing success. *Privacy:* (a) sends a 5-character hash prefix to a third party — low risk but a disclosure that must appear in the privacy policy and Data Safety review. *Performance:* (a) adds a network round trip on registration only (fail-open or fail-closed choice needed); (b) a lookup of a large local set. *Operations:* (a) vendor availability/terms; (b) periodic list refresh.
5. **Risks/trade-offs:** (a) outage handling (fail-open weakens, fail-closed blocks sign-ups); (b) storage and update process; (c) weaker.
6. **Missing from you:** whether password sign-in exists at all (Q-1); tolerance for any third-party call in the registration path.
7. **Spike dependency:** none.

---
## D-07 — Meaning of "database isolation between users"
1. **Exact proposal:** logical isolation within one database: user/tracked-account keys on every owned row, composite foreign keys that make cross-account links impossible, application scoping + EF global filters, optional row-level security (RLS) as defence in depth, mandatory automated isolation tests. Not a database or schema per user.
2. **Alternatives:** (a) logical isolation without RLS; (b) logical + RLS (proposal); (c) schema per user; (d) database per user.
3. **Recommendation:** **(b)**, with RLS enabled in staging first. Justification: SP-1 shows composite keys cost little after compression and that RLS had **no measurable cost in the micro-benchmark** (see SP-1 results for the re-run), while (c)/(d) multiply migrations, backups and connection pools by the user count and are infeasible at the stated scale.
4. **Implications:** *Security:* RLS blocks a missing-filter bug from leaking rows (SP-1 isolation check: wrong-user session returned 0 rows). *Privacy:* strengthens BR-03. *Performance:* RLS measured at negligible overhead on point lookups; effect on large scans not yet measured. *Operations:* every connection must set the user context; Worker jobs need a controlled system context; DBA tooling must be aware.
5. **Risks:** RLS predicate bypass through misconfiguration; connection-pool context leakage if context is not reset (needs tests); edition/feature availability on the chosen host (Q-18).
6. **Missing from you:** hosting/edition (Q-18); whether defence in depth is required or optional.
7. **Spike dependency:** partly answered by SP-1 (H10); large-scan RLS cost needs a follow-up measurement on the production-class environment.

---
## D-09 — Per-module outbox/inbox/idempotency tables and SQL-backed job queue
1. **Exact proposal:** each module owns its outbox, inbox and idempotency tables in its schema; a Worker dispatcher polls all outboxes; background jobs are rows with status, lease and attempts claimed with `UPDLOCK, READPAST`, behind `IBackgroundJobs`.
2. **Alternatives:** (a) per-module tables + SQL queue (proposal); (b) one shared outbox/queue table; (c) a job library with its own storage; (d) a message broker now.
3. **Recommendation:** **(a)**. Justification: no new infrastructure (ADR-0006), module-local transactions, extraction-ready. SP-1 round C measured claim latency and duplicate-claim safety on 1M-row tables (see results) to test the sub-claim "no extra index needed at baseline".
4. **Implications:** *Security:* none beyond DB access. *Privacy:* payloads must be ids/counts only. *Performance:* polling adds load; measured claim cost is in SP-1 results. *Operations:* purge jobs for dispatched rows; backlog and age alerts; dead-letter table.
5. **Risks:** polling latency (seconds); table bloat if purge fails; throughput ceiling (revisit by measure); a library would offer features (retries, dashboards) we must build.
6. **Missing from you:** expected job volume (Q-13); acceptance of seconds-level notification latency.
7. **Spike dependency:** yes — SP-1 round C (job claim, outbox poll, duplicate claims).

---
## D-10 — Technology proposals
1. **Exact proposal (each separately approvable):** T1 own handler pipeline, no mediator library; T2 Argon2id hashing (PBKDF2 fallback); T3 asymmetric-signed JWT (15 min) + opaque rotating refresh with 60 s replay tolerance; T4 SQLite with encryption + Keystore-wrapped key; T5 TanStack Query + Zustand; T6 typed navigation; T7 OpenAPI-generated client types.
2. **Alternatives:** T1 MediatR or similar; T2 PBKDF2/bcrypt/scrypt; T3 symmetric JWT, server sessions; T4 plain SQLite with field encryption, MMKV, Realm; T5 Redux Toolkit/RTK Query; T7 hand-written client.
3. **Recommendation:** approve **T1, T3 (values), T6, T7 now**; **hold T2, T4, T5 until SP-2 device/library evidence and a hashing-library check**. Justification: T1/T3/T7 are server-side or tooling choices already supported by simulation (SP-2 P2: single-flight refresh cut 50 concurrent refreshes to 1; replay tolerance recovered a lost response and still revoked on late/foreign reuse), while T4/T5 depend on native-library maturity that I could not test.
4. **Implications:** *Security:* T3 evidence above; T2/T4 are the security-critical unknowns. *Privacy:* T4 holds third-party data on device (Slice 2). *Performance:* T4/T5 drive list performance (Slice 2). *Operations:* key management for T3.
5. **Risks:** library abandonment (T4), licence changes (T1 claim unverified), lock-in.
6. **Missing from you:** Q-1; preferred ownership of key management; team familiarity.
7. **Spike dependency:** T4, T5 and part of T2 depend on SP-2 device tests (**not executed**).

---
## D-11 — Pending-purge marker vs "no soft delete"
1. **Exact proposal:** on deletion, data is hidden immediately by a status flag, then physically deleted by batched purge within hours (target ≤ `DELETE_LIVE_DAYS`), with a deletion ledger replayed after restores. The flag is a transient state, not retained history.
2. **Alternatives:** (a) marker + purge (proposal); (b) synchronous hard delete in the request; (c) classic soft delete with later cleanup.
3. **Recommendation:** **(a)**. Justification: SP-1 measured physical deletion of a ~195k-row snapshot: a single statement took ~0.4–0.6 s but stalled concurrent readers (p95 ≈ 0.75 s); batches of 10k took ~1.8–2.2 s with similar reader impact on this hardware, and smaller batches with pauses took longer. Synchronous delete (b) is feasible for typical snapshots but unpredictable for 1M-entry ones; (a) guarantees instant inaccessibility regardless of size.
4. **Implications:** *Security/privacy:* inaccessible immediately; physical removal within the stated period; ledger prevents resurrection after restore. *Performance:* purge off the request path. *Operations:* purge job monitoring, restore runbook step.
5. **Risks:** a bug could expose flagged rows (mitigate with global filter + test); backups retain data until `DELETE_BACKUP_DAYS`.
6. **Missing from you:** acceptance that "no soft delete" means "no retained deleted data", not "no status flag"; Q-6 numbers.
7. **Spike dependency:** answered in part by SP-1 (H4); 1M-entry purge not yet timed.

---
## D-13 — SRS amendments SA-01…SA-09
1. **Exact proposal:** apply the nine amendments listed in [decision-register.md §3](decision-register.md#3-srs-amendments-re-worded-for-the-slice-plan-still-not-applied-d-13-open), now updated by P-0009: SA-01 per-slice offline matrix (with aggregate counts in Slice 1); SA-03 resumable upload Must; SA-04 device data protection (48 h file copy, additional protection for cached lists); SA-05 lease only as a Slice 3 proposal; SA-08 file retention caps/verified auditable deletion; SA-09 reconciliation; Q-10 resolved by Q-44.
2. **Alternatives:** (a) apply all as SRS v0.2; (b) apply only those backed by owner decisions; (c) leave the SRS untouched and treat the architecture documents as authoritative.
3. **Recommendation:** **(b)** now: SA-01, 02, 03, 04, 06, 08, 09 reflect decisions you made; keep **SA-05 (lease) and SA-07** out until their decisions. Justification: avoids contradictions between SRS and architecture without recording unapproved items as requirements.
4. **Implications:** *Traceability:* acceptance criteria and the RTM need updating (new AC for 48 h deletion, verified deletion, per-slice offline). *Security/privacy:* the SRS becomes the testable source for retention rules. *Operations:* none.
5. **Risks:** drift if deferred; churn if applied piecemeal.
6. **Missing from you:** permission to issue SRS v0.2 (with change history entry).
7. **Spike dependency:** none.

---
## D-14 — Parameter values
1. **Exact proposal:** the values in SRS §12 plus those added in P-0007/P-0008/P-0009 (e.g. `LOCAL_FILE_RETAIN_HOURS` 48 and `SERVER_ZIP_MAX_RETAIN_HOURS` 24 — already owner-decided; `UPLOAD_CHUNK_BYTES` 2 MiB; `OFFLINE_LIST_MAX_ENTRIES` 250,000; `LEASE_TTL_HOURS` 72 as proposal only).
2. **Alternatives:** approve all, approve by category, or defer all numeric values until measurement.
3. **Recommendation:** approve by category: (i) already decided retention values; (ii) protocol values (chunk size, backoff, attempts) that SP-2 simulation exercised (P1c used 2 MiB chunks without failures); defer (iii) capacity/limit values (file sizes, entries, history limits, rate limits) until Q-13/Q-5 and SP-1/SP-3 data.
4. **Implications:** values drive tests, privacy text and abuse limits; wrong limits either reject real exports or enable abuse.
5. **Risks:** premature numbers become folklore.
6. **Missing from you:** Q-13 scale; Q-5 plan limits; real export sizes (Q-2).
7. **Spike dependency:** partly (SP-1 capacity, SP-3 real sizes).
