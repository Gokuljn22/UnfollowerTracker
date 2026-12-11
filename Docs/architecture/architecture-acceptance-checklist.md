# Architecture Acceptance Checklist (revised)

> **Update P-0009:** Q-44…Q-49 are now decided (see [consolidated-decision-review.md](consolidated-decision-review.md)); §C.2 below is historical. Open items: D-05, D-07, D-09, D-10, D-11, D-13, D-14 ([reviews](open-decision-reviews.md)), D-17, SP-1 sufficiency judgement, device-based SP-2.

- **Revision:** 2 — 2026-12-10 (IST), after the owner's review (P-0008). Supersedes the implicit acceptance conditions of [architecture-baseline.md §5](architecture-baseline.md).
- **Purpose:** the owner ticks this list before authorising the next phase. **No ADR is Accepted today.** Nothing here authorises implementation, folders, packages, schemas or spikes' execution.
- **Legend:** ✅ done and evidenced in documents · 🟡 documented, awaiting owner confirmation · ⛔ not done / blocked · ◻ owner decision needed.

## A. Gates before any implementation or spike execution

| # | Gate | State | Evidence / what remains |
|---|---|---|---|
| A1 | Owner decisions recorded in a register | ✅ | [decision-register.md](decision-register.md) |
| A2 | Offline slices defined as the owner specified, with a clear offline-vs-online matrix | 🟡 | [offline-and-sync.md §2A](offline-and-sync.md); owner to confirm the Slice 1/2 boundary interpretation (Q-46, Q-49) |
| A3 | Cross-module integrity: guarantees and failure recovery documented | 🟡 | [cross-module-consistency.md](cross-module-consistency.md) |
| A4 | Module dependency graph verified acyclic; contracts defined | 🟡 | [module-contracts.md §4](module-contracts.md): cycle-free, 0 level violations, negative test passed |
| A5 | Device-data privacy conditions documented (retention, logout, deletion, device loss, never-retained data) | 🟡 | [security/device-data-privacy.md](../security/device-data-privacy.md); app-lock open (Q-47) |
| A6 | Import file lifecycle documented; ZIP never retained indefinitely | 🟡 | [import-file-lifecycle.md](import-file-lifecycle.md); caps need owner values (Q-45); device copy needs approval (Q-44) |
| A7 | Entitlement lease documented as a **proposal** (expiry, revocation, device binding, clocks, revalidation) | 🟡 | [offline-and-sync.md §9](offline-and-sync.md); decision deferred to Slice 3 (Q-48) |
| A8 | Spikes executed under the isolation protocol with seven-part reports | 🟡 | SP-1 executed ([results](../spikes/SP-1-results.md)); SP-2 **partial** ([results](../spikes/SP-2-results.md)); SP-3 blocked |
| A9 | Normalised snapshot baseline kept; no blob/denormalisation without evidence + ADR | ✅ | ADR-0011, database §5/§7 |
| A10 | ADR statuses honest: none Accepted; dependent decisions stay Proposed | ✅ | ADR index |
| A11 | Remaining product-owner questions identified | ✅ | §C below |
| A12 | Owner approves the **next phase** explicitly | ◻ | Owner |

## B. Conditions for moving each ADR from Proposed to Accepted

| ADR | Owner-approved so far | Still required before acceptance | Evidence needed | Suggested acceptance scope |
|---|---|---|---|---|
| **0009** Backend | Direction (Principle 1) | D-10 (technology picks: no mediator library, Argon2id, asymmetric JWT, replay-tolerance values, lifetimes); D-05 (breached-password lookup); Q-1 (sign-in methods); Q-43 (minimum app version policy) | Verify the MediatR licence statement and hashing-library choice (AR-13) | Accept once D-10, D-05, Q-1, Q-43 answered |
| **0010** Mobile | Direction (Principle 2) | D-10 (state-management and library picks); Q-19, Q-20; D-02 conditions in force | **SP-2** results (encrypted DB, Keystore, list performance, library maturity) | Accept after SP-2 |
| **0011** Database | Direction; **D-01** (FK compromise); **D-06** (normalised baseline); **D-16** (SP-1 gate) | **SP-1 evidence sufficient** (owner's explicit condition); D-07 (isolation interpretation); D-11 (pending-purge); D-09 (outbox/idempotency tables); Q-9 (normalisation/collation), Q-13 (scale), Q-18 (hosting), Q-6 (retention), Q-5/Q-26/Q-27 | **SP-1** report; execution-plan log | **Do not accept before SP-1**; after SP-1 accept with the measured parameters |
| **0012** System | Direction; **D-08 approved in principle** (verification done) | Owner confirmation of [module-contracts.md](module-contracts.md) and [cross-module-consistency.md](cross-module-consistency.md); D-09 | Cycle verification (done); architecture tests exist at first CI stage (post-approval) | Accept after owner confirms those documents and D-09 |
| **0013** Offline | Direction; **D-12** (slices); **D-02** with conditions; resumable upload + server-side parsing | D-04 remainder (device file copy, Q-44); Q-45 (retention numbers); Q-46, Q-47, Q-49; D-03 lease is a *proposal* (Slice 3) | **SP-2** (H5, H7, H8) | **Split acceptance**: accept the Slice 1–2 decisions (D1–D9) after SP-2 and the open items; keep **D10 (lease) Proposed** until Q-48 is decided |
| 0001, 0002 | Direction (Principle 4) | Follow ADR-0012 | — | Accept together with 0012 |
| 0003 | Partly (D-01) | D-11 wording; follow ADR-0011 | SP-1 | Accept as revised with 0011 |
| 0004 | — | Mark **Superseded** when 0011 and 0012 are accepted | — | — |
| 0005, 0006, 0007, 0008 | Direction only | 0005/0006: D-09; 0007: folder changes noted in AR-15; 0008: with 0010 | — | Accept with their parent ADRs |

## C. Remaining product-owner questions

### C.1 Architecture decisions the owner has not yet answered
| ID | Decision | Needed for |
|---|---|---|
| D-04 (remainder) | Device keeps the picked file up to 7 days after a **failed** import to allow retry (Q-44) | ADR-0013, Slice 1 |
| D-05 | Breached-password lookup (outbound k-anonymity query) — adopt or not | ADR-0009 |
| D-07 | Interpretation of "database isolation between users" as logical isolation (not DB-per-user) | ADR-0011 |
| D-09 | Per-module outbox/inbox/idempotency tables; SQL-backed job queue | ADR-0011/0012 |
| D-10 | Technology proposals | ADR-0009/0010 |
| D-11 | Pending-purge marker vs "no soft delete" | ADR-0011 |
| D-13 | SRS amendments SA-01…SA-09 (re-worded in the register) | SRS v0.2 |
| D-14 | Parameter proposals (incl. new retention caps) | all |

### C.2 New questions from this update
| ID | Question | Needed before |
|---|---|---|
| Q-44 | Is a bounded (≤ 7 days after failure) app-private copy of the export file on the device acceptable for retry? | Slice 1 |
| Q-45 | Are the server file-retention caps acceptable (abandoned upload 24 h; absolute ZIP cap 24 h; deleted at end of parsing)? | Slice 1 |
| Q-46 | Confirm interpretation: Slice 1 stores **no username lists** on the device (only outbox, upload sessions, file copy, import statuses, sync metadata); cached lists start in Slice 2 | Slice 1 |
| Q-47 | Should cached lists require an app-lock (PIN/biometric), a secure-screen flag, or a warning on devices without a lock screen? | Slice 2 |
| Q-48 | Is any offline premium acceptable; TTL (proposal 72 h); device binding strength; refund/chargeback tolerance | Slice 3 |
| Q-49 | Should a counts-only dashboard cache be pulled into Slice 1 (low sensitivity, no usernames)? | Slice 1 |

### C.3 Previously open questions that still gate the architecture (unchanged)
Q-1 sign-in methods · Q-2 real export samples (**blocks SP-3**) · Q-3 backend data scope · Q-4 one vs multiple Instagram accounts · Q-5/Q-26/Q-27 plan limits and lapse · Q-6 retention values · Q-9 username normalisation/collation · Q-12 legal basis · Q-13 scale · Q-18 hosting · Q-25 MVP scope · Q-40 availability/RPO/RTO · Q-43 supported app version policy. See [open-questions-register.md](../requirements/open-questions-register.md).

## D. What the owner is asked to do next
1. Review A2–A8 and tick or comment.
2. Answer C.1 and C.2 (or accept my defaults in the register for each).
3. Provide sample exports (Q-2) if SP-3 should run.
4. Confirm that spike **execution** waits for the next-phase approval (decision-register §5).
5. Explicitly approve (or not) the next phase.

## E. Sign-off
| Role | Name | Decision | Date |
|---|---|---|---|
| Product owner | — | pending | — |
