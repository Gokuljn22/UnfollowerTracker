# Device Data, Privacy and Retention (offline storage)

- **Status:** PROPOSED — documents the conditions attached to the owner's approval of encrypted, backup-excluded local storage (P-0008 item 4 / D-02): *documented retention, logout, account deletion, device-loss considerations; clearly distinguish cached third-party usernames from data that must never be retained.*
- **Related:** [offline-and-sync.md](../architecture/offline-and-sync.md#4-local-storage) · [import-file-lifecycle.md](../architecture/import-file-lifecycle.md) · [security/overview.md](overview.md) · SRS S-PRV, S-LOG-01, BR-25, F-DEL.
- Android behaviours are stated from general knowledge — **verify** in spike SP-2.

## 1. Data classification
| Class | Examples | On the device? | On the server? |
|---|---|---|---|
| **A. Never collected, never retained** | Instagram password/session/tokens; any Instagram credential | **Never** | **Never** |
| **B. Never retained beyond transient processing** | The original export ZIP and everything in it other than followers/following (messages, media, etc.); parsed content outside the whitelist | Only the **app-private copy of the ZIP** for **≤ `LOCAL_FILE_RETAIN_HOURS` = 48 h after a *failed* import (owner decision Q-44, P-0009)**, with the deletion time shown to the user and an early-delete action; deleted immediately on any other outcome and for file-caused failures; **never parsed on the device** | ZIP deleted when parsing ends, hard cap `SERVER_ZIP_MAX_RETAIN_HOURS`; non-whitelisted content never persisted or logged |
| **C. Cached third-party usernames** *(approved approach, arrives in Slice 2)* | Usernames and optional follow dates in server-derived lists (not-following-back, you-don't-follow-back, mutual, default comparisons) | **Yes**, only inside the encrypted local store, only for lists the user is entitled to | Yes (snapshots) |
| **D. User's own derived data** | Counts, dates, import statuses, tracked-account label, ignore list (usernames), preferences, sync metadata | Yes (**Slice 1: import statuses, sync metadata and aggregate dashboard counts only** — owner decision Q-49; **Slice 2:** history summaries, tracked-account label, ignore list, preferences) | Yes |
| **E. Intents and transfer state** | Outbox commands, upload sessions (ids, offsets, hashes, local paths) | Yes (Slice 1) — contains no username lists | Idempotency records only |
| **F. Authentication material** | Access/refresh tokens, database key, (Slice 3) entitlement lease | Keystore-backed secure storage only, never in the database, logs or backups | Hashed refresh tokens only |
| **G. Telemetry** | Error codes, counts, durations, route names | Transient | Aggregate only; **never** usernames, file names, file content, tokens (S-LOG-01) |

**Hard "never" list for usernames from class C:** never in logs, crash reports, analytics events, push notifications, clipboard (unless the user explicitly copies/exports), screenshots/recents thumbnails if the optional secure-screen policy is adopted, intents/deep links, shared preferences, any file outside the encrypted store, Android backups.

## 2. Protection of stored data
| Control | Detail |
|---|---|
| Encryption | Local database encrypted at rest; random key generated at first run and wrapped by a non-exportable Android Keystore key; tokens in Keystore-backed storage (library choice and Keystore behaviour verified in SP-2) |
| Backup exclusion | Database, files and tokens excluded from Android cloud backup and device-to-device transfer (manifest/data-extraction rules; verified by a release check — OF-T8) |
| App-private storage | Files only in the app's private directory; no external/shared storage; file names random |
| Minimisation | Slice 1: no username lists on the device at all (**confirmed, Q-46**); only aggregate counts may be cached for the dashboard (**approved, Q-49**) — no usernames, no follower/following records, no other relationship-level data. Slice 2: lists up to `OFFLINE_LIST_MAX_ENTRIES`; larger lists online-only. Slice 3: premium data only under a valid lease |
| **Additional protection before showing cached lists (Slice 2)** | **Required by owner decision (Q-47, P-0009).** Mechanism under evaluation: [app-lock-evaluation.md](app-lock-evaluation.md) (recommendation: device-authentication-gated key, no custom PIN) — final choice pending **D-17** |
| Screen exposure | Recents-thumbnail blur and optional secure-window flag for list screens — part of D-17 |

## 3. Retention rules (device)
| Data | Kept until |
|---|---|
| Cached lists/summaries (class C/D) | Replaced by the next sync; wiped by any trigger in §4; cached **only while the session is valid** |
| Premium-only data | Slice 3: lease expiry (then hidden and purged after `LEASE_HARD_EXPIRY_DAYS`) |
| Failed-import file copy | **≤ 48 h (`LOCAL_FILE_RETAIN_HOURS`)** after failure; deleted automatically at that time; deletion time shown; user can delete anytime; user must select the file again after expiry |
| Aggregate dashboard counts (Slice 1) | Until replaced by the next sync; **cleared on logout and on account deletion** (and on session revocation at next contact) |
| Outbox items | Until acknowledged, rejected-and-dismissed, or older than `OUTBOX_MAX_AGE_DAYS` (7) |
| Tokens | Until logout/revocation/expiry |
| Local DB after long offline | Wiped on next start if no successful server contact for `LEASE_HARD_EXPIRY_DAYS` (30) |

## 4. Lifecycle events
| Event | Local effect | Server effect |
|---|---|---|
| **Logout (normal)** | If uploads/intents are pending: warn and let the user finish or discard. Then wipe cache **including the aggregate dashboard counts**, outbox, files and tokens | Refresh-token family revoked |
| **Logout everywhere / password change** | Other devices detect revocation at next contact (any call returns 401 with `session_revoked`) → full wipe | All families revoked |
| **Account deletion** (online only, re-authentication) | Immediate full wipe on the requesting device (cached counts, lists, files, outbox, tokens); other devices wipe at next contact | Deletion fan-out (db §12.2); sessions revoked first, so stale devices cannot refresh |
| **"Delete all imported data"** | Local lists for that tracked account hidden at once (Slice 2: even offline, with a short undo window) and purged; queued server deletion | Pending-purge then batched purge |
| **Entitlement lapse** | Slice 3: premium views locked at lease expiry or next contact; premium data purged after the hard-expiry period | `SubscriptionChanged` |
| **App uninstall** | OS removes app data; nothing to do | Server data remains until the user deletes the account via the out-of-app route (F-DEL-05) |
| **App data cleared by the user/OS** | Cache and outbox gone; the user may lose queued, un-sent intents (told on next start if a session existed) | Nothing lost server-side |

## 5. Device loss or theft
| Measure | Effect |
|---|---|
| OS-level protection | The design **relies on** device lock-screen and full-disk encryption; the app can detect an insecure device (no lock screen) and warn before enabling cached lists (D-17) |
| Keystore key | Non-exportable, bound to the app; not readable via backup or file copy |
| User-initiated remote action | "Log out of all devices" from another device or the account page revokes sessions; the lost device is wiped on its next network contact (not instant — offline devices are unreachable) |
| Time-bound exposure | Hard wipe after `LEASE_HARD_EXPIRY_DAYS` without contact (proposed 30); the exposure window of a powered-off, offline device is therefore bounded only by OS protections + this limit |
| What an attacker with the unlocked app obtains | Cached lists of the *user's own* relationships (class C/D); no credentials to Instagram exist to steal; refresh tokens are device-bound and revocable |
| Residual risk (accepted unless owner decides otherwise) | A rooted/compromised device may extract data while the user is logged in; mitigated only by the additional protection for cached lists (D-17) |

## 6. Server-side counterpart
Server retention for the same classes is defined in SRS §7.3, [import-file-lifecycle.md](../architecture/import-file-lifecycle.md) and db §12. The privacy-centre text (F-PRV-01) must describe: what is cached on the device, that it is encrypted and excluded from backups, when it is wiped, and that the original export file is deleted on the server after processing and on the device after the retry window.

## 7. Risks
| ID | Risk | Mitigation |
|---|---|---|
| DP-R1 | Cached third-party usernames leak from a lost/compromised device | Encryption, backup exclusion, time-bound wipe, revocation, additional protection before lists are shown (Q-47 approved; D-17 mechanism) |
| DP-R2 | Library defaults silently enable backup or log data | Release check on manifest/backup rules; log-scan tests |
| DP-R3 | Wipe fails (crash mid-wipe) | Wipe is idempotent and re-run at start while a "wipe pending" flag is set |
| DP-R4 | Logout discards un-sent intents unexpectedly | Warning and explicit choice; Slice 1 intents are import-related only |
| DP-R5 | Play Data Safety declaration inaccurate | Declaration derived from this classification (S-CMP-02) |
| DP-R6 | A user expects offline data after sign-out | Messaging; privacy centre |

## 8. Testing requirements
| ID | Test |
|---|---|
| DP-T1 | Database file unreadable without the key; key not extractable via backup or file copy (SP-2 and OF-T8) |
| DP-T2 | Backup manifest/extraction rules exclude all app data (automated manifest check + device test) |
| DP-T3 | Wipe tests for every trigger: logout, deletion, revocation at next contact, hard expiry, "delete all data"; interrupted wipe resumes |
| DP-T4 | Class-A/B/C leak scans: after an RD-03 import and sync, logs, crash reports, analytics payloads, notifications, clipboard, intents and shared preferences contain no usernames, file names or content (AC-SEC-02) |
| DP-T5 | Failed-import file copy deleted at the retention boundary; deleted immediately on non-failure outcomes |
| DP-T6 | Revoked session on another device wipes at next contact; stale refresh impossible after account deletion |
| DP-T7 | Privacy-centre text matches behaviour (checklist against this document; AC-PRV-01) |
