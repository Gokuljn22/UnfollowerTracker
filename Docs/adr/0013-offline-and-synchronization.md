# ADR-0013: Offline-first design — server system of record, cached read models, durable intent outbox

- **Date/time:** 2026-12-10 15:51 IST (prompt P-0007)
- **Status:** Proposed — direction, D-12 (owner's three slices) and D-02 (with conditions) approved; resumable upload + server-side parsing approved; **lease (D10) is a proposal only**. **Not Accepted:** D-04 remainder (Q-44), Q-45…Q-49 and SP-2 evidence outstanding; split acceptance proposed.
- **Detail document:** [offline-and-sync.md](../architecture/offline-and-sync.md)
- **Relates to:** ADR-0010 (mobile), ADR-0011 (idempotency tables), ADR-0009 (idempotency header, tokens). Affects SRS NF-RLB-06, F-IMP-05, assumption A-21, open questions Q-10, Q-21.

## Context
Owner baseline: evaluate and document local storage, sync lifecycle, data ownership, conflict resolution, idempotent operations, duplicate prevention, retry/recovery, interrupted uploads, restart recovery, sync status/error reporting; define which features work offline and how consistency is maintained.

Constraints discovered: premium gating must stay server-enforced (BR-16); the ZIP must not be retained on the server (privacy, Q-6/Q-10) yet failed imports must be retryable (F-IMM-03); on-device data is third-party personal data (BR-25, S-PRV).

## Decision (approach)
| # | Decision |
|---|---|
| D1 | **Server is the system of record**; device = encrypted cache of **server-derived, entitlement-filtered read models** + durable **outbox of intents** + upload sessions |
| D2 | Local store: SQLite with encryption (key in Keystore), excluded from backups, wiped on logout/deletion/revocation/long-offline |
| D3 | Sync: push outbox first, then pull by manifest/ETag; **atomic whole-pack replacement**; version-bound paging; server time not device time; row deltas only if measured necessary |
| D4 | Idempotency: client UUID per command as `Idempotency-Key`; server store (7 d); natural idempotency and unique constraints for imports and snapshots |
| D5 | Conflicts avoided by design (immutable server-made snapshots; tiny mutable set-like data); resolution rules per entity; deletion dominates |
| D6 | Retry: backoff with jitter, `Retry-After`, permanent rejection on non-retryable 4xx, *Needs attention* UI |
| D7 | **Resumable chunked upload** with server-held offset and SHA-256 verification; the picked file is copied into app-private storage and kept until a terminal state (retry window) — resolves Q-10 without server ZIP retention |
| D8 | Startup `RecoveryManager` (in-flight → pending, resume sessions, reconcile status, clean orphans) |
| D9 | Accurate sync status model and Sync-details screen; telemetry by error code only |
| D10 | **Entitlement lease** (signed, `ENTITLEMENT_LEASE_HOURS` 72) for offline premium views of already-synced data |

## Options considered
On-device parsing and computation (rejected for now: breaks server-side entitlement enforcement and central hostile-archive defence; duplicates parser) · CRDT/multi-master (rejected: overkill) · row-level delta from day one (deferred) · summaries-only offline (fallback if D2 rejected) · no offline premium (rejected: unfriendly; lease chosen).

## Trade-offs
Third-party data on device; outbox/ordering complexity; idempotency storage; whole-pack payload redundancy; bounded offline-premium window. See offline §14.

## Risks
OF-R1…R9 in offline §15. Highest: privacy of cached lists (OF-R1), Android background limits (OF-R2), outbox correctness (OF-R3), MVP schedule (OF-R7).

## Testing requirements
Offline §16 (OF-T1…T12): network fault matrix; upload cut/kill at every state; restart recovery fault injection; idempotent replay on server; two-device conflict simulation; sync atomicity; lease tamper and expiry; local data security and wipe; status UX; scale on reference device; device matrix; local schema migration.

## Consequences
SRS amendments SA-01…SA-06 needed (baseline §6). New cross-cutting `core/sync` in mobile; server idempotency and upload-session endpoints; privacy centre text must describe on-device storage.

## Owner approval needed
D-02 (on-device list storage), D-03 (lease), D-04 (server parsing + device-held file for retry), D-12 (phasing of implementation).

## Owner decisions 2026-12-10 (P-0008)
| Item | Decision |
|---|---|
| Phasing (D-12) | **Approved**, owner's definition — Slice 1: MVP-level foundations, secure local storage where necessary, upload retry/recovery, duplicate prevention, sync status, interrupted-operation handling. Slice 2: offline browsing of cached relationship lists, synchronisation recovery, conflict handling. Slice 3: advanced offline functionality and premium entitlement handling. Offline remains part of the architecture from the beginning but must not delay the MVP. Supported-offline vs online matrix: [offline-and-sync.md §2A](../architecture/offline-and-sync.md) |
| Local storage (D-02) | **Approved with conditions**: documented retention, logout, account deletion, device-loss; cached third-party usernames distinguished from never-retained data → [device-data-privacy.md](../security/device-data-privacy.md) |
| Entitlement lease (D-03) | **Accepted as a proposal, not final**; documented expiry, revocation, device binding, clock manipulation, server revalidation (offline §9); moved to Slice 3; backend authoritative whenever connected |
| Import processing (D-04) | Resumable uploads and server-side parsing approved as baseline; ZIP must not be retained indefinitely → [import-file-lifecycle.md](../architecture/import-file-lifecycle.md). Device-held retry copy (≤ 7 days): **awaiting confirmation (Q-44)** |
| Spikes | SP-2 plan: [SP-2-mobile.md](../spikes/SP-2-mobile.md) — approved, isolated, not executed |
**Proposed split acceptance:** decisions D1–D9 (Slices 1–2) may be accepted once SP-2, Q-44…Q-47 are resolved; D10 (lease) stays Proposed until Q-48.

## Owner decisions and spike status — P-0009 (2026-12-10)
Q-44: device copy of a failed import ≤ **48 h** (not 7 days). Q-45: server maximum **24 h**, five conditions ([import-file-lifecycle.md](../architecture/import-file-lifecycle.md)). Q-46: no username lists in Slice 1. Q-47: additional protection required for cached lists in Slice 2 (mechanism D-17, [evaluation](../security/app-lock-evaluation.md)). Q-48: **no offline premium in Slices 1–2**; the 72 h lease is a Slice 3 proposal needing security testing and separate final approval — **D10 stays Proposed**. Q-49: aggregate dashboard counts may be cached in Slice 1. SP-2: logic simulations pass (upload resume 458/458, single-flight refresh, outbox 2,000/2,000); device/library hypotheses **not executed** ([SP-2-results.md](../spikes/SP-2-results.md)).
