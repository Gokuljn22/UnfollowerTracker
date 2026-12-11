# Development Plan (proposal v0.1)

- **Status:** PROPOSAL for owner approval. Nothing below beyond Phase 0 is started. Prompt P-0012, 2026-12-11.
- **Inputs:** SRS release slicing (MVP → R1.1 → R1.2), module graph ([module-contracts.md](../architecture/module-contracts.md)), offline slices ([offline-and-sync.md §2A](../architecture/offline-and-sync.md)), spike results ([SP-1](../spikes/SP-1-results.md), [SP-2](../spikes/SP-2-results.md)), current code ([identity-module.md](identity-module.md)).
- **Effort sizes are estimates, not commitments:** S ≈ 2–4 working days, M ≈ 1–2 weeks, L ≈ 2–4 weeks for one developer working with an AI assistant. They exclude waiting on decisions, Instagram export samples, store review and legal work.

## 1. Working rules (apply to every phase)
1. One vertical slice at a time: domain → application → persistence (migration) → API → tests → docs → owner review.
2. **Definition of done:** builds with 0 warnings; unit + integration + architecture tests green; no vulnerable packages; API catalogue and status docs updated; deviations from ADRs listed; owner demo.
3. Dependencies only on lower-level modules' Contracts; architecture tests extended with each module.
4. No index or denormalisation without logged evidence (db §7); queries follow the SP-1 forms (two-transaction staging, dictionary-ordered keyset, PAGE compression).
5. Secrets only in user-secrets / secret store; development database uses a dedicated login (not `sa`).
6. ADRs move to Accepted only on the owner's decision and when their evidence gates are met.

## 2. Roadmap at a glance
| Phase | Content | SRS release | Size | Hard dependencies |
|---|---|---|---|---|
| **0** | Docs, architecture, spikes, Identity module (users/roles CRUD, JWT) | — | done | — |
| **A** | Foundation hardening (see §3) | MVP | S–M | none |
| **B** | **Relationships** module (tracked accounts, snapshots, lists, comparisons, ignore list) | MVP / R1.1 | L | Q-9, Q-4 defaults |
| **M1** | Mobile shell: auth, secure storage, API client, empty dashboard, guide | MVP | M | Android tooling + device |
| **C** | **Imports** module + parser + resumable upload + file lifecycle | MVP | L | **Q-2 real exports** (parser); B |
| **M2** | Mobile: import flow, lists, real dashboard, Slice 1 offline (outbox, upload recovery, sync status, counts cache) | MVP | L | B, C, M1 |
| **D** | Deletion + privacy: account/data deletion fan-out, retention jobs, privacy centre | MVP | M | A, B, C; Q-6 values |
| **E** | History + comparisons UI, anomaly confirmation, staleness (R1.1) | R1.1 | M | B, M2 |
| **F** | Billing + premium gating + Slice 3 lease decision (R1.2) | R1.2 | L | Q-5, Q-26, Q-17; owner approval of lease |
| **G** | Offline Slice 2: cached lists + protection (D-17), conflict handling | R1.1/1.2 | M–L | SP-2 device run, D-17 |
| **H** | Release hardening: load/perf tests, pen-test, accessibility, Play compliance, observability, backups/restore drill, CI/CD | MVP gate | M | hosting (Q-18), legal (Q-12, Q-16) |
**MVP = A + B + M1 + C + M2 + D (+ H).** Billing is deliberately after MVP.

## 3. Phase A — Foundation hardening (before building on Identity)
> **Detailed plan (P-0013): [phase-a-implementation-plan.md](phase-a-implementation-plan.md)** — awaiting owner approval. Owner baseline decisions recorded there (dedicated SQL login, outbox/worker waits for D-09, Q-4/Q-26 defaults, tooling and synthetic-data approvals).
| Item | Why |
|---|---|
| Dedicated SQL login for `UnfollowersDev` (no `sa`); document setup script | security hygiene |
| `Idempotency-Key` support (store + replay) in the API host | required by offline design; every later POST depends on it |
| Session-revocation check on access tokens (`sid`) for sensitive routes; cache ≤ 60 s | disabled/logged-out users are cut off sooner than 15 min |
| Audit events (minimal) via outbox-ready abstraction | S-LOG-02; later modules reuse it |
| Per-module outbox/inbox + job table skeleton + Worker host stub (decision D-09 still open — build only if approved) | needed by B/C for events and imports |
| CI workflow (build, test, vulnerability scan, architecture tests) with SQL Server service | `.github/workflows` is empty |
| OpenAPI export + generated TypeScript client types | feeds mobile; contract drift gate |
| Account self-deletion endpoint (Identity side of the deletion fan-out) | prerequisite for Phase D |
| Remaining Identity decisions: Q-1 sign-in methods, Argon2id (D-10), email verification | user-visible behaviour |

## 4. Phase B — Relationships module (first business module)
Slices, each with tests and migration:
1. **Tracked accounts:** create/list/delete; ownership checks; one per user in MVP (Q-4 default), limit as a parameter.
2. **Snapshot ingestion contract:** `ISnapshotIngestion.Stage/Commit/Discard` — idempotent on `importId`; two-transaction staging; unique content hash; per-account application lock; out-of-order insertion ordering. *(No parser needed: tests feed synthetic lists.)*
3. **Category lists:** not following back, you don't follow back, mutual — keyset pages in dictionary order, search, counts.
4. **Dashboard counts** endpoint (aggregate only — feeds the Q-49 counts cache).
5. **Comparisons:** new/no-longer-present followers, following changes, mutual change; SRS worked example as a golden test; property tests on the set algebra.
6. **Ignore list** (R1.2-tagged but cheap; optional here).
7. **Isolation suite:** user B can never read/modify user A's tracked accounts/snapshots (AC-ISO-01); SQL-level check.
8. **Performance gate:** re-run SP-1 query set against the real schema (100k/1M) and record in the decision log; adopt only evidenced indexes.
Entitlements are a stub (`IEntitlements` returning Free-level) until Billing.
**Decisions needed:** Q-9 normalisation/collation (must precede the migration), Q-4, Q-26 (compute everything, gate later), Q-27 and history limit unit if limits are enforced.

## 5. Phase M1 — Mobile shell (can run in parallel with B)
React Native + TypeScript, feature folders per ADR-0008/0010: `core/api` (single-flight refresh, idempotency keys, error normalisation), secure token storage (Keystore-backed), navigation + auth guard, login/register/logout screens, **empty dashboard with real empty state** ("import your Instagram data"), guide screens (10 steps), settings/privacy placeholders, shared loading/empty/error components, i18n keys, ESLint boundary rules + tests.
**Prerequisites:** approval to install Node/React Native/Android SDK/JDK (outside repo as far as possible), a test device or emulator. SP-2 device hypotheses H2/H3 (token storage, backup exclusion) run here as the first task.

## 6. Phase C — Imports module
Upload sessions (create/chunk/complete, SHA-256, resume), import state machine, job table + Worker, safe ZIP/JSON streaming parser behind `IExportFormatReader`, normalisation (Q-9), duplicate/invalid handling, anomaly hold, file lifecycle caps (24 h, verified + audited deletion), hostile-archive corpus (RD-07…10), `Imports → Relationships` ingestion call.
**Blocked on Q-2 (real exports) for the real format readers;** until then build the pipeline and hostile-archive defences against synthetic exports and clearly mark readers as "unverified format". SP-3 runs as soon as samples exist.

## 7. Phase M2 — Mobile import, lists, dashboard, Slice 1 offline
File picker → app-private copy (48 h rule) → resumable upload → import status → category lists (online) → dashboard with real counts + counts cache → outbox, recovery manager, sync status UI, interrupted-upload handling, logout wipe rules.

## 8. Phase D — Deletion and privacy
`UserDeletionRequested` fan-out with pending-purge + batched purge + deletion ledger, retention/cleanup jobs, "delete import / all data / account", privacy centre content, reconciliation job; restore-drill including ledger replay.

## 9. Later phases (outline)
E: history/timeline, comparison UI, size-anomaly confirmation UI, staleness. F: Billing (Play verification, entitlement states, lapse handling), real gating, lease decision. G: Slice 2 offline (encrypted cached lists, D-17 protection, conflicts, undo window). H: pen-test, load tests on production-class hardware, accessibility audit, Data Safety form, backup/restore, observability, release pipeline.

## 10. Suggested order and parallelism
```
A ──► B ─────────────► C ──► D
 └──► M1 ─────────────────► M2 ──► E ──► G
                         (needs B,C)    F (after MVP)       H (gate before any release)
```
Two tracks can run in parallel once A is done: **backend (B → C → D)** and **mobile (M1 → M2)**.

## 11. Risks to the plan
| Risk | Mitigation |
|---|---|
| No real Instagram exports (Q-2) stalls Imports | Build pipeline/defences first; request samples now; SP-3 immediately on arrival |
| Mobile toolchain not installed / no device | Decide early; M1 starts with the SP-2 device tests |
| Open decisions (Q-1, D-09, D-10, Q-9, Q-18) change schema or auth | Decide Q-9 before B's migration; keep ports (hasher, token service) swappable |
| Scope growth from offline | Slices fixed by owner; Slice 1 only in MVP |
| Single database performance beyond SP-1 evidence | Perf gate in B and H; remedies D→B→C only with evidence + ADR |
| Legal/store blockers (trademark, Data Safety, deletion URL) discovered late | Start Q-12/Q-16 early; track in H |

## 12. Decisions requested to start
1. Approve this plan (or reorder phases).
2. Phase A scope — especially: dedicated DB login, build the outbox/worker skeleton now or at Phase C (needs D-09).
3. Q-9 default normalisation, Q-4 one account in MVP, Q-26 compute-all-gate-later.
4. Mobile: approve toolchain installation and say what device/emulator you will test on.
5. Provide Instagram export samples (Q-2) and authorise their use — or confirm Imports will start with synthetic data only.
6. Hosting direction (Q-18), even provisional, to size H.
