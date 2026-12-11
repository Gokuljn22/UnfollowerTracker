# System Architecture — Modular Monolith (Baseline Principle 4)

- **Status:** PROPOSED DESIGN — owner-approved *direction* (modular monolith first); the details below await owner review. **Nothing is implemented.**
- **Date:** 2026-12-10 (IST) · Prompt P-0007 · ADR: [ADR-0012](../adr/0012-modular-monolith-system-architecture.md)
- **Owner decision (P-0008):** the leveled module approach and the synchronous Imports→Relationships ingestion contract are *approved in principle*; cycle-freedom was **verified** and contracts catalogued in [module-contracts.md](module-contracts.md); cross-module consistency and recovery are in [cross-module-consistency.md](cross-module-consistency.md).
- **Inputs:** [SRS](../requirements/srs.md), [SRD](../requirements/srd.md), approved principles in [architecture-baseline.md](architecture-baseline.md).
- Replaces the "component view / core flow / communication" parts of [overview.md](overview.md) and the hand-off in [ADR-0004](../adr/0004-snapshot-storage-and-import-handoff.md) (see §5 and conflict C-08).

## 1. Implementation approach

### 1.1 Shape
One deployable codebase, **two hosts** (Api, Worker — ADR-0005), **six modules**, one relational database with one schema per module. No broker, no cache server, no gateway ([ADR-0006](../adr/0006-defer-redis-broker-gateway.md) retained). Everything below can be built without any distributed infrastructure.

```mermaid
flowchart TB
  subgraph Hosts
    API[Api host]
    WK[Worker host]
  end
  subgraph Modules
    ID[Identity]
    BIL[Billing]
    REL[Relationships]
    IMP[Imports]
    NOT[Notifications]
    AUD[Audit]
  end
  API --> ID & BIL & REL & IMP & NOT
  WK --> IMP & REL & NOT & AUD & BIL & ID
  BIL -- Identity.Contracts --> ID
  REL -- Identity.Contracts, Billing.Contracts --> BIL
  IMP -- Relationships.Contracts, Billing.Contracts --> REL
  NOT -. consumes events .-> IMP
  NOT -. consumes events .-> BIL
  NOT -. consumes events .-> REL
  AUD -. consumes events .-> IMP
  AUD -. consumes events .-> BIL
  AUD -. consumes events .-> ID
  AUD -. consumes events .-> REL
```

### 1.2 Module responsibilities (unchanged from ADR-0002, sharpened)
| Module | Owns | Does **not** own |
|---|---|---|
| **Identity** | users, credentials, sessions/refresh tokens, consent records, deletion orchestration (request + completion tracking) | any Instagram data |
| **Billing** | plans, entitlements, subscriptions, store verification, entitlement lease issuing | feature logic (it only answers "what is allowed") |
| **Relationships** | tracked accounts, snapshots, memberships, ignore list, comparisons, read models for clients | file formats, uploads |
| **Imports** | upload sessions, import lifecycle, archive validation, parsing, normalisation, orchestration of ingestion | what a snapshot means or how it is stored |
| **Notifications** | preferences, delivery (conditional on Q-8) | — |
| **Audit** | append-only minimal security log | — |

### 1.3 Dependency graph (normative)
Levels (a module may depend only on `Contracts` of **lower** levels):

| Level | Module | May reference (Contracts only) |
|---|---|---|
| 0 | Identity | — |
| 1 | Billing | Identity |
| 2 | Relationships | Identity, Billing |
| 3 | Imports | Identity, Billing, Relationships |
| 4 | Notifications, Audit | Identity, Billing, Relationships, Imports (events only; nobody depends on them) |

Rules (extend [dependency-rules.md](dependency-rules.md)):
1. The module graph is a **DAG**: a module references only the `Contracts` of **lower-level** modules, never of equal or higher ones. Events therefore flow from lower-level publishers to higher-level subscribers (e.g. Relationships → Notifications). The single exception is `ModuleDeletionCompleted` (§1.4).
2. `Contracts` projects contain only: interfaces, DTOs/records, integration event types, id types. They reference nothing but `SharedKernel` primitives and never each other.
3. Cross-module **commands** are synchronous in-process calls through `Contracts` interfaces (e.g. `Imports → IBillingEntitlements`). Cross-module **facts** are integration events (outbox).
4. Hosts are the composition roots. One documented composition-only exception: the `Sync` endpoint folder aggregates version stamps from several modules' `Contracts` query interfaces (it contains no business logic).
5. Account deletion is the only fan-in: every module consumes `Identity.Contracts.UserDeletionRequested`.

### 1.4 Communication
| Need | Mechanism | Consistency | Idempotency |
|---|---|---|---|
| Ask another module a question (entitlement, tracked-account ownership) | sync call via `Contracts` interface | immediate | read-only |
| Tell another module to do work in the same use case (ingest a parsed snapshot) | sync call via `Contracts` interface, **owned by the lower-level module** | atomic inside the callee's transaction | caller supplies `ImportId` as idempotency key |
| Announce a fact (import completed, snapshot committed, subscription changed, user deletion requested) | integration event → **outbox in the publisher's schema** → Worker dispatcher → consumer handler | eventual, at-least-once | consumer **inbox** (message id) in the consumer's schema |
| Fan-out deletion | `UserDeletionRequested(userId, requestId)` event; each module deletes and emits `ModuleDeletionCompleted` back to Identity — see below | eventual | request id |

*Note on the one upward event:* `ModuleDeletionCompleted` flows from higher modules to Identity (level 0). This is permitted because Identity subscribes to a single, generic, payload-free event type defined in `SharedKernel` (`ModuleDeletionCompleted(moduleName, requestId)`), so Identity gains no compile-time dependency on any module. This is the only upward event and is covered by the architecture tests (§4).

### 1.5 Outbox, inbox, jobs (decides the open item in ADR-0003/0006)
- **One outbox table and one inbox table per module schema.** Rationale: a module writes its own state and its own events in one local transaction; no shared table couples modules; extraction takes the module's outbox with it.
- A single dispatcher in the Worker polls every module's outbox (ordered per aggregate), publishes in-process, marks dispatched. At-least-once; inbox de-duplicates by message id.
- **Job queue = SQL-backed durable job table** (per module, same schema), not a library or broker: jobs have `Status`, `LeaseUntil`, `Attempts`, `NextAttemptAt`; a worker claims a job with a short update-with-lock (skip-locked) statement; an expired lease returns the job to the queue (gives NF-RLB-03 "no stuck import"). No new infrastructure; trivially swappable behind `IBackgroundJobs`.
- Retention/deletion/purge are jobs of the same kind.

### 1.6 Import ingestion — the changed hand-off (replaces ADR-0004 "Y")
```mermaid
sequenceDiagram
  participant C as Client
  participant A as Api (Imports endpoints)
  participant I as Imports
  participant W as Worker
  participant R as Relationships
  participant B as Billing
  C->>A: create import (clientRequestId, trackedAccountId, size, sha256)
  A->>I: CreateImport
  I->>B: IEntitlements.Check(limits, rate)
  I->>R: ITrackedAccounts.AssertOwned(userId, trackedAccountId)
  A-->>C: importId + upload session
  C->>A: upload chunks (resumable)
  C->>A: complete
  A->>I: MarkReceived, enqueue job
  W->>I: claim job; validate + stream-parse (limits)
  I->>R: ISnapshotIngestion.Stage(importId, userId, trackedAccountId, lists stream)
  R-->>I: Staged | Anomaly | NoChange | Rejected
  alt Anomaly
    I-->>C: status AwaitingConfirmation (via status read)
    C->>A: confirm / decline
    A->>I: Confirm
  end
  I->>R: ISnapshotIngestion.Commit(importId)
  R-->>I: SnapshotCommitted(snapshotId)
  I->>I: status Completed, delete upload file
  Note over R: SnapshotCommitted event via Relationships outbox → Notifications, Audit
```
Properties: Imports depends on Relationships (not vice versa) so there is **no cycle**; `Stage` and `Commit` are idempotent on `importId`; a crash between `Commit` and Imports' own status update is repaired by the job re-running `Commit` (returns the existing snapshot). Lists travel as a forward-only stream inside the same process; Imports has **no staging copy** of user lists (smaller privacy surface than the earlier design).

## 2. Trade-offs
| Choice | Gain | Cost |
|---|---|---|
| Modular monolith | One deploy, local transactions, cheap ops, boundaries enforceable by tests | Scale per deployment; boundary erosion without discipline |
| Contracts-only coupling and DAG levels | No cycles; each module testable with fakes; extraction cost bounded | Occasional duplication of small DTOs; strict review |
| Outbox per module | No shared mutable table; extraction-ready | N outbox tables to poll; dispatcher must fan in |
| SQL-backed jobs | Zero infra; transactional enqueue with business data | Polling latency (seconds); DB load; not for very high job rates (revisit by measure) |
| Sync Imports→Relationships call | Simple, atomic, no cycle, no staging copy | Imports/Relationships are released together; extracting Relationships later turns this call into a network call (needs idempotency, already designed) |
| Worker host separate | Resource isolation for hostile input | Two deployables to operate |

## 3. Risks
| ID | Risk | Likelihood | Impact | Mitigation |
|---|---|---|---|---|
| SA-R1 | Boundary erosion (shortcuts across modules) | High | High | Architecture tests in CI from the first commit; code owners per module |
| SA-R2 | A "shared" project becomes a dumping ground (`SharedKernel`, `BuildingBlocks`) | Medium | Medium | Rule: SharedKernel holds only primitives; additions need review |
| SA-R3 | Single database becomes the bottleneck/blast radius | Medium | High | Measure per module (query store); extraction triggers §6; read replica option |
| SA-R4 | Outbox backlog or dispatcher failure delays notifications/audit | Medium | Medium | Backlog metric + alert; events are non-critical to correctness of snapshots |
| SA-R5 | Hot module (Imports) memory pressure in Worker | Medium | High | Streaming parse, hard limits, worker memory cap, one import per worker slot |
| SA-R6 | Deletion fan-out partially fails | Medium | High | Idempotent per-module deletion + completion events + visible status + retry |
| SA-R7 | Release coupling between Imports and Relationships | Medium | Low | Contract tests; additive contract changes only |

## 4. Testing requirements
| ID | Test | Gate |
|---|---|---|
| SA-T1 | **Architecture tests**: allowed project references; module DAG levels; Contracts reference nothing; Domain has no framework refs; endpoint folders reference only own module (+ Sync exception); no DbContext maps another schema; `ModuleDeletionCompleted` is the only upward event | CI, first stage, must pass |
| SA-T2 | **No-cycle test**: build module graph from assemblies and assert acyclic | CI |
| SA-T3 | **Module isolation tests**: each module's tests run with all other modules replaced by fakes of their `Contracts` | per-module CI |
| SA-T4 | **Contract tests** for each `Contracts` interface and event schema (versioned, additive-only check via snapshot of public surface) | CI |
| SA-T5 | **Outbox/inbox tests**: crash after commit before dispatch → event delivered exactly-once-effect; duplicate delivery → single effect | integration |
| SA-T6 | **Job lease tests**: killed worker mid-job → job reclaimed within lease; no duplicate snapshot | integration + fault injection |
| SA-T7 | **Ingestion idempotency**: `Stage`/`Commit` repeated N times → one snapshot (AC-IMP-07) | integration |
| SA-T8 | **Deletion fan-out**: kill each module mid-deletion → eventual completion, status accurate (AC-DEL-03) | integration |
| SA-T9 | **Extraction rehearsal** (before first release and yearly): run Imports as a separate process against the same DB with an HTTP implementation of `Relationships.Contracts` stub; suite stays green | scheduled |

## 5. What this changes in earlier documents (not yet edited, awaiting approval)
- `ADR-0004` hand-off option Y (event + pull) is replaced by §1.6 (decision in ADR-0012/ADR-0011). `bounded-contexts.md` "Consumes" columns for Relationships and Imports change accordingly.
- `dependency-rules.md` gets rules 1–5 of §1.3 and the SA-T1/T2 tests.
- Outbox placement: per module (resolves the open item in ADR-0003).

## 6. Microservice extraction — triggers and path
Extraction is considered **only** when at least one measured trigger holds for ≥ 30 days:

| Trigger | Measure |
|---|---|
| Independent scaling | A module's CPU/memory forces scaling the whole deployment by ≥ 2× while others stay < 40 % utilised |
| Independent deployment | ≥ 2 teams blocked weekly by shared release cadence |
| Team ownership | A module owned by a team ≥ 3 engineers with a different release rhythm |
| Fault isolation | Incident post-mortems attribute ≥ 2 outages to one module's resource use |
| Regulatory/data boundary | Law or contract demands separate storage/region |

Likely order (unchanged): Imports → Notifications → Billing → Relationships read side → Identity. Steps: run architecture tests; new host referencing the module's four projects; move schema to its own database; replace in-process `Contracts` calls with network clients behind the same interfaces (idempotency already required); introduce a broker and gateway **at that time** (ADR-0006).
