# Architecture Baseline and Step 3 Review

- **Status:** DRAFT for owner review — **no implementation is authorised.** The five principles below are the owner's mandatory baseline and are **not changed** by this document. Where a principle collides with another requirement or earlier proposal, the collision is reported in §4 and **a decision is requested** (§5).
- **Date:** 2026-12-10 (IST) · Prompt P-0007
- **Inputs:** owner's five principles (verbatim in [P-0007](../prompt-history/P-0007.md)), [BRD](../requirements/brd.md), [SRD](../requirements/srd.md), [SRS](../requirements/srs.md), existing ADR-0001…0008 (all Proposed, none approved).
- **Written for:** the product owner (decisions) and the engineering team (design).

## 0. Owner decisions recorded (P-0008, 2026-12-10) — read this first
The owner reviewed this baseline. The authoritative record is [decision-register.md](decision-register.md); the revised acceptance list is [architecture-acceptance-checklist.md](architecture-acceptance-checklist.md). Summary:

| Item | Owner decision |
|---|---|
| Offline (D-12) | Approved with the owner's three slices; offline in the architecture from the start without delaying the MVP |
| Spikes (D-15, D-16) | SP-1, SP-2, SP-3 approved as isolated throw-away experiments with a seven-part report; **SP-1 evidence required before ADR-0011 can be accepted**; plans in [Docs/spikes/](../spikes/README.md); execution not started |
| Database integrity (D-01) | Approved: FK integrity within each module, contracts + reconciliation across modules — [cross-module-consistency.md](cross-module-consistency.md) |
| Offline data privacy (D-02) | Approved with conditions — [security/device-data-privacy.md](../security/device-data-privacy.md) |
| Entitlement lease (D-03) | Accepted as a **proposal only**; Slice 3 — offline §9 |
| Import processing (D-04) | Resumable upload and server-side parsing approved; ZIP never retained indefinitely — [import-file-lifecycle.md](import-file-lifecycle.md); device-held retry copy awaits confirmation |
| Storage (D-06) | Normalised baseline kept; no blob/denormalisation without evidence and an ADR |
| Module dependencies (D-08) | Acceptable in principle; **verified cycle-free** — [module-contracts.md](module-contracts.md) |
| ADR acceptance | **None accepted**; dependent ADRs stay Proposed |
**Update P-0009:** Q-44 (≤ 48 h), Q-45 (24 h, conditions), Q-46, Q-47 (protection required), Q-48 (no offline premium before Slice 3), Q-49 decided; SP-1 executed, SP-2 partial, SP-3 blocked; consolidated view: [consolidated-decision-review.md](consolidated-decision-review.md); reviews of the open decisions: [open-decision-reviews.md](open-decision-reviews.md).
Open architecture decisions (as of P-0008; D-04 remainder now decided): D-04 remainder, D-05, D-07, D-09, D-10, D-11, D-13, D-14. New questions: Q-44…Q-49. Statuses in §5 below are the proposal-time statuses; the register supersedes them.

## 1. The five principles and where each is designed

| # | Principle (owner baseline) | Design document | ADR | Status |
|---|---|---|---|---|
| 1 | Backend: Clean Architecture + SOLID, modular domains, JWT access/refresh lifecycle, centralised exceptions/validation, consistent API standards | [backend-architecture.md](backend-architecture.md) | [ADR-0009](../adr/0009-backend-clean-architecture-security-api.md) | Proposed |
| 2 | Frontend: feature-based, reusable components, consistent state management, secure auth storage, error/loading states, offline, navigation | [frontend-architecture.md](frontend-architecture.md) | [ADR-0010](../adr/0010-mobile-feature-architecture-state-offline.md) | Proposed |
| 3 | Database: robust relational design, integrity, concurrency, plans, indexes **only with evidence**, pagination, isolation, migrations, backup, history, retention/deletion | [database-architecture.md](../database/database-architecture.md) | [ADR-0011](../adr/0011-relational-database-architecture.md) | Proposed (blocked on spike SP-1) |
| 4 | System: modular monolith, contracts, no cycles, controlled communication, independent testing, extraction path, no premature distribution | [system-architecture.md](system-architecture.md) | [ADR-0012](../adr/0012-modular-monolith-system-architecture.md) | Proposed |
| 5 | Offline and sync from the beginning | [offline-and-sync.md](offline-and-sync.md) | [ADR-0013](../adr/0013-offline-and-synchronization.md) | Proposed |

Each detail document contains the five items the owner required: **implementation approach, trade-offs, risks, testing requirements**, and its ADR (the fifth item).

## 2. Architecture at a glance
```mermaid
flowchart LR
  subgraph Device[Android device - React Native]
    UI[Feature UIs] --> UC[Domain use cases]
    UC --> REPO[Repositories]
    REPO --> LS[(Encrypted local store: read packs, outbox, upload sessions)]
    SYNC[Sync engine] --- LS
    REPO --> API[core/api client]
    SYNC --> API
  end
  API -- HTTPS JWT, Idempotency-Key, ETag --> APIH
  subgraph Server[Modular monolith - one codebase]
    APIH[Api host] --> IDM[Identity]
    APIH --> BILM[Billing]
    APIH --> RELM[Relationships]
    APIH --> IMPM[Imports]
    WKH[Worker host - jobs, outbox dispatch, purge] --> IMPM
    IMPM -- sync contract call --> RELM
  end
  Server --> DB[(Relational DB, schema per module)]
  IMPM --> UPS[(Transient upload store)]
```

## 3. Cross-principle consistency check
| Check | Result |
|---|---|
| Does the module graph have a cycle? | No — leveled DAG (system §1.3); the earlier event-pull hand-off created one and is replaced (C-08) |
| Does every state-changing flow have an idempotency story? | Yes — header + server store + natural/unique constraints (backend §1.5, db §4/§8, offline §6) |
| Can premium be bypassed by offline caching? | Only for data already entitled and already synced, until lease expiry (offline §9) |
| Is there any place the device computes business results? | No — presentation-level filtering/search only |
| Does a deletion reach caches, DB and backups? | Local instantly, DB instantly hidden then purged, backups age out + ledger replay (db §12.2, offline §10) |
| Are there indexes/denormalisations without evidence? | None at baseline; all are CANDIDATES with triggers (db §7) |
| Are there distributed components? | None (no broker, cache server, gateway) |

## 4. Conflicts and tensions requiring your approval
A "conflict" is reported where honouring one principle or requirement stresses another. **None of the five principles has been changed.** Each row gives my recommendation; the owner decides.

| ID | Conflict | Between | Options | Recommendation |
|---|---|---|---|---|
| **C-01** | "Primary and foreign key integrity" vs "no cross-schema foreign keys" (ADR-0003) needed for extraction | Principle 3 vs Principle 4 | (1) No cross-schema FKs; integrity via in-module FKs, idempotent events, composite keys and a reconciliation job that reports orphans. (2) Allow FKs from module tables to a tiny reference table (`identity.User`) — simple but blocks extraction/independent migrations. (3) Single schema | **(1)**; FK integrity is *complete within each module* (where all aggregates live) and cross-module references are verified by contract at write time plus reconciliation |
| **C-02** | Offline lists on device vs privacy minimisation (third-party usernames) | Principle 5 vs SRS BR-25, S-PRV | (a) Cache lists, encrypted, backup-excluded, wiped (offline §4). (b) Offline = summaries + queued uploads only | **(a)** with (b) as pre-built fallback; needs privacy sign-off and privacy-centre text |
| **C-03** | Offline premium vs server-side entitlement enforcement (BR-16, A-21) | Principle 5 vs SRS F-PLN-05 | (a) Signed entitlement lease (72 h). (b) No offline premium | **(a)**; amend A-21 |
| **C-04** | "Offline" vs server-side import processing (parser must stay central for safety, fixes, entitlement) | Principle 5 vs SRD SYS-F | (a) Offline-tolerant intake: queue + resumable upload; processing server-side. (b) On-device parsing | **(a)**; (b) rejected for now (offline §12) |
| **C-05** | "No denormalisation without proof" vs ADR-0004's blob-per-snapshot lean | Principle 3 vs ADR-0004 | Normalised membership baseline; blob only after measured failure | Adopt normalised baseline; **run SP-1 before accepting** |
| **C-06** | "Database isolation between users" — meaning | Principle 3 | (a) Logical isolation: keys, scopes, filters, optional RLS, tests. (b) DB-per-user | **(a)** |
| **C-07** | Retry of failed import (F-IMM-03) vs no server retention of the ZIP | SRS vs SRS (RV-01) | (a) Device keeps the picked file until terminal state (+7 d on failure); retry re-uploads from it. (b) Server retains ZIP briefly | **(a)**; resolves Q-10 |
| **C-08** | Earlier hand-off "Imports emits event, Relationships pulls" creates a module cycle once confirm-hold and tracked-account checks exist | ADR-0004 vs Principle 4 | (a) Imports → Relationships synchronous contract (Stage/Commit). (b) Merge modules. (c) Keep events and accept a cycle | **(a)** |
| **C-09** | "Offline from the beginning" vs MVP effort | Principle 5 vs delivery | Design everything now; implement in slices (offline §13). Not a change of principle | Approve slice plan |
| **C-10** | "No soft delete of user data" (ADR-0003) vs instant inaccessibility on deletion | SRS F-DEL-03 vs ADR-0003 | Pending-purge marker + batched purge within hours; ledger | Approve reinterpretation |
| **C-11** | Android background limits vs "interrupted upload handling / restart recovery" | Principle 5 vs platform **(verify)** | Correctness independent of background; best-effort scheduler | Accept; spike SP-2 |
| **C-12** | SRS says "offline pending Q-21; no premium offline (A-21)" vs offline-from-start | Principle 5 vs SRS | Amend SRS (§6) | Approve amendments |

## 5. Decisions requested
> Status column below is the **original proposal**; current owner responses are in [decision-register.md](decision-register.md).

Mark Approve / Amend / Reject. Unmarked items stay unapproved. Items tied to open questions say so.

| ID | Decision | Rec. | Related |
|---|---|---|---|
| D-01 | Cross-module FK policy: none across schemas; reconciliation job | Approve | C-01, ADR-0011/0012 |
| D-02 | Store server-derived lists on device (encrypted, backup-excluded, wiped); fallback summaries-only | Approve | C-02, ADR-0013 |
| D-03 | Entitlement lease (72 h) for offline premium views | Approve | C-03 |
| D-04 | Server-side parsing; resumable queued upload; device-held file for retry; on-device parsing not adopted | Approve | C-04/C-07, Q-10 |
| D-05 | Breached-password check (outbound k-anonymity lookup) — adopt or not | Owner choice (privacy review) | backend §1.4 |
| D-06 | Row-per-membership normalised baseline; alternatives only via SP-1 evidence | Approve | C-05 |
| D-07 | Logical user isolation (keys, scopes, filters, RLS candidate, tests) | Approve | C-06 |
| D-08 | Imports → Relationships synchronous ingestion contract replaces event-pull | Approve | C-08 |
| D-09 | Per-module outbox/inbox/idempotency tables; SQL-backed job queue | Approve | ADR-0012 |
| D-10 | Technology proposals: own handler pipeline (no mediator library), Argon2id, asymmetric JWT, SQLite+encryption, TanStack Query + Zustand, typed navigation, OpenAPI-generated client types | Approve/Amend | ADR-0009/0010 |
| D-11 | Pending-purge marker interpretation of "no soft delete" | Approve | C-10 |
| D-12 | Offline implementation phasing (Slices 1–3) | Approve | C-09 |
| D-13 | SRS amendments SA-01…SA-07 (§6) | Approve | — |
| D-14 | New parameter proposals (§7) | Approve/Amend | — |
| D-15 | Permit three **throw-away spikes** (code for measurement only, not product code): SP-1 database, SP-2 mobile native capabilities, SP-3 parser vs real exports (needs Q-2) | Approve | ADR-0011, §9 |
| D-16 | Accept/adjust the Step 3 gate: ADR-0011 cannot be accepted until SP-1 results are reviewed | Approve | — |

## 6. Proposed SRS amendments (not applied — they would change the approved-pending requirements)
| ID | Amendment | Reason |
|---|---|---|
| SA-01 | Replace NF-RLB-06 (offline behaviour) with the capability matrix of offline §2 | Principle 5 |
| SA-02 | Add requirements for sync status/reporting, Sync-details screen, error taxonomy (offline §8.5) | Principle 5 |
| SA-03 | Raise F-IMP-05 (resumable upload) from Should to **Must·MVP**; add chunked/verified upload (offline §8.2) | Principle 5, EC-23 |
| SA-04 | Add device-data protection requirements (encrypted store, backup exclusion, wipe triggers) under S-* | Offline §4/§10 |
| SA-05 | Add entitlement-lease requirement; amend assumption A-21 | Offline §9 |
| SA-06 | Record resolution of Q-10 (device-held file) and Q-21 (offline scope) after approval; note Q-1 token mechanics decided, sign-in methods still open | Offline §4 |
| SA-07 | Add F-IMP "intent undo window 10 s for queued deletions" and "pending deletion" state | Offline OF-R9 |
Until approved these appear only here. The change history will log them when applied.

## 7. New parameters introduced (proposals)
`REFRESH_REPLAY_SECONDS` 60 · `UPLOAD_CHUNK_BYTES` 2 MiB · `OUTBOX_MAX_AGE_DAYS` 7 · `OUTBOX_MAX_ATTEMPTS` 10 · `ENTITLEMENT_LEASE_HOURS` 72 · `LEASE_HARD_EXPIRY_DAYS` 30 · `LOCAL_FILE_RETAIN_DAYS` 7 · `OFFLINE_LIST_MAX_ENTRIES` 250,000 · queued-deletion undo window 10 s · idempotency retention 7 d · outbox/inbox/job retention 14 d.

## 8. Requirements coverage (quality attributes → mechanism)
| SRS/SRD requirement | Architectural mechanism |
|---|---|
| NF-ACY-01 correctness | Single server implementation of set logic; property tests; worked-example test |
| NF-PERF-01…03 import time | Streaming parse in isolated Worker; bulk insert; spike thresholds |
| NF-PERF-04…06 lists/search | Keyset paging; local store; virtualised lists; plan tests |
| NF-PERF-08 comparison | Merge joins on clustered membership key (to be proved by SP-1) |
| NF-RLB-03/04 stuck/lost data | Job leases; two-phase atomic ingest; idempotency; recovery manager |
| NF-RLB-06 offline | Offline-and-sync design |
| NF-SCL | Stateless Api scaling; Worker scaling; retention bounds; extraction triggers; capacity questions Q-13 open |
| NF-DUR-01 RPO/RTO | Backup design + restore drills (Q-40) |
| S-ISO, BR-03 | Layered isolation + mandatory suites |
| S-AUTH | Token lifecycle design; hashing; lockout; rate limits |
| S-UPL | Streaming, limits, isolated Worker, hostile corpus |
| S-LOG-01 | Redaction policy; scans |
| F-DEL-03/04, BR-09 | Pending-purge, batched purge, ledger, fan-out events |
| F-SUB, BR-22 | Billing module, server verification, no plan in JWT, lease for offline |
| NF-MNT-01 | Open/closed parser readers; corpus regression |
| NF-A11Y, NF-LOC | Shared components, i18n keys, a11y tests |

## 9. Pre-implementation spikes (proposed; need D-15)
| ID | Question answered | Pass criteria |
|---|---|---|
| SP-1 | Does the normalised membership model meet targets and the capacity budget? | Database §5 thresholds |
| SP-2 | Can React Native on target Android versions deliver encrypted SQLite, Keystore storage, resumable background-tolerant upload, and 10⁵-row lists acceptably? | Works on reference device(s); 10⁵ list scroll ≥ 55 fps; encrypted DB open < 500 ms; upload resumes after kill |
| SP-3 | Does the parser design handle **real** exports (formats, dates, encodings)? | NF-ACY-02 on corpus — blocked on Q-2 |
Spike code is disposable, kept out of product folders, documented here with results.

## 10. Independent architecture review (as an enterprise architecture reviewer)

### 10.1 Strengths
Few moving parts (one database, no broker); correctness concentrated on the server; offline problem reduced to *cache + intent outbox*; integrity and isolation enforced at several layers; extraction path kept without paying for it; every decision has measurable gates and tests.

### 10.2 Findings
| ID | Sev | Finding | Action |
|---|---|---|---|
| AR-01 | **High** | Offline-from-the-start materially raises MVP scope (encrypted store, outbox, resumable upload, recovery, status UI, lease) and schedule risk | D-12 slice plan; owner to confirm priority vs time-to-market |
| AR-02 | **High** | On-device third-party personal data is a privacy and Play Data-Safety matter | D-02; legal review (Q-12); privacy-centre text; fallback ready |
| AR-03 | **High** | Database volume/performance unproven (10⁹ rows is an assumption) | SP-1 gate; do not freeze schema |
| AR-04 | High | Q-9 (normalisation, collation) must be decided before schema freeze, or data migration follows | Decide before ADR-0011 acceptance |
| AR-05 | High | Hosting (Q-18) unresolved: upload store, secrets, backups, RLS, observability depend on it | Decide before implementation planning |
| AR-06 | Medium | React Native native-module maturity (SQLCipher-class DB, Keystore, background work) is unproven | SP-2 |
| AR-07 | Medium | Worker memory for de-duplicating very large lists (10⁶ entries) | Streaming + external-sort or bounded set; limits; SP-1/SP-3 measure |
| AR-08 | Medium | Lease-based offline premium may conflict with business intent | D-03 |
| AR-09 | Medium | Parser conclusions still rest on unverified export assumptions (Q-2) | SP-3; all VERIFY items stay open |
| AR-10 | Medium | SQL Server cost/licensing/ops model under the chosen host is unknown | Q-18; consider managed offering in decision |
| AR-11 | Medium | Test effort is large (fault injection, device matrix, SQL Server containers, device farm) | CI infrastructure plan before coding |
| AR-12 | Medium | Notifications are conditional (Q-8); status mechanism without push relies on foreground polling | Keep optional behind ports |
| AR-13 | Low | Mediator-library licensing statement is from memory | Verify before finalising D2 |
| AR-14 | Low | Android Keystore/encrypted-preferences library status is from memory | Verify at SP-2 |
| AR-15 | Low | Folder scaffold (ADR-0007/folder-structure.md) lacks `core/sync`, `core/db`, idempotency building block, `Sync` endpoint folder | Update scaffold only after approval |

### 10.3 Missing requirements/decisions surfaced
Minimum supported app version policy (Q-43); sign-in methods (Q-1); data-residency (Q-18); capacity (Q-13); retention values (Q-6); free-tier unit (Q-26); crash/analytics policy (Q-7); push/notification channel (Q-8); incident response (Q-42).

### 10.4 What would make this review change
Real export samples (Q-2) altering the parser design; SP-1 failing thresholds; privacy counsel rejecting on-device storage; owner choosing on-device processing (reverses D-04).

## 11. Test strategy roll-up
| Layer | Mandatory suites (IDs) |
|---|---|
| Architecture | SA-T1/T2, FE-T1, DB-T1 |
| Domain/unit | BE-T2/T3, FE-T2 |
| Integration (real DB) | DB-T2…T4, T7…T10, SA-T5…T8 |
| Contract | BE-T7/T8, SA-T4, FE-T8 |
| Security | BE-T5/T6/T9/T10, FE-T11, OF-T8, AC-ISO-01, AC-SEC-01/02 |
| Resilience/offline | OF-T1…T7, BE-T12 |
| Performance/scale | DB-T5/T6, OF-T10, FE-T10, BE-T11 |
| Operational | DB-T11 (restore drill), DB-T12 (retention) |
| Usability/accessibility | FE-T5, FE-T12, AC-NFR-01/02 |
Detail and gating in each design document; CI ordering: architecture → unit → integration → contract → security → nightly resilience/performance → release gates. Appended to [testing-strategy.md](../development/testing-strategy.md).

## 12. What this document does not do
It does not create projects, folders, tables, endpoints, or code; does not accept any ADR; does not change SRS/BRD/SRD (amendments are proposals); does not resolve open business questions.

## 13. Approval
| Role | Name | Decision | Date |
|---|---|---|---|
| Product owner | — | pending | — |
