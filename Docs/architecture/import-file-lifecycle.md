# Import File Lifecycle — Upload, Retention, Retry, Duplicates, Cleanup, Deletion

- **Status:** PROPOSED design carrying **owner decisions (P-0008, P-0009)**: resumable uploads and server-side parsing are the baseline; **the original ZIP must never be retained indefinitely**; **Q-44** decided (device copy ≤ 48 hours after failure); **Q-45** approved conditionally (24 h server maximum, five conditions — see §9).
- **Related:** [offline-and-sync.md §8.2](offline-and-sync.md), [ADR-0013](../adr/0013-offline-and-synchronization.md), [security/device-data-privacy.md](../security/device-data-privacy.md), SRS F-IMP-*, S-UPL-*, BR-25.

## 1. Principle
The ZIP is the most sensitive artefact (it may contain far more than followers/following if the user over-selected). It exists only where needed, for the shortest time, with **hard time caps enforced by cleanup jobs even when everything else fails**. What survives long-term is derived minimal data (normalised usernames/dates in snapshots) and a **SHA-256 hash of the file** — never the file.

## 2. Distinct file states (owner condition: incomplete / uploaded / being processed must be distinguished)
| State | Meaning | Where the bytes are | Maximum life | Leaves the state when |
|---|---|---|---|---|
| **S1 Incomplete upload** | Import created, chunks still arriving or paused | Server upload store (partial file) + device copy | `UPLOAD_ABANDON_HOURS` (24 h) **since the last accepted chunk** | all bytes received and hash verified → S2; abandoned → deleted, import `Failed(upload_abandoned)` |
| **S2 Uploaded, awaiting processing** | Complete, verified, queued | Server upload store (complete file) | counted in the **24 h absolute cap** (`SERVER_ZIP_MAX_RETAIN_HOURS`, measured from import creation) | job claimed → S3; cap reached → deleted, import `Failed(processing_timeout)` |
| **S3 Being processed** | A Worker holds a job lease and streams the file | Server upload store (read-only stream) | same 24 h absolute cap; the lease is short (minutes) and renewed only while progress is made | parse finishes (any outcome) → file **deleted immediately** (S4); worker crash → lease expires → job returns to S2 (retry, below) |
| **S4 Parsed** | Lists extracted (or failure decided) | **No ZIP anywhere on the server** — only the staged derived snapshot (if any) | staged snapshot ≤ `CONFIRM_TTL` (24 h) + grace | commit / discard / expiry |
| **Device copy** | App-private copy of the picked file (offline §4) | Device | **Completed / Cancelled / Discarded / no-change: deleted at once. Failed: at most `LOCAL_FILE_RETAIN_HOURS` = 48 h** | see §3 |
The absolute server cap is independent of state: **no ZIP is ever on the server more than 24 hours after its import was created**, whatever failed.

## 3. Device copy after a failed import — owner decision Q-44 (48 hours maximum)
Required behaviour (all mandatory):
1. When an import fails, the app says plainly that **the selected ZIP is temporarily kept on this device so you can retry**, and for how long.
2. The app shows the **exact deletion time** (e.g. "will be deleted today at 18:40 — in 47 h 12 min") on the failed-import screen and in the import list; the time is computed from the **server-provided failure time** (not the device clock — clock changes cannot extend it beyond 48 h of server time; the local timer is additionally capped by a monotonic elapsed-time check).
3. A visible **"Delete file now"** action removes it immediately (no confirmation beyond a single tap; irreversible).
4. It is **deleted automatically at 48 hours**, even if the app is not running: enforced at next app start/foreground, by the background scheduler when available, and by the sync recovery manager; a copy found past its deadline is deleted before any other recovery step.
5. After expiry the import shows "File deleted — choose the file again to retry"; retry then requires **selecting the file again** (new import; the failed one stays as history with its failure category).
6. Logout, account deletion, and session revocation delete the copy immediately.
7. A retry that starts before the deadline restarts nothing about retention: the copy remains bound to its original deadline; if the retry is itself uploaded, the copy is deleted per the new import's outcome.

### 3.1 Security and recovery implications
| Aspect | Implication |
|---|---|
| Exposure window | A copy of the user's full export may exist on the device for up to 48 h after a failure. Mitigations: app-private storage, encryption at rest with the Keystore-wrapped key, excluded from backups, no external storage, random file name, never shown in the OS file picker, wiped on logout/deletion/revocation |
| Why 48 h is better than 7 days | Exposure window cut to ~29 % while still covering "retry tomorrow when I have signal" |
| Device loss within the window | The file is encrypted at rest; a remote "log out everywhere" revokes the session and the device wipes at next contact; otherwise the 48 h deadline or the long-offline hard wipe (`LEASE_HARD_EXPIRY_DAYS` 30) applies |
| Recovery after expiry | The user can retry only by selecting the file again — requires that they still have the downloaded ZIP. The guide and the failure screen therefore say: *keep your downloaded file until the import succeeds*; if they deleted it, they must re-download the export from Instagram (the same data is available again; nothing is lost on our side) |
| Interrupted by OS storage cleaning | If the OS removes the copy early, the import shows "file no longer available — choose it again" (no error loop) |
| Failure causes that make retry pointless | For file-caused failures (not a ZIP, wrong format, unsafe) the UI does not offer "Retry with this file"; it offers the guide / choose another file, and the copy may be deleted at once to reduce exposure (default: delete immediately for file-caused failures, keep ≤ 48 h only for system-caused failures such as timeouts and server errors) |
| Testing | See IF-T9…T12 |

## 4. Server-side processing failures — documented recovery path (Q-45 condition 2)
| Failure | Detection | Automatic recovery (server) | If still failing | User-visible outcome |
|---|---|---|---|---|
| Worker crash / lost lease during S3 | Lease expiry | Job returns to S2 and is retried with backoff (up to `PROCESSING_MAX_ATTEMPTS` = 3) while the 24 h cap lasts; file untouched (read-only) | After attempts or cap: import `Failed(system_error)` or `Failed(processing_timeout)`; **file deleted** | Status "taking longer" then failure with "retry" (re-upload from device copy within 48 h, or choose file again) |
| Transient dependency failure (database, Relationships ingestion) | Stage/Commit error | Same retry policy; `Stage`/`Commit` are idempotent (cross-module doc F1/F2) | As above | As above |
| Deterministic file failure (invalid, unsupported, unsafe, incomplete) | Parser | None — retrying is pointless | `Failed(category)`; file deleted immediately | Category message + guide |
| Parser bug discovered later | Operator | **Not recoverable from the server** (no ZIP): fix the parser, then ask affected users to retry using the device copy (if within 48 h) or re-select the file; communicated via status/notification (Q-8) | — | Honest message: "we couldn't read this file — an update is on the way; please choose it again" |
| Cleanup job itself fails | See §6 | Independent enforcer jobs + store audit; alert on any breach | Incident | — |
**Deliberate consequence:** because retry never relies on server retention, a late parser fix cannot re-process old files; this is the accepted price of "ZIP never retained" (risk RV-15).

## 5. Lifecycle
```mermaid
stateDiagram-v2
  [*] --> S1_Incomplete: create import (ClientRequestId)
  S1_Incomplete --> S1_Incomplete: chunk at current offset
  S1_Incomplete --> Interrupted: network / app killed
  Interrupted --> S1_Incomplete: resume at server offset
  S1_Incomplete --> Failed: abandoned 24 h (file deleted)
  S1_Incomplete --> S2_UploadedWaiting: complete + SHA-256 verified
  S2_UploadedWaiting --> S3_Processing: job claimed (lease)
  S3_Processing --> S2_UploadedWaiting: lease lost, retry (<= 3 attempts, within 24 h cap)
  S3_Processing --> S4_Parsed: parse finished -> ZIP DELETED
  S2_UploadedWaiting --> Failed: 24 h absolute cap (file deleted)
  S3_Processing --> Failed: 24 h absolute cap (file deleted)
  S4_Parsed --> Completed: Commit
  S4_Parsed --> AwaitingConfirmation: Anomaly (derived snapshot only)
  S4_Parsed --> Failed: validation / unsupported / unsafe
  Completed --> [*]
  Failed --> [*]
```

## 6. Cleanup jobs and verified, auditable deletion (Q-45 conditions 3 and 5)
| Job | Frequency | Action | Alert |
|---|---|---|---|
| Abandoned-upload sweeper | every 15 min | Delete incomplete uploads older than `UPLOAD_ABANDON_HOURS` since last chunk; fail the import | Count above baseline |
| ZIP retention enforcer | every 15 min | Delete **any** file older than `SERVER_ZIP_MAX_RETAIN_HOURS` since import creation, whatever the state; fail the import | **Any file found past the cap = incident** |
| Orphan-file sweeper | hourly | Files with no import row, or whose import is terminal → delete | Any |
| Staged-snapshot sweeper | hourly | Staged snapshots past `CONFIRM_TTL` + grace → discard | — |
| Store audit | daily | Independent inventory of the upload store vs import rows: file count, oldest age, bytes | Oldest age > cap, count ≠ expected |
**Deletion is verified:** every deletion (normal, cap, sweeper, user-initiated, account deletion) is followed by an existence check of the object; a failed check re-queues the deletion and raises an alert after `DELETION_VERIFY_RETRIES` (3).
**Deletion is auditable:** each deletion writes an audit entry (Audit module, minimal facts only): `import id`, `file state at deletion`, `reason` (parsed | cancelled | abandoned | cap | orphan | user | account-deletion), `deleted at`, `verified at`, **no file name, no content, no usernames**. The daily store audit compares the audit ledger with the store inventory; a file without a deletion entry past its cap, or a deletion entry without verification, fails the audit and alerts. Audit entries follow `AUDIT_RETAIN_DAYS` (open, Q-37).
Device side: the recovery manager deletes local copies past `LOCAL_FILE_RETAIN_HOURS` and any copy without a session; device deletions are recorded in a local ledger and reported (counts only) at next sync so support can verify behaviour without seeing content.

## 7. Retry without indefinite ZIP retention (Q-45 condition 4)
| Case | Retry mechanism | Retention involved |
|---|---|---|
| System failure within 48 h of failure | Re-upload from the device copy (new import linked to the failed one) | Device ≤ 48 h; server none beyond the 24 h cap of the **new** upload |
| After 48 h or after deletion | User selects the file again | None |
| Server-side automatic retry (S3 crash) | Re-process the file still present within the 24 h cap | Server ≤ 24 h from creation |
No path requires keeping a ZIP longer than these caps.

## 8. Duplicate import prevention (five layers) and deletion behaviour
| Layer | Mechanism | Prevents |
|---|---|---|
| 1 Client | One `ClientRequestId` per user action; outbox never creates two imports for one action | Double taps, queue replays |
| 2 Server create | `UNIQUE (UserId, ClientRequestId)` | Retried "create import" |
| 3 Chunks | Accepted only at current offset; identical earlier chunk acknowledged without effect | Duplicate/reordered chunks |
| 4 File hash | Only the **SHA-256 of the file** is stored with the import; if already `Completed` for this tracked account the server answers "already imported" before parsing | Re-importing the same download |
| 5 Content | `UNIQUE (TrackedAccountId, ContentHash)` on normalised lists | Different files with identical contents (F-SNP-06) |
One non-terminal import per tracked account (BR-30).

| User action | Server file | Device file | Other data |
|---|---|---|---|
| Cancel an in-progress import | Deleted immediately (verified, audited) | Deleted | Staged snapshot discarded |
| Delete a completed import/snapshot | already gone | already gone | Snapshot hidden then purged; its hash memory removed |
| "Delete all imported data" | Active imports cancelled; files deleted | Deleted | Per db §12.2 |
| Delete account | Files deleted in the fan-out | Wiped immediately if online; else at next contact | All data |
| Logout | — | Warning if uploads pending (finish or discard), then wiped | — |

## 9. Owner conditions for Q-45 — compliance matrix
| # | Condition (P-0009) | Where satisfied |
|---|---|---|
| 1 | Lifecycle distinguishes incomplete uploads, successfully uploaded files, files being processed | §2 (S1, S2, S3) and §5 |
| 2 | Processing failures have a documented recovery path | §4 |
| 3 | Cleanup jobs reliably delete expired files | §6 (independent enforcer, orphan sweeper, daily audit, alerts, tests IF-T1/T2/T13) |
| 4 | Retry does not require indefinite ZIP retention | §7 |
| 5 | Deletion is verified and auditable | §6 (existence check, audit ledger, reconciliation of ledger vs inventory) |
**Not a permission to retain raw ZIPs indefinitely:** the 24 h figure is a *maximum*, not a target; normal operation deletes the ZIP when parsing ends (minutes).

## 10. Requirements implied (SRS amendment SA-08, not applied)
Abandonment timeout; 24 h absolute cap; deletion at parse completion regardless of outcome; hash-only duplicate memory; 48 h device retention with visible deletion time and early deletion; cleanup jobs, verification and audit; deletion behaviours above.

## 11. Risks
| ID | Risk | Mitigation |
|---|---|---|
| IF-R1 | Normal deletion fails and a ZIP lingers | Independent cap enforcer + verification + audit; any breach is an incident |
| IF-R2 | Device copy (≤ 48 h) is a privacy exposure | §3.1 mitigations; early deletion; immediate deletion for file-caused failures; wipe triggers |
| IF-R3 | Hash memory used to infer file identity | Hash is of the user's own upload scoped to their tracked account; deleted with the import |
| IF-R4 | Resume protocol bugs corrupt files | End-to-end SHA-256 verification; tests below |
| IF-R5 | Multi-instance deployment with local-disk store loses files | Shared/object storage required once more than one instance runs (Q-18) |
| IF-R6 | Over-selected exports contain unrelated sensitive data | Never parsed beyond whitelist; ZIP deleted at parse end; optional on-device contents warning (Could) |
| IF-R7 | Users who delete their download cannot retry after 48 h | Guide wording; honest failure screen; re-download is always possible at Instagram |
| IF-R8 | Cap enforcer deletes a file mid-processing | Enforcer respects an active lease only until the cap; at the cap the import fails deterministically (tested) |

## 12. Testing requirements
| ID | Test |
|---|---|
| IF-T1 | Storage-leak test: imports ending in every outcome (success, each failure category, cancel, abandon, anomaly, timeout, crash mid-parse); afterwards 0 files older than the cap and 0 orphans |
| IF-T2 | Time-travel test: advance the clock; abandoned/stuck/old files removed at the stated thresholds (24 h since last chunk; 24 h absolute) |
| IF-T3 | Interruption matrix at each chunk boundary and mid-chunk; app kill; token expiry; duplicate/reordered chunk; hash mismatch (AC-IMP-08, OF-T2) |
| IF-T4 | Duplicate layers: same action twice; same file twice; different files with identical lists; concurrent imports for one tracked account |
| IF-T5 | Deletion matrix of §8 incl. device wipe and logout-with-pending-uploads warning |
| IF-T6 | Retry semantics §7: system failure → retry from device copy; file-caused failure → guidance; after 48 h → re-select |
| IF-T7 | Hostile inputs never written outside the store; entry names never used as paths (AC-IMP-06) |
| IF-T8 | Logs and crash reports contain no file content or names (AC-SEC-02) |
| IF-T9 | **48 h device retention**: copy deleted at 48 h by app start, by recovery manager, and (when available) by scheduler; deadline shown correctly; device-clock manipulation cannot extend it; deleted at once for file-caused failures; "Delete file now" works offline |
| IF-T10 | Failure screen shows explanation text, exact deletion time and early-delete action (UX acceptance, AC-NFR-01 style) |
| IF-T11 | After expiry the import offers "choose file again" and a new import succeeds; failed import stays in history |
| IF-T12 | Wipe triggers delete the copy (logout, deletion, revocation) with a pending-upload warning |
| IF-T13 | Deletion verification and audit: inject a failed delete → retried, alerted; ledger vs inventory mismatch detected by the daily audit; audit entries contain no names/content |
| IF-T14 | Server crash during S3 at each point: job retried ≤ 3 times within the cap; at the cap the file is deleted and the import fails with `processing_timeout` |
