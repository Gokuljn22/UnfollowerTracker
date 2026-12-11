# Testing Strategy

> Status: PLANNED. Test folders exist (empty); no tests written.

| Level | Location | Purpose |
|---|---|---|
| Architecture | `backend/tests/Architecture` | Enforce dependency rules and schema ownership ([rules](../architecture/dependency-rules.md)). Runs first in CI. |
| Unit | `backend/tests/Modules/<M>/UnitTests` | Domain rules and application handlers with fakes. No database. Most tests live here. |
| Integration | `backend/tests/Modules/<M>/IntegrationTests` | EF Core + real SQL Server (container), repositories, migrations, outbox. |
| API integration | `backend/tests/Api.IntegrationTests` | Full pipeline: auth, validation, error format, **cross-user isolation**. |
| Parser corpus | `Imports` unit/integration tests | Real (anonymized) Instagram export samples, plus hostile archives (zip bomb, zip-slip, malformed JSON). Highest-value tests in the project. |
| Mobile unit | `mobile/tests/unit` | Domain use cases and mappers; component logic. |
| Mobile integration | `mobile/tests/integration` | Feature flows against a mocked API. |
| End-to-end | `e2e/` | Critical journeys on a real build (register → import → dashboard). Tooling undecided. |

Principles: test behaviour not implementation; the parser and diff engine require property-style and edge-case tests (empty lists, duplicates, renamed users, multi-file followers, localized exports); every bug fix adds a regression test.

## Step 3 additions (P-0007, proposed)
Mandatory suites per architecture principle are defined in the design documents and rolled up in [architecture-baseline.md §11](../architecture/architecture-baseline.md): architecture/no-cycle tests (SA-T1/T2, FE-T1, DB-T1); token-lifecycle and cross-user isolation suites (BE-T5/T6, DB-T4); execution-plan tests and the SP-1 performance gate (DB-T5/T6); idempotency, fault-injection and network-fault matrices for upload and sync (OF-T1…T7); restore drills and deletion/ledger tests (DB-T10/T11). CI order: architecture → unit → integration (real SQL Server) → contract → security → nightly resilience/performance → release gates. Infrastructure needed before coding: SQL Server container in CI, programmable network-fault proxy, device farm/emulator matrix (finding AR-11).
