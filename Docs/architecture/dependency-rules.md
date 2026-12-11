# Dependency Rules (backend)

> Status: PLANNED. These rules become executable in `backend/tests/Architecture` (not yet written).

## Allowed project references
```
SharedKernel                  → (nothing)
BuildingBlocks.Application    → SharedKernel
BuildingBlocks.Infrastructure → BuildingBlocks.Application, SharedKernel

<M>.Domain                    → SharedKernel
<M>.Contracts                 → (nothing, or SharedKernel for id/primitive types only)
<M>.Application               → <M>.Domain, <M>.Contracts, <Other>.Contracts, BuildingBlocks.Application
<M>.Infrastructure            → <M>.Application, <M>.Domain, <M>.Contracts, BuildingBlocks.Infrastructure

Hosts/Api, Hosts/Worker       → every module's Application, Infrastructure, Contracts; BuildingBlocks.*   (composition roots)
```

## Forbidden
- Domain → anything except SharedKernel (no EF Core, ASP.NET, serialization, logging packages).
- Application → Infrastructure, EF Core, ASP.NET, any storage/HTTP SDK.
- Any module → another module's Domain, Application or Infrastructure.
- Contracts → any module internals; **Contracts must not reference each other** (prevents cycles).
- Infrastructure of module A → Infrastructure of module B.
- Hosts' endpoint folders → another module's internals when serving a module (each endpoint folder uses only its own module's Application + Contracts).
- Any DbContext reading tables outside its own schema.

## Enforcement
1. Project references (compile time).
2. Architecture tests (`NetArchTest`/`ArchUnitNET`-style rules in `backend/tests/Architecture`) run in CI.
3. A schema-ownership test: each module's EF model contains only its schema.
4. Code review checklist in `docs/development` (when guidelines are written).

## Mobile rules
- `presentation` → `domain` only; `data` implements `domain` interfaces; `domain` imports nothing from the app.
- A feature never imports another feature; share via `shared/` or `core/`.
- Enforced by an ESLint import-boundary rule (to be configured; not yet).
