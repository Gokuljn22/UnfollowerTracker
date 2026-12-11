# ADR-0001: Modular monolith first, microservices-ready

- **Date/time:** 2026-12-10 14:35 IST
- **Status:** Proposed
- **Update 2026-12-10 15:51 IST (P-0007):** Direction **approved by the owner** as Baseline Principle 4; refined by [ADR-0012](0012-modular-monolith-system-architecture.md). Still *Proposed* until the owner accepts the ADR set.

## Context
Commercial product, Android-first, possibly millions of users eventually, built by a small team that will grow. The workload has two very different shapes: cheap interactive reads (dashboard, lists) and heavy, bursty import processing (ZIP + JSON parsing, set diffs).

## Options considered
1. **Microservices from day one.**
2. **Plain layered monolith** (no internal boundaries).
3. **Modular monolith** with enforced module boundaries, deployable as one unit, extractable later.

## Decision
Option 3. One deployable codebase and one SQL Server database, split into modules with compile-time and test-enforced boundaries. Only one scaling seam is separated now: the background Worker host ([ADR-0005](0005-api-and-worker-hosts.md)).

## Reasons
- A small team pays a heavy tax for microservices: distributed transactions, versioned contracts, per-service CI/CD, observability, network failure handling. None of this buys anything yet.
- The domain boundaries are not yet proven by production traffic. Wrong service boundaries are far more costly to fix than wrong module boundaries.
- Option 2 makes later extraction a rewrite.

## Advantages / Disadvantages
- (+) Simple operations, local transactions, fast development, one deploy.
- (+) Boundaries enforced by architecture tests, so extraction stays cheap.
- (−) Scale is per deployment, not per module (mitigated by the Worker split and horizontal scaling of identical instances).
- (−) Requires discipline; boundaries erode without the architecture tests.

## Consequences
- Modules communicate only via `Contracts` (public interfaces and integration events), never via another module's internals or tables.
- Architecture tests run in CI and fail the build on violations.

## Future considerations
Extract a module only when there is evidence: independent scaling need, independent release cadence, team ownership, or fault-isolation need. Likely first candidate: Imports (CPU/memory heavy). See `docs/architecture/overview.md` § Extraction strategy.
