# ADR-0008: Mobile — feature-based, three layers per feature

- **Date/time:** 2026-12-10 14:35 IST
- **Status:** Proposed
- **Update 2026-12-10 15:51 IST (P-0007):** Refined by [ADR-0010](0010-mobile-feature-architecture-state-offline.md) (state management, API client, offline-aware data access).

## Context
React Native + TypeScript, Android-first. The first scaffold had nine features with four layers each and 14 subfolders per feature, which is more ceremony than a client app needs.

## Options considered
1. Organize by technical type (screens/, components/, services/).
2. Full Clean Architecture per feature (presentation/application/domain/data).
3. **Feature folders with three layers: `presentation`, `domain`, `data`.** Use-case logic lives in `domain`.

## Decision
Option 3. Features: `auth`, `instagram-import`, `dashboard`, `relationships` (the category lists), `history` (snapshots and comparisons), `subscription`, `settings` (profile, privacy, data deletion).
- `presentation` (screens, components, hooks) depends on `domain`.
- `domain` (models, use cases, repository interfaces) depends on nothing in the app.
- `data` (API calls, DTOs, mappers, repository implementations) implements `domain` interfaces.
- Features do not import from each other; shared things go to `shared/` or `core/`.
- `core/` holds API client, secure storage, config, DI, logging, errors and global state; `app/` bootstraps; `navigation/` owns routing.

## Reasons
Keeps UI free of networking and business rules, keeps features independently ownable, and avoids an application layer that would only forward calls.

## Advantages / Disadvantages
- (+) Simple, testable, matches how the backend is split.
- (−) Without lint rules, features may start importing each other; an ESLint boundary rule is required.

## Consequences
Server is the source of truth for entitlements; the client only displays and never enforces plan limits.

## Future considerations
Offline caching of the last dashboard in `data/local` when needed.
