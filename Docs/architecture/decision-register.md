# Architecture Decision Register

Single place that records **what the owner has decided**, what is conditional, and what is still open. It is append-only: a changed decision gets a new row/entry, the old one is marked superseded.
Source of the decisions D-01…D-16: [architecture-baseline.md §5](architecture-baseline.md). Owner response: prompt [P-0008](../prompt-history/P-0008.md), 2026-12-10.

Status vocabulary: **Approved** · **Approved with conditions** · **Approved in principle** (verification requested; done/not done is stated) · **Proposal accepted, not final** · **Open** (owner has not responded) · **Gated** (cannot be finalised until evidence exists).
**No ADR is Accepted.** "Approved" here means the owner approved that decision's *direction*; it does not move an ADR from Proposed to Accepted (owner instruction, item 9).

## 1. Decisions D-01 … D-16

| ID | Decision (short) | Owner response (P-0008) | Status | What was done / what remains | ADR |
|---|---|---|---|---|---|
| D-01 | Cross-module FKs: none across schemas; FK integrity inside each module; contracts + reconciliation across modules | "Agree with the compromise"; document consistency guarantees and failure recovery | **Approved** | Documented in [cross-module-consistency.md](cross-module-consistency.md) (guarantees, failure recovery, reconciliation). Owner to confirm the document satisfies the request | 0011, 0012 |
| D-02 | Encrypted, backup-excluded local storage of server-derived data | Approved, subject to documented retention, logout, account deletion, device-loss; distinguish cached third-party usernames from never-retained data | **Approved with conditions** | Conditions documented in [security/device-data-privacy.md](../security/device-data-privacy.md). **P-0009:** Q-46 confirmed (no username lists in Slice 1); Q-49 approved (aggregate dashboard counts only may be cached in Slice 1; cleared on logout and account deletion); Q-47 approved as a requirement (additional protection before cached lists are shown in Slice 2) — mechanism evaluated in [app-lock-evaluation.md](../security/app-lock-evaluation.md), choice pending **D-17** | 0013 |
| D-03 | Signed entitlement lease for offline premium | "Accepted as a proposal, not yet a final decision"; document expiry, revocation, device binding, clock manipulation, server revalidation; backend authoritative when online | **Proposal accepted, not final** | Documented in [offline-and-sync.md §9](offline-and-sync.md). **P-0009 (Q-48): no offline premium in Slice 1 or 2; a signed lease of up to 72 h remains a Slice 3 proposal that requires security testing and a separate final approval before implementation**; backend authoritative whenever connected | 0013 |
| D-04 | Server-side parsing + resumable queued upload; device-held file for retry | Resumable uploads and server-side parsing approved as baseline; original ZIP **must not be retained indefinitely**; document temp retention, interruption, retry, duplicate prevention, cleanup, deletion | **Approved with conditions (P-0009):** parsing + resumable upload approved; **Q-44 decided: device-held retry copy ≤ 48 hours after failure** (explain, show deletion time, early delete, auto-delete, re-select after expiry); **Q-45 conditionally approved: 24 h server maximum** with five conditions | Documented in [import-file-lifecycle.md](import-file-lifecycle.md) (distinct file states, recovery path, verified + audited deletion, retry without indefinite retention; compliance matrix §9) | 0013, 0009 |
| D-05 | Breached-password lookup | not addressed | **Open** | Needs privacy review | 0009 |
| D-06 | Normalised row-per-membership baseline; alternatives only with evidence + ADR | "Keep normalized snapshot records as the baseline. No blob/denormalization without measured evidence and a documented ADR" | **Approved** | Already the baseline; gate is SP-1 | 0011 |
| D-07 | Logical user-isolation interpretation (keys, scopes, filters, RLS candidate, tests) | not addressed | **Open** | Principle 3 wording "database isolation between users" still needs the owner's confirmation of the interpretation | 0011 |
| D-08 | Imports → Relationships synchronous ingestion; leveled module graph | "Acceptable in principle. Verify no cycles and contracts clearly defined" | **Approved in principle — verification done** | Cycle check run (result in [module-contracts.md §4](module-contracts.md)): acyclic; contracts catalogued. Owner to confirm | 0012 |
| D-09 | Per-module outbox/inbox/idempotency tables; SQL-backed job queue | not addressed | **Open** | | 0012 |
| D-10 | Technology proposals (own handler pipeline, Argon2id, asymmetric JWT, SQLite + encryption, TanStack Query + Zustand, typed navigation, generated API types) | not addressed | **Open** | Several are validated by spike SP-2 | 0009, 0010 |
| D-11 | Pending-purge marker vs "no soft delete" | not addressed | **Open** | | 0011 |
| D-12 | Offline phasing | **Approved with the owner's own three-slice definition** (below); offline stays in the architecture from the beginning but must not delay the MVP | **Approved** | Slice plan replaced — see §2 | 0013 |
| D-13 | SRS amendments SA-01…SA-07 | not addressed | **Open** | Amendments re-worded for the slice plan (§3); still unapplied | — |
| D-14 | New parameter values | not addressed | **Open** | New proposals added in §4 | — |
| D-15 | Spikes SP-1, SP-2, SP-3 | **Approved** as isolated, throw-away experiments that do not touch production code, schemas, configuration or deployment; each must produce nine named report elements | **Approved with constraints; execution of SP-1 and SP-2 approved (P-0009)** | Protocol and plans: [Docs/spikes/](../spikes/README.md). **SP-1 executed; SP-2 partially executed; SP-3 blocked** — see §5 and the consolidated review | 0011 |
| D-16 | ADR-0011 not acceptable before SP-1 evidence | "SP-1 must provide sufficient evidence before ADR-0011 can be accepted" | **Approved** | Recorded as a gate in the checklist | 0011 |
| **D-17** *(new, P-0009)* | Mechanism for the additional protection of cached lists (Slice 2): device-authentication-gated key (recommended) vs app-level PIN vs hybrid; timeout; behaviour without a lock screen | Requirement approved (Q-47); mechanism evaluation requested | **Open — evaluation delivered** | [app-lock-evaluation.md](../security/app-lock-evaluation.md); depends in part on SP-2 H11 (device tests not yet executed) | 0013 |

## 2. Owner-defined offline slices (D-12, replaces the earlier slice plan)

| Slice | Scope (owner definition) | Explicitly **not** in this slice |
|---|---|---|
| **1 — MVP-level foundations** | Offline foundations; secure local storage **where necessary**; upload retry and recovery; duplicate prevention; sync status; interrupted-operation handling | Cached relationship lists; deletion queued offline; conflict handling; premium offline |
| **2 — Cached browsing and recovery** | Offline browsing of cached relationship lists; synchronization recovery; conflict handling | Premium cached data; advanced features |
| **3 — Advanced** | Advanced offline functionality; premium entitlement handling (the lease) | — |

Interpretation I applied (owner to correct if wrong): in Slice 1 the encrypted local store holds only the outbox, upload sessions, the picked-file copy, import-status mirror and sync metadata — **no username lists**. Dashboard summaries and history summaries are cached from Slice 2 together with the lists (Q-49 asks whether a counts-only dashboard cache should be pulled into Slice 1). Premium-only data is **never cached before Slice 3**, so no lease is needed before then. Full per-slice support matrix: [offline-and-sync.md §2A](offline-and-sync.md).

## 3. SRS amendments re-worded for the slice plan (still **not applied**; D-13 open)
| ID | Amendment | Slice |
|---|---|---|
| SA-01 | Replace NF-RLB-06 with the per-slice offline matrix (offline §2A) | 1/2/3 |
| SA-02 | Sync status and error-reporting requirements (offline §8.5) | 1 |
| SA-03 | F-IMP-05 resumable upload → Must·MVP; verified chunked upload | 1 |
| SA-04 | Device data protection requirements (encrypted store, backup exclusion, wipe triggers, classification) — see device-data-privacy.md | 1 (outbox data), 2 (lists) |
| SA-05 | Entitlement lease requirement; amend A-21 | **3** |
| SA-06 | Record resolution of Q-10 / Q-21 once approved | — |
| SA-07 | Queued-deletion undo window and "pending deletion" state | **2** (deletion queued offline arrives with cached data) |
| SA-08 *(new)* | Server temporary file retention caps, abandoned-upload cleanup, device-file retention window, "hash-only" duplicate memory (import-file-lifecycle.md) | 1 |
| SA-09 *(new)* | Cross-module consistency and reconciliation requirement (cross-module-consistency.md) | 1 |

## 4. Parameters added in this update (proposals; D-14 open)
`UPLOAD_ABANDON_HOURS` 24 (Q-45 approved as maximum) · `SERVER_ZIP_MAX_RETAIN_HOURS` 24 (hard cap, Q-45 approved as maximum) · `PROCESSING_MAX_ATTEMPTS` 3 · `DELETION_VERIFY_RETRIES` 3 · `APPLOCK_TIMEOUT_MINUTES` 5 (proposal, D-17) · `LOCAL_FILE_RETAIN_HOURS` **48 (owner decision Q-44)** (replaces the 7-day proposal) · `RECONCILIATION_INTERVAL_HOURS` 24 · `POISON_MESSAGE_MAX_ATTEMPTS` 10 · `OUTBOX_DISPATCH_LAG_P95_SECONDS` 5 · `UPLOAD_MAX_RESTARTS` 3 · `LEASE_TTL_HOURS` 72 and `LEASE_HARD_EXPIRY_DAYS` 30 (Slice 3, proposal only).

## 5. Spike execution status (updated P-0009)
The owner clarified (P-0009): **execution of SP-1 and SP-2 is approved** under the isolation protocol, using disposable infrastructure and isolated dependencies outside the repository; **SP-3 stays blocked** until suitable real export samples exist and their use is authorised. No production implementation, schema, deployment change or final application structure is authorised.
| Spike | Status | Result document |
|---|---|---|
| SP-1 Database | **Executed** on a disposable SQL Server LocalDB instance (outside the repo; instance destroyed afterwards) | [SP-1-results.md](../spikes/SP-1-results.md) |
| SP-2 Mobile | **Partially executed**: protocol/logic and library-survey parts only. Device-dependent hypotheses were **not executed** — the machine has no Android SDK, JDK, emulator or device | [SP-2-results.md](../spikes/SP-2-results.md) |
| SP-3 Parser | **Blocked** — no real exports (Q-2) | [SP-3-parser.md](../spikes/SP-3-parser.md) |

## 6. Change log
| Date (IST) | Entry |
|---|---|
| 2026-12-10 15:51 | D-01…D-16 proposed (P-0007) |
| 2026-12-10 16:00 | Owner responded (P-0008): D-01, D-06, D-12, D-16 approved; D-02 approved with conditions; D-03 proposal accepted; D-04 part; D-08 in principle; D-15 with constraints; D-05, D-07, D-09, D-10, D-11, D-13, D-14 not addressed (open) |
| 2026-12-10 | Owner responded (P-0009): Q-44 decided (≤ 48 h), Q-45 approved conditionally (24 h maximum), Q-46 confirmed, Q-47 requirement approved (mechanism → D-17), Q-48 decided (no offline premium in Slices 1–2; lease Slice 3 proposal), Q-49 approved; SP-1 and SP-2 execution approved, SP-3 blocked; D-05, D-07, D-09, D-10, D-11, D-13, D-14 kept open with decision reviews requested |

## 7. Phase A decisions (owner, P-0014, 2026-12-11)
Plan: [phase-a-implementation-plan.md](../development/phase-a-implementation-plan.md); pre-implementation package: [phase-a-execution-readiness.md](../development/phase-a-execution-readiness.md).
| ID | Decision | Owner response | Status / condition |
|---|---|---|---|
| A-D1 | Interim Identity-local audit table | Accepted as **provisional**; D-09 **not** approved; document how it can move | Approved (provisional) — [audit-trail.md](../security/audit-trail.md), ADR-0014 §6. Audit described as access-controlled, **not** absolutely immutable |
| A-D2 | Idempotency table per module (provisional) | Accepted provisional | Approved (provisional) — ADR-0014 |
| A-D3 | Repository/CI platform | GitHub Actions preferred, **repository platform not confirmed**; do not init/create a remote without explicit approval | Direction only — **no `git init`, no remote** |
| A-D4 | Two SQL logins (app + migrator); app cannot alter schema or audit; startup fails on sysadmin | Approved; the one-time admin operation is a **reviewed script the owner runs locally**; never share/store admin credentials; document rotation/recovery | Approved — scripts in `deploy/environments/dev/sql/` (tested), README has rotation/recovery |
| A-D5 | Unauthenticated deletion status endpoint | Approved with unguessable id, rate limiting, minimal data, no personal data | Approved — ADR-0016; Phase D must complete cross-module deletion and verify files, caches and all user data |
| A-D6 | Idempotency scope/Enforce mode and documentation (scope, fingerprint, concurrency, retry, expiry, failed tx, replay authorization; external side effects need own deduplication; avoid personal data in stored responses) | Approved with those conditions | Approved — ADR-0014 (stored responses hold no personal data) |
| A-D7 / D-10 **T7** | OpenAPI-generated client types | **Approved independently**; contract version-controlled; reproducible generation; CI drift detection; no hand-duplicated mobile types | **T7 approved**; other D-10 items remain **open** |
| A-D8 | No IP/user-agent in audit; 12-month retention | Approved as part of the fixed event list and same-transaction writes; retention value Q-37 still open | Approved; Q-37 open |
| A-D9 | Session cache TTL 30 s; sensitive routes immediate; session-bound refresh; revoke/logout-all; key-rotation overlap; tests for revoked/expired/disabled/concurrent | Approved | Approved — ADR-0015 |
| A-D10 | Consent record and age gate | Deferred while Q-14 and legal documents are unresolved; **keep visible as release blockers** | Deferred — [release-blockers.md](../development/release-blockers.md) RB-01/02 |
| Phase A | Overall A1–A8 scope | Approved as implementation direction subject to repository-platform confirmation and the conditions above; **present sequence/files/packages/rollback/scripts before changes; no Relationships, Imports or Mobile work under this approval** | Approved — checkpoints after A2, A5, A8 |
Baseline reaffirmed (P-0013): D-09 open (outbox/worker wait); Q-9 to be finalised before Relationships code; Q-4 one tracked account; Q-26 compute-all; tooling approved in isolated environment; synthetic data only; hosting provisional pending comparison.
