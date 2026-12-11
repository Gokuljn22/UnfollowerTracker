# ADR-0010: Mobile — feature-based architecture, consistent state, offline-aware data access

- **Date/time:** 2026-12-10 15:51 IST (prompt P-0007)
- **Status:** Proposed — direction approved by the owner (Principle 2). **Not Accepted:** D-10 open; needs SP-2 evidence.
- **Detail document:** [frontend-architecture.md](../architecture/frontend-architecture.md)
- **Refines:** [ADR-0008](0008-mobile-feature-architecture.md) (feature folders, three layers) — retained and extended.

## Context
Owner baseline: feature-based architecture, reusable components, consistent state management, separation of presentation and business logic, centralised API communication, secure authentication storage, consistent error/loading states, offline support, maintainable navigation and feature boundaries.

## Decision (approach)
| # | Decision |
|---|---|
| D1 | Feature folders, three layers (`presentation`/`domain`/`data`); `core/` and `shared/` are not features; boundaries enforced by lint rules in CI |
| D2 | Business logic only in `domain` use cases; **no set/comparison logic on the device** (server-derived read models) |
| D3 | State: server-derived data read from the **local encrypted store** through repositories + TanStack Query; intents in the sync outbox; ephemeral UI/session state in small Zustand slices (alternative: Redux Toolkit/RTK Query) |
| D4 | One API client (`core/api`): auth, single-flight refresh, idempotency keys, error normalisation to `AppError`, retry rules, OpenAPI-generated types |
| D5 | Tokens only in Keystore-backed secure storage; local DB encrypted; backup excluded |
| D6 | One shared set of loading/empty/error/offline/stale/upgrade components and a screen checklist |
| D7 | Design-system tokens and reusable components; virtualised, paged lists for 10⁵ rows |
| D8 | Typed navigation, per-feature navigators, single auth guard |

## Options considered
Redux Toolkit single paradigm vs TanStack Query + Zustand (chosen: latter, repository hides both) · computing categories on device vs server-derived (chosen: server-derived; see ADR-0013) · technical-type folders vs features (chosen: features).

## Trade-offs
Boilerplate per feature; two state libraries; every feature needs a repository over the local store; reliance on generated types. See frontend §2.

## Risks
FE-R1…R8 in frontend §3. Highest: store/cache/state drift (FE-R3), low-end device performance on large lists (FE-R4), native-module fragility (FE-R6).

## Testing requirements
Frontend §4 (FE-T1…T12): boundary lint tests; domain unit tests; repository tests; API-client suite (single-flight refresh, idempotency, error mapping); component tests for every state variant; navigation tests; OpenAPI contract test; E2E incl. offline scenarios; performance on reference device; security (token/backup/wipe); accessibility audit.

## Consequences
New features follow the template; shared UI is the only place for visual primitives; the offline mechanism ([ADR-0013](0013-offline-and-synchronization.md)) is a core capability, not a feature.

## Owner approval needed
D3 (state libraries), D5 (library/approach for Keystore and encrypted DB; see offline D-02).

## Owner decisions 2026-12-10 (P-0008)
Direction approved; offline data access is phased per the owner's three slices (ADR-0013). D-10 (state libraries and native-library choices) open and to be informed by spike SP-2 ([plan](../spikes/SP-2-mobile.md)). Acceptance conditions: [checklist §B](../architecture/architecture-acceptance-checklist.md).

## Spike SP-2 status — P-0009 (2026-12-10)
Partially executed (logic only). No device or library evidence for D3/D5; ADR stays Proposed. See [SP-2-results.md](../spikes/SP-2-results.md).
