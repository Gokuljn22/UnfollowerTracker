# Instagram Unfollowers Tracker — Project Documentation

Start here. This documentation is meant to let a new developer or AI assistant understand the project without any chat history.

## What this project is
A commercial Android-first app (React Native + TypeScript) with an ASP.NET Core backend (C#, SQL Server, EF Core). Users upload Instagram's official "Download your information" ZIP; the system parses followers/following, stores snapshots, and shows relationship analytics (not following back, mutual, new/lost followers, history). No Instagram password, no scraping. Free tier plus planned premium subscription (Google Play Billing, server-verified).

## Current state (2026-12-10)
**Development has started with the Identity module only** ([development/identity-module.md](development/identity-module.md)); everything else is still design. See [development/status.md](development/status.md) for the detailed honest status and pending decisions.

## Map
| Folder | Contents |
|---|---|
| [product/](product/product-understanding-assessment.md) | **Product Understanding Assessment** (requirements, rules, journeys, edge cases, risks, open questions) |
| [requirements/](requirements/srs.md) | **[BRD](requirements/brd.md)**, **[SRD](requirements/srd.md)**, **SRS (draft v0.1)**, [traceability matrix](requirements/traceability-matrix.md), [business rules](requirements/business-rules-register.md), [assumptions](requirements/assumptions-register.md), [open questions](requirements/open-questions-register.md), [change history](requirements/change-history.md) |
| [architecture/architecture-baseline.md](architecture/architecture-baseline.md) | **Step 3 baseline and review** — five owner principles, conflicts, decisions D-01…D-16; designs: [backend](architecture/backend-architecture.md), [frontend](architecture/frontend-architecture.md), [system](architecture/system-architecture.md), [offline/sync](architecture/offline-and-sync.md), [database](database/database-architecture.md); ADR-0009…0013 |
| [architecture/decision-register.md](architecture/decision-register.md) | **Decision register** (owner decisions D-01…D-16) and **[acceptance checklist](architecture/architecture-acceptance-checklist.md)**; supporting: [module contracts](architecture/module-contracts.md), [cross-module consistency](architecture/cross-module-consistency.md), [import file lifecycle](architecture/import-file-lifecycle.md), [device data privacy](security/device-data-privacy.md) |
| [architecture/consolidated-decision-review.md](architecture/consolidated-decision-review.md) | **Consolidated decision review** (approved / conditional / proposed / rejected / open / spikes); [open decision reviews](architecture/open-decision-reviews.md); [app-lock evaluation](security/app-lock-evaluation.md) |
| [spikes/](spikes/README.md) | Isolated throw-away spikes: SP-1 executed ([results](spikes/SP-1-results.md)), SP-2 partial ([results](spikes/SP-2-results.md)), SP-3 blocked |
| [architecture/](architecture/overview.md) | overview, [bounded contexts](architecture/bounded-contexts.md), [dependency rules](architecture/dependency-rules.md), [folder structure](architecture/folder-structure.md), [architecture review](architecture/architecture-review.md) |
| [adr/](adr/README.md) | Architecture Decision Records (index + template) |
| [database/](database/overview.md) | database principles; ERD/schema pending |
| [api/](api/overview.md) | API conventions; endpoint catalogue pending |
| [security/](security/overview.md) | threat model and privacy approach |
| [development/ci-pipeline.md](development/ci-pipeline.md) | CI design and verification status |
| [development/phase-a-execution-readiness.md](development/phase-a-execution-readiness.md) | **Phase A pre-implementation package**; [release blockers](development/release-blockers.md); SQL scripts in `deploy/environments/dev/sql/` |
| [development/phase-a-implementation-plan.md](development/phase-a-implementation-plan.md) | **Phase A detailed plan** (awaiting approval) |
| [development/development-plan.md](development/development-plan.md) | **Development plan** (phases A–H, order, risks, decisions) |
| [development/](development/status.md) | status log, [testing strategy](development/testing-strategy.md) |
| [deployment/](deployment) | empty until hosting is decided |
| [prompt-history/](prompt-history/README.md) | every prompt given to Claude Code, with outcomes |

## Documentation rules (summary)
- Prompt history entry is created for **every** prompt; entries are never overwritten (revisions are new entries referencing the old).
- Decisions are recorded as ADRs *before* implementation; accepted ADRs are superseded, never silently edited.
- Docs describe what exists; planned items are labelled **PLANNED**.
- Never write secrets or real credentials into docs.
- Update affected docs in the same task as the change.

## Next step
Owner reviews the SRS draft (`requirements/`) and answers the blocking questions; the architecture ADRs remain Proposed until the requirements baseline is approved. Then, owner reviews and approves (or amends) the architecture ADRs; then implementation starts with solution skeleton + architecture tests.
