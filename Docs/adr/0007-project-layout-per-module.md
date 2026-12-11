# ADR-0007: Four projects per module; controllers live in the host

- **Date/time:** 2026-12-10 14:35 IST
- **Status:** Proposed

## Context
The first scaffold had five projects per module (Domain, Application, Infrastructure, Api, Contracts), about 50 projects overall. That is heavy for the team size.

## Options considered
1. Five projects per module including a per-module Api project.
2. **Four projects per module (Domain, Application, Infrastructure, Contracts); HTTP endpoints for each module live in the Api host under a per-module folder.**
3. One project per module with folders only.

## Decision
Option 2. Compile-time boundaries are kept where they matter (Domain purity, Application not seeing Infrastructure, other modules seeing only Contracts). The presentation layer is thin, so it stays in the host.

## Reasons
Option 3 loses compile-time enforcement. Option 1 adds a project that contains only mapping code. Extraction cost of moving a controller folder is small.

## Advantages / Disadvantages
- (+) About 24 module projects + 3 building-block projects + 2 hosts.
- (−) Endpoint code for a module is not physically inside the module; the architecture tests must forbid host endpoint folders from referencing other modules' internals.

## Consequences
Dependency rules are in `docs/architecture/dependency-rules.md` and enforced by `backend/tests/Architecture`.

## Future considerations
If a module is extracted, its endpoint folder moves with it to the new host.
