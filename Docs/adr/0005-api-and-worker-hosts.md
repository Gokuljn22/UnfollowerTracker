# ADR-0005: Two hosts from one codebase — Api and Worker

- **Date/time:** 2026-12-10 14:35 IST
- **Status:** Proposed
- **Update 2026-12-10 15:51 IST (P-0007):** Unchanged; see [ADR-0012](0012-modular-monolith-system-architecture.md) for job queue and outbox decisions.

## Context
Import processing parses user-supplied archives (CPU, memory, adversarial input). Interactive API traffic must stay responsive and isolated from that.

## Options considered
1. Process imports in-process inside the API.
2. **A second host (Worker) that references the same modules, runs background jobs, and is scaled and resource-limited independently.**
3. A separate Import microservice.

## Decision
Option 2. Both hosts live under `backend/src/Hosts/`, share module projects, and differ only in composition (Api registers endpoints; Worker registers job consumers). Same database, same outbox.

## Reasons
Gives the one scaling and fault-isolation benefit that is justified today (a malicious or huge ZIP cannot starve the API) without a distributed system.

## Advantages / Disadvantages
- (+) Independent scaling, memory limits and crash isolation for import work.
- (+) Natural stepping stone to extracting Imports.
- (−) Two deployables to operate; job queue technology must be chosen (open, see ADR-0006).

## Consequences
The upload endpoint only stores the file and enqueues; all parsing happens in the Worker.

## Future considerations
Run the Worker in a sandboxed container with a read-only filesystem and strict memory/CPU limits.
