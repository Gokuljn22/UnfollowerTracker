# Architecture Review (self-review)

Date: 2026-12-10 · Reviewer: Claude acting as technical architect · Scope: proposed architecture and scaffold. **This is a design review, not a code review; nothing is implemented.**

## Corrections made as a result of this review
| Finding in initial scaffold (P-0002) | Correction |
|---|---|
| 10 modules; Followers/Following/Snapshots/Analytics split one dataset | Merged into **Relationships**; Users merged into Identity (ADR-0002) |
| ~50 module projects, five per module | Four per module; endpoints in host (ADR-0007) |
| ~550 folders, many empty artifact buckets (`Specifications`, `Enums` …) in every module | Aggregate-named domain folders, ~225 folders total |
| Gateway/messaging/Kubernetes folders with no purpose | Removed (ADR-0006) |
| No isolated place for heavy parsing | Worker host (ADR-0005) |
| Mobile: 9 features × 4 layers × 14 subfolders | 7 features × 3 layers (ADR-0008) |

## Remaining weaknesses and risks
| # | Area | Risk | Mitigation / status |
|---|---|---|---|
| 1 | **Database scale** | Row-per-entry snapshots could reach billions of rows | ADR-0004: blob-per-snapshot proposed; **requires a measured spike before acceptance** |
| 2 | **Cross-module bulk data** | Imports → Relationships hand-off of large lists | Pull via PublicApi + small event; staging cleanup must be reliable |
| 3 | **Eventual consistency** | After import, dashboard may briefly lag | Import status reflects "Completed" only after snapshot exists |
| 4 | **Single database** | Noisy neighbour; one failure domain | Acceptable now; schema-per-module eases split; read replicas later |
| 5 | **Security: hostile archives** | Zip bombs, zip-slip, huge/deep JSON, malformed UTF-8 | Streaming parse in Worker with size/ratio/entry/depth limits, never extract to disk; resource-limited container (see security doc) |
| 6 | **Security: user isolation** | A missing `UserId` filter leaks data between users | Central enforcement (global query filter / repository base) + integration tests that try cross-user access |
| 7 | **Privacy** | Stored usernames of third parties; deletion must be complete | Deletion by event across modules; retention limits; no raw file retained |
| 8 | **Boundary erosion** | Modules in one repo tend to reach into each other | Architecture tests in CI from the first commit |
| 9 | **Extraction challenges** | Sync `PublicApi` calls become network calls; transactions become sagas; shared outbox table must be split | Keep sync calls few and coarse; design handlers idempotent now |
| 10 | **Endpoints outside module** | Endpoint folders could import other modules | Architecture test (dependency-rules.md) |
| 11 | **Undecided infrastructure** | Job queue technology, blob format, auth (JWT lifetime/rotation, social login) | Each needs an ADR before implementation |
| 12 | **Over-engineering watch** | Abstractions (`ICache`, `IEventBus`, `IBackgroundJobs`) with one implementation | Justified only by planned swap; revisit if the swap never materializes |
| 13 | **Billing correctness** | Play Billing needs server-side verification and notifications; entitlement drift | Verify with Google API, process RTDN, entitlements derived from verified state only |

## Verdict
The structure is appropriate in size for a team starting a commercial product and keeps the extraction path open. It is **not yet validated by measurement**; ADR-0004 and the job-queue choice must be resolved before the Relationships and Imports modules are built.
