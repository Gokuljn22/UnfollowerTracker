# ADR-0009: Backend — Clean Architecture, SOLID, token security and API standards

- **Date/time:** 2026-12-10 15:51 IST (prompt P-0007)
- **Status:** Proposed — direction approved by the owner (Principle 1). **Not Accepted:** D-05 and D-10 and sign-in methods (Q-1) are unanswered.
- **Detail document:** [backend-architecture.md](../architecture/backend-architecture.md)
- **Relates to:** ADR-0005 (hosts), ADR-0007 (four projects per module) — unchanged; ADR-0006 (outbox) — placement decided in ADR-0012.

## Context
The owner mandated Clean Architecture with SOLID, independent business domains, domain logic independent of infrastructure, testable services, proper authN/Z, a secure JWT access/refresh lifecycle, centralised exception handling and validation, and consistent API standards. Sign-in methods (SRS Q-1) are still open; token mechanics are not.

## Decision (approach)
| # | Decision |
|---|---|
| D1 | Per-module layers Domain → Application → Infrastructure, plus Contracts; dependencies point inward; SOLID applied as in backend §1.2 and enforced by architecture tests |
| D2 | Use cases are handlers with a decorator pipeline (logging → authorization → validation → idempotency → transaction); **no mediator library** (licence/dependency risk, little benefit) |
| D3 | Expected failures are `Result<T>` with stable error codes; unexpected failures are exceptions mapped by **one** middleware to RFC 9457 problem details |
| D4 | Access token: JWT, 15 min, **asymmetric signature** with `kid`, claims `sub/sid/jti/iss/aud`, **no entitlement claim** |
| D5 | Refresh token: opaque, hashed at rest, **rotated on every use**, reuse detection revokes the family, plus a 60 s **replay tolerance** for lost responses (same device only); idle 30 d / absolute 90 d (to confirm) |
| D6 | Authorization: policy-based; `UserId` only from the token; scope enforced by repositories + EF global filters; defence in depth in the database (ADR-0011) |
| D7 | API standards: `/v1`, keyset pagination, `Idempotency-Key` on all state-changing endpoints, ETag on read models, problem-details error catalogue, OpenAPI-generated contract and client types, rate limiting, correlation ids |
| D8 | Password hashing behind `IPasswordHasher`; proposal Argon2id with tuned parameters (fallback PBKDF2 via Identity's hasher); sign-in methods behind `IAuthenticator` (Q-1 open) |

## Options considered (principal ones)
Mediator library vs in-house pipeline (chosen: in-house) · symmetric vs asymmetric JWT signing (chosen: asymmetric) · refresh as JWT vs opaque (chosen: opaque) · strict rotation vs rotation with replay tolerance (chosen: tolerance, because mobile networks lose responses) · offset vs keyset pagination (chosen: keyset) · exceptions vs Result for business failures (chosen: Result).

## Trade-offs
See backend §2. Principal: extra code for own pipeline; key-management duty with asymmetric keys; a 60 s window of replay tolerance; keyset pagination loses "jump to page N".

## Risks
See backend §3 (BE-R1…R8). Highest: authorization scope gaps (BE-R4), refresh races (BE-R1), parser DoS (BE-R5).

## Testing requirements
Backend §4 (BE-T1…T12): architecture tests; domain/property tests; handler tests; pipeline-order tests; **token lifecycle suite** (rotation, reuse, replay, revocation, alg confusion); **isolation suite for every endpoint**; error-contract and OpenAPI diff gates; rate-limit/lockout; security scans and pen-test; performance baselines; fault injection.

## Consequences
Everything in `backend/` follows these rules; deviations need a new ADR. Package selections (validation, logging, telemetry, hashing) are made at implementation under the "minimal dependencies, licence-checked" rule.

## Owner approval needed
D2 (no mediator library), D4/D5 numeric values and replay tolerance, D8 (hashing choice; breached-password lookup is a separate privacy decision, D-05 in the baseline).

## Owner decisions 2026-12-10 (P-0008)
Direction stays approved. The owner did not respond on D-05 (breached-password lookup) or D-10 (technology picks: own handler pipeline, Argon2id, asymmetric JWT, replay-tolerance values) — **open**. Acceptance conditions: [architecture-acceptance-checklist.md §B](../architecture/architecture-acceptance-checklist.md).

## Addendum — Phase A / P-0014 (2026-12-11)
Corrections found during implementation: (1) refresh replay tolerance cannot return "the same successor" when only hashes are stored — implemented as: within the replay window, same device id, issue a new successor and revoke the orphaned one (needs a stable `deviceId`); (2) Application uses a service per area instead of handler + decorator pipeline for now (D2 deferred); (3) `Idempotency-Key` applies to Identity state-changing endpoints except token-bearing ones ([ADR-0014](0014-idempotency-key-design.md)); (4) session model and revocation: [ADR-0015](0015-session-model-and-revocation.md). Owner confirmed T7 (OpenAPI-generated client types) independently of the other open D-10 items.
