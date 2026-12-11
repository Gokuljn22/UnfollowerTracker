# ADR-0006: Defer Redis, message broker and API gateway; in-process events with transactional outbox

- **Date/time:** 2026-12-10 14:35 IST
- **Status:** Proposed
- **Update 2026-12-10 15:51 IST (P-0007):** Unchanged in direction; outbox placement (per module) and job queue (SQL-backed) decided in [ADR-0012](0012-modular-monolith-system-architecture.md).

## Context
Redis, a message broker and an API gateway are standard in large systems, but each adds an operational dependency. The brief asks us to prepare the boundaries without introducing distributed infrastructure without a purpose.

## Options considered
1. Introduce Redis, broker and gateway now.
2. **Introduce none now; build the seams that make them drop-in.**

## Decision
Option 2.
- **Events:** integration events go through an `IEventBus` abstraction. The first implementation is in-process, backed by a **transactional outbox** (events written in the same DB transaction as the state change, then dispatched by the Worker) and an inbox for idempotent handling.
- **Caching:** `ICache` abstraction with an in-memory implementation. Redis is added when we run more than one Api instance and measure a need (distributed cache for decoded snapshots and rate-limit counters).
- **Gateway:** none. A single Api needs none. When a second service exists, a gateway (e.g. YARP) goes in front; `deploy/` has no gateway folder until then.
- **Background jobs:** `IBackgroundJobs` abstraction; implementation (SQL-backed queue vs. a library) is an open decision, to be recorded in its own ADR before implementation.

## Reasons
Outbox + abstractions cost little and make each later swap a one-project change. The infrastructure itself costs money, on-call time and failure modes we do not yet need.

## Advantages / Disadvantages
- (+) Reliable events from day one; no dual-write bugs.
- (−) In-memory cache is per-instance, so with multiple Api instances it is inconsistent until Redis arrives; design cached data to be safe to be stale or recomputed.

## Consequences
Module code never references Redis, a broker SDK or a gateway.

## Future considerations
Triggers to revisit: >1 Api instance with cache misses hurting; first service extraction (broker + gateway); rate limiting that must be global.
