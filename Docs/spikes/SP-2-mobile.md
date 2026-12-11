# SP-2 — Mobile native capabilities and large-list performance

- **Status:** PARTIALLY EXECUTED 2026-12-10 (protocol simulations only; device hypotheses not run) — see [SP-2-results.md](SP-2-results.md). Informs ADR-0010 and ADR-0013; scope aligned with the owner's offline slices.
- **Protocol:** [README.md](README.md).
- **Related:** [frontend-architecture.md](../architecture/frontend-architecture.md), [offline-and-sync.md](../architecture/offline-and-sync.md), [security/device-data-privacy.md](../security/device-data-privacy.md).

## 1. Objective and hypotheses
Determine whether React Native on the target Android versions can deliver the capabilities the offline architecture relies on, **sliced by what each offline slice needs**.

| H | Hypothesis | Needed by | Pass threshold (proposed) |
|---|---|---|---|
| H1 | An encrypted local database can be opened with a Keystore-wrapped key and queried from JS | Slice 1 (outbox), Slice 2 (lists) | Open ≤ 500 ms cold; correct on reinstall/key-loss (cache rebuilds) |
| H2 | Tokens can be held in Keystore-backed storage, survive app restarts, and are **absent** from backups | Slice 1 | Backup/restore test shows no token or DB restored |
| H3 | Android backup/transfer exclusion rules work for database, files and tokens | Slice 1 | Verified with backup and device-transfer simulation on ≥ 2 OS versions |
| H4 | The picked file can be copied into app-private storage reliably (content URIs, cloud-backed files) and hashed (SHA-256) while streaming | Slice 1 | 100 MB file copy+hash without OOM; clear error for cloud placeholders |
| H5 | A chunked upload can **resume after process kill and after connectivity loss** using a durable session record | Slice 1 | Resumes from server offset in 100 % of 50 kill/disconnect trials; no corrupt result |
| H6 | Background execution options (platform work scheduler, foreground-service data transfer) can continue or resume uploads/sync within OS limits | Slice 1 (best effort), Slice 3 | Documented behaviour per OS version, battery-saver, Doze, app-standby buckets; **correctness never depends on it** |
| H7 | Lists of 10⁵ rows from the encrypted store scroll smoothly and search quickly | Slice 2 | ≥ 55 fps average on the reference device; search ≤ 300 ms p95; memory within limit |
| H8 | A 250k-entry list package can be downloaded, staged and swapped atomically | Slice 2 | Completes; previous pack intact on interruption; time and memory recorded |
| H9 | Single-flight token refresh under concurrent 401s works | Slice 1 | Exactly one refresh call for N concurrent requests |
| H10 | Local wipe (logout/deletion) completes and is resumable after a crash | Slice 1/2 | Verified |
| H11 | Optional secure-window / app-lock options are feasible | Q-47 | Feasibility notes only |
| H12 | Library maturity: maintained, compatible with the current RN architecture, acceptable licences | all | Table of candidates with maintenance signals, licence, alternatives |

## 2. Scenarios and data
Synthetic data only: databases of 1k/10k/100k/250k/1M username rows with realistic string lengths; a 100 MB synthetic ZIP-like file for transfer tests; a stub HTTP server written for the spike that supports resumable chunks, token expiry, and fault injection (drops, delays, hash errors). Devices: at least one low-end (≤ 3 GB RAM), one mid-range reference, one recent; at least two Android versions including the minimum candidate (Q-20). Network profiles: good, 3G-like, flapping, offline.

## 3. Measurements
Cold-start impact, DB open time, query latency, frame rate/jank, memory (peak/steady), CPU, battery drain during 10-min sync/upload, time to complete transfers, resume success rate, behaviour under Doze/battery saver, backup/restore outcomes, APK/bundle size impact.

## 4. Decision rules
| Outcome | Consequence |
|---|---|
| H1–H5, H9, H10 pass | Slice 1 design stands; libraries shortlisted |
| H6 weak | Slice 1 unaffected (foreground/resume-based); background features stay in Slice 3 |
| H7/H8 fail | Lower `OFFLINE_LIST_MAX_ENTRIES`, adjust paging, or reconsider cache scope (Slice 2 design, ADR-0013) |
| Encrypted DB or Keystore library unsuitable | Evaluate alternatives; if none, escalate: fallback is "no username lists on device" (D-02 fallback) |
| H12 shows an abandoned library | Wrap behind interfaces (already planned) and choose an alternative or native module |

## 5. Outputs
Report per [README.md §2](README.md) with an impact section on ADR-0010 (D3 state, D5 storage) and ADR-0013 (D2 storage, D3 sync, D7 upload, slice plan); a library-decision table; confirmed Android minimum version recommendation for Q-20.

## 6. Risks of the spike
Device/OS coverage gaps; emulator ≠ hardware; library versions move fast — the report fixes versions and dates; results expire when RN/OS major versions change.

## 7. Results
Partially executed — see [SP-2-results.md](SP-2-results.md).
