# Offline and Synchronization Architecture (Baseline Principle 5)

- **Status:** PROPOSED DESIGN — owner-approved *direction* ("offline from the beginning"); details await review. **Nothing is implemented.**
- **Date:** 2026-12-10 (IST) · Prompt P-0007 · ADR: [ADR-0013](../adr/0013-offline-and-synchronization.md)
- **Update 2026-12-10 (P-0008):** the owner approved offline-from-the-beginning with **three implementation slices** (§2A, replacing the earlier plan), approved the encrypted backup-excluded local store with conditions ([device-data-privacy.md](../security/device-data-privacy.md)), accepted the entitlement lease **as a proposal only** (§9, now Slice 3), and approved resumable uploads with server-side parsing ([import-file-lifecycle.md](import-file-lifecycle.md)). See [decision-register.md](decision-register.md).
- This principle touches privacy, entitlements and server-side processing, so it creates four decisions the owner must approve (conflicts C-02, C-03, C-04, C-09 in [architecture-baseline.md](architecture-baseline.md)). They are listed in §13.
- Android platform behaviours (background limits, storage access) are stated from general knowledge and are marked **(verify)**.

## 1. Governing idea
> **The server is the system of record. The device holds a *cache of server-derived read models* plus a *durable outbox of user intents*. Everything the user can do offline is either reading the cache or recording an intent that the server will apply exactly once.**

This keeps conflicts rare by construction: the big data (snapshots) is created only by the server and is immutable; the user-authored data is tiny (ignore list, labels, preferences, import and deletion intents).

Why the server computes the derived lists (not the device):
1. **Entitlement enforcement (BR-16/F-PLN-05):** if the device held raw snapshots and computed everything locally, premium comparisons could not be withheld. The device only ever receives what the user is entitled to.
2. **Single implementation of the set logic** (NF-ACY-01): no C#/TypeScript divergence.
3. **Smaller device footprint and sync payloads** than shipping every snapshot.

## 2. Feature matrix — offline vs online (end state; availability per slice is in §2A)

| Capability | Offline | Notes |
|---|---|---|
| Open app, see dashboard from last sync, with "as of" date and "offline/stale" marker | **Works** | SRS F-DSH-07/09 |
| Browse/search/sort the three category lists and the default comparison lists | **Works** (data cached) | Search runs locally on the cached list |
| History timeline and any comparison **already synced** | **Works** | Un-synced comparisons: "needs connection" |
| Import list and last-known statuses | **Works** | Marked "last updated …" |
| Guide, privacy centre, help | **Works** | Bundled text; remote updates when online |
| Open an account's profile | Works if the Instagram app is installed; browser needs network | Outside our control |
| Pick/copy an export file and **queue its upload** | **Works (queued)** | Upload begins when connectivity returns |
| Cancel/retry an import; ignore/un-ignore; edit tracked-account label; notification preferences | **Works (queued intent)** | Applied exactly once later (§6) |
| Delete a snapshot / all imported data | **Works (queued)**; local copy is removed **immediately**; server deletion on reconnect | Pending-deletion marker visible |
| Premium features already synced under a valid entitlement lease | **Works until lease expiry** (§9) | Then Free-level rendering |
| Register, first login, password recovery | Needs network | |
| Import **processing**, snapshot creation, anomaly confirmation | Needs network | Server-side by design (§12, C-04) |
| Fetching new data/comparisons not yet cached | Needs network | |
| Purchase, restore purchases, manage subscription | Needs network | Store + server verification |
| Account deletion | Needs network and fresh sign-in | SRS F-DEL-02 (re-authentication) |
| Refresh-token renewal after absolute expiry | Needs network | User is asked to sign in again; cached data stays locked until then (§10) |

## 2A. What is supported when — the owner's three slices

The matrix in §2 is the **end state**. The table below says in which slice each capability becomes available and what **always** needs a connection. "—" = not available offline in that slice (requires internet).

| Capability | Slice 1 — MVP foundations | Slice 2 — cached browsing + recovery | Slice 3 — advanced + premium |
|---|---|---|---|
| Open app, see guide, privacy centre, help (bundled text) | Works offline | Works | Works |
| Pick the export file and **queue the upload** (file copied to app-private storage; starts when online) | **Works offline** | Works | Works |
| Resume interrupted upload (network loss, app kill, restart) | **Works** (needs connection to continue; state survives) | Works | Works |
| Cancel / retry an import (intent queued if offline) | **Works** | Works | Works |
| Duplicate prevention (client request id, idempotency, hash checks) | **Works** | Works | Works |
| Sync status, queued-items list, error reporting | **Works** | Works | Works |
| Last-known **import status list** (statuses only) | Works (small encrypted store) | Works | Works |
| **Aggregate dashboard counts** (followers, following, mutual, not-following-back, you-don't-follow-back — and new/no-longer-present counts only if the plan allows) with "as of" date | **Works from cache (owner decision Q-49) — counts only, never usernames** | Works | Works |
| History summaries (timeline of counts) | — (online) | **Works from cache** | Works |
| Browse/search/sort cached lists: not following back, you don't follow back, mutual (Free-entitled data) | — (online) | **Works from cache** | Works |
| Default comparison lists (new / no longer present / following changes) | — (online) | Works from cache **if the plan allows them** (Q-26) | Works |
| Ignore list, label, preference edits made offline (queued, conflict rules §7) | — (online) | **Works (queued)** | Works |
| Delete snapshot / all imported data while offline (local hide + queued) | — (online; deletion needs a connection) | **Works (queued, undo window)** | Works |
| Synchronisation recovery (resume pack download, version change restart, rebuild corrupted cache) | n/a (no packs) | **Works** | Works |
| On-demand comparison caching, background/scheduled sync, push-triggered sync, row deltas if measured | — | — | **Works** |
| **Premium** cached views offline under the entitlement lease | — **Premium data is never cached** | — **Premium data is never cached** | **Works until lease expiry (proposal)** |

**Always requires a connection (every slice):** register, first login, password recovery, token renewal after absolute expiry, import **processing** and snapshot creation, anomaly confirmation, fetching data not yet cached, purchases/restore/manage subscription, account deletion (with fresh sign-in), entitlement refresh, anything that sends or receives from the server.

**Owner confirmations (P-0009):** Slice 1 stores **no follower/following username lists** on the device (Q-46 confirmed) but **may cache aggregate dashboard counts** (Q-49 approved; cleared on logout and account deletion); Slice 2 caches relationship lists behind **additional protection** ([app-lock-evaluation.md](../security/app-lock-evaluation.md), Q-47 approved, mechanism D-17 pending); there is **no offline premium in Slices 1–2** (Q-48).

**Why the slices are consistent:** Slice 1 stores no username lists on the device, so the privacy conditions for cached third-party usernames only start to apply in Slice 2; premium data is excluded from caching until Slice 3 delivers the lease, so no offline-premium risk exists earlier. The architecture (ports, outbox, idempotency, upload sessions, pack format) is designed once now; slices only switch capabilities on.

## 3. Data ownership

| Data | Authoritative owner | Device holds | Device may write? |
|---|---|---|---|
| Account, credentials, sessions | Server | Tokens (secure storage) | No |
| Snapshots, memberships, comparisons | Server | Cached read-model copies | **No** (read-only) |
| Tracked accounts (label) | Server | Cache + queued edits | Via intent |
| Ignore list | Server | Cache + queued edits | Via intent |
| Imports (status, outcome) | Server | Cache of status; **local file and upload session** | Intent + local transfer state |
| Entitlements/subscription | Server/store | Signed lease | No |
| Notification preferences | Server | Cache + queued edits | Via intent |
| UI-only preferences (theme, last tab) | Device | Yes | Device-only, not synced |
| Sync cursors, outbox, upload sessions | Device | Yes | Device-only |

## 4. Local storage

| Item | Proposal | Reason |
|---|---|---|
| Local database | **SQLite with transparent encryption (SQLCipher-class)** behind a `LocalStore` port; key generated on first run and held in the Android Keystore | Lists up to 10⁵+ rows need indexed storage; contains third-party usernames (high sensitivity) |
| Tokens | Keystore-backed secure storage only; never in the local DB | Separation; wipeable independently |
| Backup | **Excluded from Android auto-backup and device-to-device transfer** for DB, files and tokens (verify configuration) | Prevent personal data leaving via cloud backup |
| Upload file copy | Copied into the app-private directory when the user picks it (not read lazily from a content URI that may vanish — EC-22); deleted at terminal success; kept for at most `LOCAL_FILE_RETAIN_HOURS` (**48 h, owner decision Q-44**) after a failure to enable retry, with the deletion time shown and an early-delete action; user must select the file again after expiry | Makes retry possible **without server retention of the ZIP** (resolves RV-01 / Q-10) |
| Wipe | On logout, account deletion, refresh-family revocation, "delete all data", and after `LEASE_HARD_EXPIRY_DAYS` offline (proposal 30) | Privacy; stolen/lost device risk |
| Size budget | Lists above `OFFLINE_LIST_MAX_ENTRIES` (proposal 250,000) are not cached; the UI falls back to online paging with an explanation | Bounds storage and download (a 10⁶-entry list ≈ 15 MB each) |

Local model (conceptual, not DDL): `sync_state`, `read_pack` (name, tracked account, version/ETag, fetched at), `list_item` (pack, username, optional date), `import_mirror`, `outbox` (command id, type, aggregate id, payload, state, attempts, next attempt, last error code), `upload_session` (import id, local path, size, sha-256, acknowledged offset, state), `entitlement_lease`.

## 5. Synchronization lifecycle

```mermaid
sequenceDiagram
  participant UI
  participant S as Sync engine (device)
  participant DB as Local encrypted DB
  participant API as Server
  Note over S: Triggers: app foreground, network regained, outbox item enqueued, pull-to-refresh, push (if Q-8), periodic background (best effort)
  S->>S: single-flight guard (one sync at a time)
  S->>API: ensure valid access token (single-flight refresh)
  loop outbox in order per aggregate
    S->>DB: pick next Pending, mark InFlight
    S->>API: send command with Idempotency-Key
    API-->>S: 2xx result / 4xx rejected / 5xx
    S->>DB: Acked or Rejected(permanent) or back to Pending(backoff)
  end
  S->>API: GET manifest (versions per tracked account, import status, lease)
  loop each changed read pack
    S->>API: GET pack pages (If-None-Match, cursor bound to version)
    S->>DB: stage pages
  end
  S->>DB: swap staged packs in ONE local transaction; purge packs no longer entitled
  S->>UI: publish SyncStatus + data-changed events
```
Rules:
- **Order of operations:** push intents first, then pull, so the user's own pending changes are reflected in the pulled state and are never overwritten by a stale pull.
- **Atomic apply:** a pack is replaced as a whole in one local transaction, so the UI never shows half-synced lists; a failed pull leaves the previous pack intact.
- **Version-consistent paging:** cursors are bound to the pack version; if the server version changes mid-download, the client restarts that pack (bounded retries).
- **First release strategy:** whole-pack replacement with ETag (`304` when unchanged). Row-level deltas are a later optimisation, adopted only if payload measurements justify it.
- **Time:** ordering and staleness use **server time from responses**, never the device clock (EC-25).

### Pack contents (server-derived, entitlement-filtered)
Dashboard summary · for each tracked account: Not-Following-Back, You-Don't-Follow-Back, Mutual lists (latest snapshot) · default comparison lists (new, no longer present, newly followed, no longer followed, mutual change) when allowed · history timeline summaries · import list · plan and lease. Arbitrary snapshot-pair comparisons are fetched on demand and cached if viewed.

## 6. Idempotent operations and duplicate prevention
| Mechanism | Detail |
|---|---|
| Client command id | Every intent gets a UUID at creation (offline-safe) used as `Idempotency-Key` |
| Server idempotency store | `(UserId, Key)` unique; same key + same request hash → stored response replayed; same key + different hash → 422; retained 7 d ≥ `OUTBOX_MAX_AGE_DAYS` (7) |
| Natural idempotency | Add-ignore of an existing entry = success; remove of an absent entry = success; delete of an already-deleted snapshot = success; cancel of a terminal import = success with `already_terminal` |
| Import creation | `UNIQUE (UserId, ClientRequestId)` — the same queued import sent twice yields one import |
| Identical content | `UNIQUE (TrackedAccountId, ContentHash)` — re-uploading the same export creates no second snapshot (SRS F-SNP-06) |
| Chunk upload | Chunk accepted only at the server's current offset; an already-received chunk with identical content is acknowledged without effect |
| Age limit | An outbox item older than `OUTBOX_MAX_AGE_DAYS` is not sent; the user is told and may re-create it |

## 7. Conflict resolution
Principle: **avoid conflicts by design; resolve the rest deterministically on the server; never silently lose a user's intent.**

| Entity / action | Possible conflict | Resolution |
|---|---|---|
| Snapshots, memberships | None (server-only writer, immutable) | — |
| Ignore list | Same account added/removed from two devices | Set semantics; per-element **last arrival at the server wins**; operations are idempotent; result converges |
| Tracked-account label, notification prefs | Concurrent edits from two devices | Last arrival wins (low-value data); next sync shows the winner; no user prompt |
| Delete snapshot / all data | Another action targets the deleted data | **Deletion dominates.** Dependent queued intents fail with `target_gone` and are reported once |
| Import cancel/retry vs completion | Completed before cancel arrives | Server state wins; result `already_terminal`; the UI shows the true outcome |
| Entitlement vs queued premium action | Lapsed while offline | Server rejects with `entitlement_required`; item moves to *Needs attention*; data not lost |
| Out-of-date base | Client acted on a list that has since changed | Intents reference accounts by username (stable), not by list position; server evaluates against current state |
Ordering: intents for the same tracked account are applied in creation order; different aggregates in parallel. Client timestamps are **not** used for ordering decisions (device clocks are unreliable).

## 8. Retry, recovery and error reporting

### 8.1 Retry policy
| Outcome | Behaviour |
|---|---|
| Network error, timeout, 5xx, 429 | Keep `Pending`; exponential backoff with jitter (2 s base, ×2, cap 5 min); honour `Retry-After`; also retry immediately on network-regained |
| 401 | One refresh attempt (single-flight), then retry once; on refresh failure → state **Auth required** (data stays, intents keep waiting) |
| 4xx other than 408/429 | **Rejected** (permanent); recorded with error code; surfaced to the user; not retried |
| 409 | Resolved by the rules in §7 or surfaced as *Needs attention* |
| Repeated failure | After `OUTBOX_MAX_ATTEMPTS` (proposal 10) over the window → *Needs attention* (still retryable manually) |

### 8.2 Interrupted upload
```mermaid
stateDiagram-v2
  [*] --> LocalCopy: user picks file; copy to private storage
  LocalCopy --> Created: create import (ClientRequestId)
  Created --> Uploading: send chunks at server offset
  Uploading --> Paused: network lost / app killed / auth required
  Paused --> Uploading: on resume ask server for received offset
  Uploading --> Completing: all bytes sent; send complete with SHA-256
  Completing --> ServerProcessing: server verifies hash
  Completing --> Uploading: hash mismatch -> restart from verified offset
  ServerProcessing --> Done: terminal state mirrored locally
  Done --> [*]: delete local copy (success) / keep for retry window (failure)
```
Protocol outline (conceptual, to be specified in the API catalogue): create import → server returns `importId`, `chunkBytes`, current offset 0; `PUT` chunk with `Content-Range`; any interruption → ask the server for `receivedBytes` and continue; `complete` carries the SHA-256 (mismatch ⇒ resume from the last verified point, not a silent failure); processing then continues server-side whether or not the app is open (SRS F-IMP-13).

### 8.3 Application restart and crash recovery
On every start (and on foreground) a `RecoveryManager` runs before sync: (1) open the encrypted DB (if the key is lost, e.g. after reinstall, the cache is simply rebuilt); (2) any `InFlight` outbox item → `Pending` (outcome unknown; safe because replay is idempotent); (3) every `upload_session` not terminal → query server offset and resume; (4) reconcile import statuses by GET; (5) delete local files without a session or past retention; (6) verify tokens/lease and set `SyncStatus`. A process kill at any point therefore loses at most the in-flight network call, never an intent.

### 8.4 Background execution **(verify)**
Android restricts background work. Plan: a native-backed scheduler (WorkManager-class) runs sync/upload continuation with network constraints, with a foreground data-transfer notification for large uploads where the platform requires it; **correctness never depends on background execution** — everything resumes on next foreground via §8.3. Library choice for React Native is a decision at implementation (D-10).

### 8.5 Sync status and error reporting
User-visible, always accurate:
| Global state | Meaning | UI |
|---|---|---|
| Synced | Cache current; "as of / synced at" shown | Subtle indicator |
| Syncing | Work in progress with progress where known | Indicator |
| Pending changes (n) | Intents queued | Count, tap for list |
| Offline | No connectivity | Banner; data readable |
| Needs attention (n) | Rejected/expired/conflicted items | Prominent, with reason and action (retry / discard / sign in) |
| Auth required | Re-login needed | Prompt; data locked |
| Lease expired | Premium views locked until online | Explanation |
Per-item badges on imports and queued actions; a *Sync details* screen lists outbox items with state, attempt count, last error (human text + code) and **Retry / Discard**. Telemetry records counts by error code only (no list data, S-LOG-01).

## 9. Offline entitlement lease — **proposal only, not a final decision** (Slice 3; open question Q-48)

**Owner decision Q-48 (P-0009):** *no offline premium functionality in Slice 1 or Slice 2.* A signed entitlement lease of **up to 72 hours** remains a **Slice 3 proposal**; it requires **security testing and a separate final owner approval before implementation**. The backend remains authoritative whenever connectivity is available. The owner earlier accepted the lease as a *proposal*. This section documents the behaviour the owner asked for so the proposal can be judged. **Premium data is not cached before Slice 3, so none of this is built earlier.** The server remains the authority whenever a connection exists.

### 9.1 What it is
A short-lived, server-signed statement of what a *specific user on a specific device* may do offline: `{leaseId, userId, sessionId, deviceId, capabilities, limits, issuedAt, expiresAt, serverTime, keyId}` signed with an asymmetric key (public key shipped/pinned; rotation by `keyId`).

### 9.2 Behaviour
| Topic | Design |
|---|---|
| **Issuance** | Returned by the sync manifest call after the server evaluates the user's entitlements *now*; never issued for a lapsed, refunded or revoked subscription; one active lease per device |
| **Expiry** | `expiresAt` = issue time + `LEASE_TTL_HOURS` (proposal 72). At expiry the app renders Free-level views; premium data stays encrypted on the device but hidden; it is purged after `LEASE_HARD_EXPIRY_DAYS` (proposal 30) without server contact |
| **Renewal** | Each successful sync obtains a fresh lease; renewal is attempted when less than 50 % of the TTL remains |
| **Revocation — online** | Immediate: the server stops issuing/renewing; any mutating call or download is re-checked against current entitlements; the manifest returns `lease: revoked` and the client discards the lease and hides premium data at once |
| **Revocation — offline** | **Cannot be forced** on an unreachable device. Maximum exposure = the remaining TTL (≤ 72 h by proposal); this is the explicit trade-off of the design. Mitigation options if unacceptable: shorter TTL, or no offline premium (Q-48) |
| **Device binding** | The lease carries `deviceId` and `sessionId`; validation fails if either differs from the device's own values or the session is revoked. Stronger option (not proposed unless required): bind to a hardware-backed Keystore key with proof of possession |
| **Clock manipulation** | The device clock is untrusted. The client stores the highest `serverTime` ever seen plus a monotonic elapsed counter; the lease is valid only if `issuedAt ≤ now ≤ expiresAt` **and** `now ≥ lastSeenServerTime − tolerance` **and** monotonic elapsed since the last server contact does not exceed the TTL. Setting the clock back cannot extend validity; setting it forward only shortens it. A reboot resets monotonic time, so after a reboot the app conservatively requires server contact if wall-clock and last server time disagree |
| **Server-side revalidation** | Every authenticated server call re-evaluates entitlement (cached ≤ 60 s). The lease never overrides the server: new data, comparisons, exports and any mutation depend on live entitlement. On reconnect the first sync reconciles lease state before anything else |
| **Tampering** | Signature verified on every use; modified lease or unknown `keyId` → treated as no lease (Free-level) |
| **Rooted/compromised devices** | Out of scope: a determined local attacker can read data the user already owns; accepted residual risk (no secrets or other users' data are exposed) |
| **Account events** | Logout, session revocation, account deletion, device removal → lease deleted with the cache |
| **Failure modes** | Signature key rotation overlap; clock skew on first run; time zone/DST irrelevance (UTC only); lease issued then user refunds → bounded by TTL |

### 9.3 What the lease does and does not do
It controls **display of premium data already present** on the device. It does not protect secrecy of premium data once downloaded (the user is entitled to it when it was downloaded), and it does not grant any *new* data.

### 9.4 Open points for the owner
Is any offline premium acceptable, and for how long (TTL)? Is device binding by id sufficient? Are refunds/chargebacks tolerable with a ≤ TTL window? (Q-48.) The earlier assumption A-21 ("no premium offline") stays in force until the owner decides.

### 9.5 Tests (Slice 3)
Expiry boundary; renewal at 50 %; revoke-while-online; revoke-while-offline (exposure ≤ TTL); wrong device/session; tampered or foreign-key signature; clock set back/forward/after reboot; first-run skew; downgrade to Free-level rendering without data loss; premium data purge at hard expiry; server rejects mutating calls regardless of lease.

## 10. Local-security and retention interplay
- Local data is the user's third-party personal data; protections in §4 are mandatory (SRS S-PRV, BR-25 minimisation, S-LOG-01).
- Logout and deletion wipe the cache; **"delete all data" hides local data instantly** (offline too) and queues the server deletion.
- After refresh-family revocation, the next contact wipes the cache. After `LEASE_HARD_EXPIRY_DAYS` without contact, the cache is wiped on next start (bounds exposure of a lost device).
- If privacy review rejects on-device storage of lists (D-02), the fallback is **offline = status/history summaries + queued uploads only**, with lists online-only. The architecture isolates this behind `LocalStore` and pack selection, so it is a configuration-level downgrade, not a redesign.

## 11. Failure scenarios
| # | Scenario | Expected behaviour |
|---|---|---|
| 1 | Network drops at 50 % of upload | Pause; resume from the server offset on reconnection (AC-IMP-08) |
| 2 | App killed during upload | Recovery §8.3; upload continues from the offset |
| 3 | Response to "create import" lost | Client retries same `ClientRequestId`; one import |
| 4 | Server received final chunk but client crashed before ack | `complete` replays safely; hash verified once |
| 5 | Token expires mid-sync | Single-flight refresh; if impossible, *Auth required*; nothing lost |
| 6 | Refresh response lost | Replay-tolerance returns the same successor (backend §1.4) |
| 7 | Two devices edit ignore list offline | Converges; last arrival wins per element |
| 8 | User deletes data offline, then logs in on another device | Server deletion applies on reconnect; other device's pack disappears at next sync |
| 9 | Device storage full | Download aborts cleanly, previous packs intact, *Needs attention* with explanation |
| 10 | Local DB corrupted / key lost | Drop cache and rebuild from server; queued intents lost only if the outbox itself was corrupted — the outbox is a separate small store with write-ahead guarantees; if unrecoverable the user is told |
| 11 | Server version changes mid-download | Restart that pack (bounded) |
| 12 | Clock set wrong | Server time governs; lease check uses last-seen server time |
| 13 | Queued intent older than 7 days | Not sent; user informed |
| 14 | Premium lapses while intents queued | Rejected `entitlement_required` → *Needs attention* |

## 12. Alternatives considered
| Alternative | Why not (now) |
|---|---|
| **On-device parsing and computation** (fully offline import) | Defeats server-side entitlement enforcement and the central hostile-archive defence (S-UPL-04); duplicates the parser in TypeScript; weak corpus-driven fixes (NF-MNT-01). Re-evaluate only if Q-3 changes the privacy model (D-04) |
| **General multi-master sync / CRDT framework** | The only mutable shared data is tiny and set-like; a framework adds cost and risk for no gain |
| **Row-level delta sync from day one** | Premature; whole-pack ETag replacement is simple and measurable; add deltas when payload measurements justify |
| **Offline-capable premium without lease** | Cannot revoke; unacceptable for BR-22 |
| **Store only summaries offline** | Fallback if D-02 is rejected |

## 13. Decisions status and phasing

Owner decisions (P-0008): **D-12 approved** with the owner's three-slice plan (§2A); **D-02 approved with conditions** ([device-data-privacy.md](../security/device-data-privacy.md)); **D-03 lease accepted as proposal only** (§9, Slice 3); **D-04 approved in part** (resumable upload + server-side parsing approved; device-held retry copy **decided in P-0009: ≤ 48 h, Q-44**). See [decision-register.md](decision-register.md).

**Slice content (owner definition):** Slice 1 — MVP-level offline foundations, secure local storage where necessary, upload retry and recovery, duplicate prevention, sync status, interrupted-operation handling. Slice 2 — offline browsing of cached relationship lists, synchronization recovery, conflict handling. Slice 3 — advanced offline functionality and premium entitlement handling. Offline stays in the architecture from the beginning; the slices only decide when each capability is built, so the MVP is not delayed by the full offline experience.

## 14. Trade-offs
| Decision | Gain | Cost |
|---|---|---|
| Server-derived read models cached on device | Entitlement enforcement; one implementation; simple conflicts | No arbitrary offline computation; payload per sync; storage per device |
| Outbox of intents | Offline writes without conflicts; survives restarts | Complexity: ordering, backoff, UX for rejected items |
| Idempotency everywhere | Safe retries and duplicates | Server storage + TTL purge; discipline on every endpoint |
| Whole-pack replacement | Simple, atomic, testable | Redundant bytes for large lists with small changes |
| Local encrypted DB | Offline reads/search; instant UI | Third-party data on device; key/lifecycle complexity; wipe duties |
| Device-held file for retry | No server ZIP retention | File containing a full export may sit on device up to **48 h** after a failure; mitigated by messaging, visible deletion time, early delete, encryption, wipe triggers, immediate deletion for file-caused failures |
| Entitlement lease | Honest offline premium | Bounded window of offline premium access; clock-tamper residual risk |

## 15. Risks
| ID | Risk | L | I | Mitigation |
|---|---|---|---|---|
| OF-R1 | Third-party personal data cached on device conflicts with privacy goals | Medium | High | D-02 approval; encryption + exclusions + wipe; privacy-centre text; fallback in §10 |
| OF-R2 | Android background restrictions break "background upload/sync" expectations | High | Medium | Correctness independent of background; foreground-service use where required; user-visible state |
| OF-R3 | Outbox bugs lose or duplicate intents | Medium | High | Idempotency + property/fault-injection tests; outbox in its own small store with durability tests |
| OF-R4 | Large accounts exceed device storage/time | Medium | Medium | `OFFLINE_LIST_MAX_ENTRIES`; paging; progress UI |
| OF-R5 | Lease abuse by clock manipulation | Medium | Low | Last-seen-server-time check; server authority for new data |
| OF-R6 | Local DB key loss after OS events (e.g. backup/restore, biometric reset) | Medium | Low | Cache is rebuildable; only the outbox matters |
| OF-R7 | Complexity inflates MVP schedule | High | Medium | Slice plan (§13); D-12 owner approval of phasing |
| OF-R8 | Divergence between server error semantics and client handling | Medium | Medium | Shared error-code catalogue generated from OpenAPI; contract tests |
| OF-R9 | A queued destructive action executes after the user changed their mind | Low | High | Undo window locally before send for deletions (proposal 10 s), clear "pending deletion" state, cancel intent supported until sent |

## 16. Testing requirements
| ID | Test | Gate |
|---|---|---|
| OF-T1 | **Network fault matrix** (offline, flapping, high latency, packet loss, DNS failure) against sync, uploads, refresh, with a programmable proxy | CI (subset) + nightly |
| OF-T2 | **Upload resilience**: cut connection at every chunk boundary and mid-chunk; kill app at each state; wrong hash; duplicate chunk; reordered chunk — always one import, one snapshot, correct bytes (AC-IMP-08) | CI + nightly |
| OF-T3 | **Restart recovery**: kill the process at each outbox/upload/sync step (fault-injection hooks); after restart no intent lost or duplicated | CI |
| OF-T4 | **Idempotency**: replay every command N times, in shuffled order for independent aggregates; server state identical to single execution | CI (server integration) |
| OF-T5 | **Conflict tests**: two simulated devices with offline edits (ignore list, prefs); delete-vs-edit; cancel-vs-complete; results match §7 table | CI |
| OF-T6 | **Sync atomicity**: interrupted pack download/apply leaves the previous pack intact; no half-lists visible; version change mid-download restarts | CI |
| OF-T7 | **Entitlement lease**: expiry boundary, clock set back/forward, lapse while offline, tamper of signature rejected | CI |
| OF-T8 | **Local security**: DB unreadable without key; excluded from backup (manifest check); wipe on logout/deletion/revocation/hard expiry; no list data in logs or crash reports (AC-SEC-02) | CI + release checklist |
| OF-T9 | **Status/UX**: each global sync state reachable and correct; error-code → message mapping complete; *Retry/Discard* behave (AC covering NF-USE-02/03) | CI + manual |
| OF-T10 | **Scale**: 10⁵- and 10⁶-entry lists: download, apply, search, memory, battery/time on the reference device (NF-PERF-04…06) | release gate |
| OF-T11 | **Device matrix**: low-RAM device, storage-full, doze/background-restricted modes, OS-upgrade of the app with existing cache (migration of local schema) | release gate |
| OF-T12 | **Local schema migration** tests (cache is disposable, outbox is not — outbox migrations are lossless) | CI |

## 17. Proposed SRS amendments (not applied; need approval — current wording in [decision-register.md §3](decision-register.md))
SA-01 replace NF-RLB-06 with the offline matrix of §2; SA-02 add sync-status requirements (§8.5); SA-03 raise resumable upload F-IMP-05 from Should to Must; SA-04 add device-data protection requirements (§4, §10); SA-05 add entitlement-lease requirement (§9) and amend assumption A-21; SA-06 record resolution of Q-10 (device-held file) and Q-21 (offline scope) once approved.
