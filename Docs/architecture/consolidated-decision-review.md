# Consolidated Architecture Decision Review

- **As of:** 2026-12-10 17:20 IST (after P-0009). Authoritative per-decision detail: [decision-register.md](decision-register.md). Acceptance conditions per ADR: [architecture-acceptance-checklist.md](architecture-acceptance-checklist.md). **No ADR is Accepted. No production implementation has started.**

## 1. Approved decisions
| ID | Decision |
|---|---|
| Principles 1–5 | Direction of backend, frontend, database, modular-monolith and offline architecture (ADRs still Proposed) |
| D-01 | FK integrity inside each module; contracts + reconciliation across modules |
| D-06 | Normalised snapshot records are the baseline; no blob/denormalisation without evidence + ADR |
| D-12 | Offline in three owner-defined slices; must not delay the MVP |
| D-16 | SP-1 evidence required before ADR-0011 acceptance |
| D-08 | Module dependency approach acceptable in principle — **verified cycle-free** (needs your confirmation of the contract catalogue) |
| D-15 | SP-1 and SP-2 execution approved; SP-3 blocked |
| Q-46 | Slice 1 stores **no** follower/following username lists on the device |
| Q-49 | Slice 1 may cache **aggregate dashboard counts only**; cleared on logout and account deletion |
| Baseline | Resumable uploads and server-side parsing; ZIP never retained indefinitely |

## 2. Approved with conditions
| ID | Decision | Conditions |
|---|---|---|
| D-02 | Encrypted, backup-excluded local storage | Documented retention, logout, account deletion, device loss; cached usernames distinguished from never-retained data ([device-data-privacy.md](../security/device-data-privacy.md)) |
| Q-44 | Device copy of a failed import's ZIP | **≤ 48 h**; explain, show deletion time, early delete, auto-delete, re-select after expiry; implications documented ([import-file-lifecycle.md §3](import-file-lifecycle.md)) |
| Q-45 | Server file retention | **24 h maximum**; five owner conditions (distinct states, recovery path, reliable cleanup, no indefinite retry retention, verified + auditable deletion) — compliance matrix §9 of the same document; **not** permission to retain ZIPs |
| Q-47 | Additional protection before cached lists (Slice 2) | Requirement approved; mechanism evaluation delivered ([app-lock-evaluation.md](../security/app-lock-evaluation.md)); choice open (D-17) |
| D-15 | Spikes | Isolated, throw-away, seven-part reports, no production changes |

## 3. Proposed decisions (not approved)
| ID | Decision | Status / next step |
|---|---|---|
| D-03 / Q-48 | Signed entitlement lease up to 72 h | **Slice 3 proposal only**; no offline premium in Slices 1–2; needs security testing + separate final approval |
| D-17 *(new)* | Mechanism for list protection: device-authentication-gated key (recommended), no custom PIN, online-only lists on devices without a lock screen, 5-min timeout | Open — evaluation delivered |
| D-05 | Breached-password lookup | **Open** — review: [open-decision-reviews.md](open-decision-reviews.md) (recommend local checks now) |
| D-07 | Logical isolation (+ RLS as defence in depth) | **Open** — review done; SP-1: RLS ≈ no cost on point lookups |
| D-09 | Per-module outbox/inbox/idempotency; SQL job queue | **Open** — review done; SP-1: filtered job index justified, 0 duplicate claims |
| D-10 | Technology proposals T1–T7 | **Open** — recommend approving T1, T3, T6, T7; hold T2, T4, T5 for device evidence |
| D-11 | Pending-purge marker | **Open** — review done; SP-1 supports it |
| D-13 | SRS amendments SA-01…SA-09 | **Open** — recommend applying those backed by your decisions |
| D-14 | Parameter values | **Open** — recommend approving by category |
| D-04 remainder | Done: Q-44/Q-45 decided | — |
| SP-1-derived rule changes | Two-transaction staging, dictionary-ordered keyset, PAGE compression mandatory; index I-2 justified; D-1 conditional | Proposed for ADR-0011/0012 — your review |

## 4. Rejected decisions
None rejected by the owner. Items I withdrew on my own initiative or that evidence disproved:
| Item | Reason |
|---|---|
| 7-day device file retention | Replaced by 48 h (owner, Q-44) |
| DQ-01 formulation A (join then sort by username) | Failed its target in SP-1 (236 ms, spills); replaced by dictionary-ordered keyset |
| Single-transaction ingest (Snapshot row + bulk data together) | 49 of 50 parallel ingests deadlocked in SP-1; two-transaction staging required |
| Blob / interval models, partitioning | Not needed — baseline did not fail on size; remain gated by D-06 |
| On-device parsing, CRDT sync, premium offline in Slices 1–2 | Rejected earlier (offline §12) and by Q-48 |

## 5. Unresolved product-owner questions
**Blocking for the architecture (14):** Q-1 sign-in methods · Q-2 real export samples (also unblocks SP-3) · Q-3 backend data scope · Q-4 one vs many Instagram accounts · Q-5/Q-26/Q-27 plan limits and lapse · Q-6 retention values · Q-10 (resolved in architecture; SRS amendment pending) · Q-12 legal basis · Q-13 scale · Q-18 hosting · Q-25 MVP scope · Q-40 availability/RPO/RTO.
**Needed before the related feature:** Q-7, Q-8, Q-9 normalisation/collation (blocks schema freeze), Q-11, Q-14…Q-17, Q-19…Q-22, Q-23, Q-24, Q-28…Q-39, Q-41…Q-43.
**Decided in P-0009:** Q-44, Q-45, Q-46, Q-47 (requirement), Q-48, Q-49.
**New decision requests:** D-17 (list protection mechanism); approval of a **device-based SP-2** (physical phone or Android toolchain installation); purge-impact follow-up on production-class hardware.

## 6. Spike execution status and results
| Spike | Status | Headline result | Report |
|---|---|---|---|
| **SP-1 Database** | **Executed** (disposable LocalDB instance, deleted; nothing in repo) | Normalised model holds: 100k-entry comparison summary p50 0.3 s; keyset first page < 10 ms; 26 B/entry compressed (≈ 26 GB at the assumed 10⁹ rows — extrapolation); 0 duplicate snapshots in races; **found and fixed** a deadlock pattern (49/50 failed with single-transaction ingest; 0/50 with two-transaction staging); RLS ≈ 0 % overhead on point lookups; filtered job index justified. **Not met/inconclusive:** purge impact on concurrent readers; 60-snapshot × 100k timeline (3.7 s); 1M-entry variance; tempdb unmeasured; Express-class engine on a busy laptop | [SP-1-results.md](../spikes/SP-1-results.md) |
| **SP-2 Mobile** | **Partially executed** — logic simulations only; no Android toolchain/device available | Upload resume 458/458 trials correct under faults; single-flight refresh 50→1 calls; replay tolerance works; outbox idempotency 2,000/2,000. **All device/library hypotheses not executed** | [SP-2-results.md](../spikes/SP-2-results.md) |
| **SP-3 Parser** | **Blocked** — no real exports (Q-2) and use not yet authorised | — | [SP-3-parser.md](../spikes/SP-3-parser.md) |
**Is SP-1 "sufficient evidence" for ADR-0011?** Sufficient to confirm the model direction and to fix concrete rules; not sufficient for capacity or purge-impact claims. Your call; ADR-0011 stays Proposed meanwhile.

## 7. What I need from you next
1. Confirm or amend the SP-1 rule changes (§3 last row) and say whether SP-1 evidence suffices for ADR-0011 or which follow-ups you require.
2. Decide D-17; decide whether to approve a device-based SP-2 (and provide a device) or defer it.
3. Review the seven open-decision reviews; approve, amend or keep open each.
4. Provide sample exports and authorisation (Q-2) if SP-3 should run.
5. Approve (or not) the next phase. Nothing proceeds without it.
