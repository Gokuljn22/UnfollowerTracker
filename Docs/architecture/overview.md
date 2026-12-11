# System Architecture Overview

> **Update (P-0007, 2026-12-10):** parts of this document are superseded by the Step 3 architecture set — see [architecture-baseline.md](architecture-baseline.md) (conflicts and decisions), [system-architecture.md](system-architecture.md) and ADR-0009…0013. Unchanged sections remain valid as proposals.

> **Status: PLANNED.** Nothing described here is implemented yet. Only the folder structure exists. Decisions are in [ADRs](../adr/README.md) and are *Proposed* until the owner accepts them.

## 1. Product in one paragraph
Users upload the ZIP from Instagram's official "Download your information". The system validates it, parses followers/following JSON, stores a **snapshot**, and derives relationship categories (not following back, mutual, new, lost, …) by comparing snapshots over time. No Instagram credentials, no scraping.

## 2. Architectural style
**Modular monolith**, clean-architecture layering inside each module, DDD bounded contexts, event-driven communication between modules, **two hosts** (Api, Worker) from one codebase, one SQL Server database with a schema per module. Rationale: [ADR-0001](../adr/0001-modular-monolith-first.md), [ADR-0002](../adr/0002-bounded-contexts-and-modules.md), [ADR-0005](../adr/0005-api-and-worker-hosts.md).

Why not microservices now: small team, unproven boundaries, and every service adds deployment, contract-versioning, tracing and failure-handling cost. The only workload with a distinct scaling/risk profile (parsing untrusted archives) is isolated through the Worker.

## 3. Principles
- Domain logic has no dependency on frameworks, EF Core, HTTP or I/O.
- Dependencies point inward (Infrastructure → Application → Domain).
- A module's data and invariants belong to that module only.
- Modules talk through `Contracts` (public interfaces and integration events), never internals.
- Everything user-owned is scoped by `UserId`, enforced centrally.
- Add distributed infrastructure only with measured need ([ADR-0006](../adr/0006-defer-redis-broker-gateway.md)).
- SOLID applied pragmatically: small interfaces defined where they are consumed (Application), implemented in Infrastructure; no abstraction without a second implementation or a test-isolation need.

## 4. Component view

```mermaid
flowchart LR
  M[Mobile app\nReact Native] -->|HTTPS + JWT| API[Hosts/Api]
  API --> ID[Identity]
  API --> IMP[Imports]
  API --> REL[Relationships]
  API --> BIL[Billing]
  API --> NOT[Notifications]
  WK[Hosts/Worker] --> IMP
  WK --> REL
  WK --> NOT
  WK --> AUD[Audit]
  ID & IMP & REL & BIL & NOT & AUD --> DB[(SQL Server\nschema per module)]
  IMP --> FS[(Temp file storage)]
```

Modules never call each other's internals; the arrows between modules are events and `Contracts` only (see §6).

## 5. Layering inside a module

```
Domain          aggregates, value objects, domain events, domain services
   ▲
Application     use cases (command/query handlers), ports (interfaces), validators
   ▲
Infrastructure  EF Core, parsing, storage, external APIs — implements the ports
Contracts       integration events + small public query interfaces (the module's only public surface)
```
HTTP endpoints for each module live in `Hosts/Api/Endpoints/<Module>`. The host is the only composition root.

## 6. Communication
- **Within a module:** direct calls and domain events (same transaction).
- **Between modules, async (default):** integration events via the outbox ([ADR-0006](../adr/0006-defer-redis-broker-gateway.md)). Handlers must be idempotent (inbox).
- **Between modules, sync (rare):** a small interface in the other module's `Contracts/PublicApi` (e.g. Billing exposes an entitlement check).

## 7. Core flow: importing an export

```mermaid
sequenceDiagram
  participant App as Mobile
  participant Api
  participant Imp as Imports
  participant Wk as Worker
  participant Rel as Relationships
  participant Not as Notifications
  App->>Api: upload ZIP (authenticated)
  Api->>Imp: create ImportJob (Uploaded), store file temp, enqueue
  Api-->>App: 202 + importId
  Wk->>Imp: validate + stream-parse ZIP/JSON (limits enforced)
  Imp-->>Wk: ImportParsed event (outbox)
  Wk->>Rel: pull normalized lists via Imports.PublicApi, build snapshot, compute diff
  Rel-->>Wk: SnapshotCreated event
  Wk->>Imp: mark Completed, delete temp file and staging data
  Wk->>Not: optional "import ready" push
  App->>Api: poll status / receive push, then GET dashboard
```
A failed import never replaces the previous good snapshot: Relationships only creates a snapshot after a fully successful parse. Detail and open questions: [ADR-0004](../adr/0004-snapshot-storage-and-import-handoff.md).

## 8. Request lifecycle (Api)
HTTPS → rate limiting → authentication (JWT) → exception-handling middleware → versioned endpoint → request validation → command/query handler (pipeline behaviors: logging, validation, authorization, transaction for commands) → repository/DbContext scoped by `UserId` → response DTO.

## 9. Caching
`ICache` abstraction; in-memory first, Redis when >1 instance and measured need. Candidates: decoded current snapshot, dashboard summary (invalidated on `SnapshotCreated`). Entitlements are cached briefly. Never cache across users.

## 10. Background processing
`IBackgroundJobs` abstraction hosted by the Worker: import processing, outbox dispatch, retention cleanup, reminder notifications. Queue technology: **undecided** (needs an ADR before implementation).

## 11. Scalability and performance
- Api is stateless; scale horizontally behind a load balancer.
- Worker scales independently with memory limits; parsing is streaming, never loads the whole ZIP.
- Biggest data risk is snapshot volume: see ADR-0004 (blob-per-snapshot proposed; unmeasured).
- Diffs are sorted-set merges, O(n+m).
- Retention limits per plan bound storage growth.

## 12. Extraction strategy (microservices path)
Seams already present: own schema and DbContext per module, `Contracts`-only coupling, outbox events, Worker host. To extract a module:
1. Verify via architecture tests it has no non-Contracts references to other modules.
2. Create a new host referencing its four projects and its endpoint folder.
3. Move its schema to its own database; swap `IEventBus` to a broker for its events; replace sync `PublicApi` calls with HTTP/gRPC clients behind the same interface.
4. Put a gateway (e.g. YARP) in front; add service-to-service authentication.

Likely order if ever needed: Imports (resource-heavy) → Notifications → Billing → Relationships (read side) → Identity (last; everything depends on it).
Extraction challenges are listed in [architecture-review.md](architecture-review.md).
