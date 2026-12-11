# ADR-0002: Six bounded contexts / modules

- **Date/time:** 2026-12-10 14:35 IST
- **Status:** Proposed
- **Update 2026-12-10 15:51 IST (P-0007):** Module list retained; dependency levels and the Imports→Relationships contract are defined in [ADR-0012](0012-modular-monolith-system-architecture.md).
- **Relates to:** supersedes the *initial 10-module scaffold* created for prompt P-0002. That scaffold was never an accepted ADR; it is recorded here and in the prompt history for traceability.

## Context
The first scaffold used ten modules (Identity, Users, InstagramImport, Followers, Following, Analytics, Snapshots, Billing, Notifications, Audit). A self-review (prompt P-0003) found that Followers, Following, Snapshots and Analytics all operate on the same data and the same invariants: a snapshot is a pair of lists, and every analytic category (mutual, not-following-back, new, lost) is a set operation over those lists. Separating them would force cross-module reads of very large data sets or heavy duplication, with no independent business rules to justify it. Users is a thin profile that belongs with Identity.

## Options considered
1. Keep ten modules.
2. Six modules: Identity, Imports, Relationships, Billing, Notifications, Audit.
3. Fewer (e.g. fold Notifications and Audit into others).

## Decision
Option 2.

| Module | Responsibility |
|---|---|
| Identity | accounts, credentials, sessions/tokens, profile, account deletion orchestration |
| Imports | upload intake, validation, safe ZIP/JSON parsing, import job lifecycle |
| Relationships | snapshots, follower/following sets, comparisons, derived categories, dashboard read models, ignore list |
| Billing | plans, subscriptions, entitlements, Google Play purchase verification |
| Notifications | preferences, email/push delivery, reminders |
| Audit | append-only security and activity log |

## Reasons
- Modules own data **and** invariants; a boundary that only splits one dataset is a bad boundary.
- Notifications and Audit have different retention, failure tolerance and (later) scaling profiles, and are naturally event-driven consumers, so they are cheap to keep separate.
- Fewer modules means fewer projects and less ceremony for a small team.

## Advantages / Disadvantages
- (+) Strong cohesion in Relationships; no cross-module reads of bulk data.
- (−) Relationships is the largest module and may need internal sub-structuring (Snapshots, Comparisons, IgnoredAccounts). Its internal folders are organized by aggregate for that reason.
- (−) The six "future services" requested earlier map imperfectly: *Analytics Service* would be an extraction of Relationships' read side.

## Consequences
Module list is fixed in `docs/architecture/bounded-contexts.md`. Adding a module requires a new ADR.

## Future considerations
If analytics grows into heavy independent reporting, split a read-only Insights module fed by Relationships events and read replicas.
