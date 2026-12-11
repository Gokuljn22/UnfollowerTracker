# SP-2 Results — Mobile native capabilities (PARTIAL)

- **Executed:** 2026-12-10, about 16:55–17:05 IST. **Status: PARTIALLY executed.** Only protocol-level model simulations could be run. **All device- and library-dependent hypotheses (H1–H4, H6–H8, H10–H12) were NOT executed** because this machine has **no Android SDK, JDK, emulator or device** (checked: `adb`, `emulator`, `java`, `ANDROID_HOME` all absent). Installing the Android toolchain, an emulator and React Native tooling is a large installation; it was within the approved "disposable infrastructure" allowance, but I judged that an emulator on this laptop would not give valid performance numbers for the reference-device hypotheses (H7/H8) and I did not want to install multi-GB tooling without you seeing that cost. **Decision for you:** approve a device-based SP-2 (needs a physical low/mid-range Android phone or a toolchain installation).
- **Isolation compliance:** simulations are Node.js scripts in the session scratchpad (outside the repository); nothing installed; nothing in the repo changed.
- Plan: [SP-2-mobile.md](SP-2-mobile.md).

## 1. Objective and hypotheses executed
Models of the protocols the offline design depends on, to find logic errors **before** building them: H5 (resumable upload), H9 (single-flight token refresh), plus the outbox/idempotency logic behind duplicate prevention and restart recovery.

## 2. Scenarios and data
Seeded in-process models (server and client state machines, random faults); random binary files with SHA-256 verification; **no real network, no Android runtime, no real storage** — these test *logic*, not platform behaviour.

## 3. Measured results
| Test | Setup | Result |
|---|---|---|
| P1a Resumable upload | 300 trials, 6 MiB, 512 KiB chunks; per-chunk faults: 8 % request lost, 8 % response lost, 4 % process kill (state lost, only persisted request id survives), 5 % duplicate send, 4 % out-of-order send | **300/300 correct** (final bytes = original, exactly one import); 164 kills, 433 lost responses, 158 duplicate chunks acknowledged without effect, 133 gap chunks rejected; avg 20.7 requests |
| P1b With corruption | 150 trials, 1 % corrupted chunks | **150/150 correct**; 9 hash-mismatch restarts, all recovered within the 3-restart limit |
| P1c Production-sized | 8 trials, 100 MiB, 2 MiB chunks | **8/8 correct**; avg 75 requests |
| P2 Token refresh | 50 concurrent callers hitting one expired token | naive: **50 refresh calls**; single-flight: **1 call**, all 50 callers succeed |
| P2 Replay tolerance | lost refresh response, retry after 5 s | same successor returned, family **not** revoked |
| | retry after 61 s; old token from another device | family **revoked**; legitimate session then also requires login (theft assumption) |
| P3 Outbox idempotency | 2,000 trials × 30 commands (ignore add/remove, import create), 23,183 injected crashes (before send and after server applied), 14,107 duplicate sends | **2,000/2,000** end states identical to single execution |

## 4. Performance observations
Not applicable (logic models only). Request counts show resume cost is small (≈ 2 extra requests per fault).

## 5. Limitations and risks
These are **models written by me to my own design** — they prove the logic is self-consistent, not that the platform behaves this way. They say nothing about: Keystore/encrypted-DB libraries, backup exclusion, file-copy reliability for content URIs and cloud placeholders, background execution limits, list rendering performance, battery, OEM variance, authentication-gated keys (needed for the Slice 2 protection, [app-lock-evaluation.md](../security/app-lock-evaluation.md)), or library maturity. Findings P2 assume the server's replay window is enforced against the same device id, which a stolen device could satisfy within 60 s (accepted, documented).

## 6. Recommendation based on evidence
1. The upload, refresh and outbox **logic** is sound; no design change is indicated by the simulations.
2. **Do not mark ADR-0010 or the technology parts of ADR-0013 (D2 storage, D7 platform behaviour) as evidenced.** They need the device run.
3. Slice 1 depends on H4/H5/H6 (file copy, resume, background) — the device run should precede Slice 1 build, restricted to Slice 1 questions first (secure storage/backup exclusion/file copy/resume/background behaviour); Slice 2 questions (encrypted DB at 10⁵ rows, auth-gated key, list performance) can follow.

## 7. Impact on proposed ADRs
| ADR | Impact |
|---|---|
| 0009 | Supports D5 (replay tolerance values, single-flight refresh is a client requirement) |
| 0010 | **No evidence yet** for D3/D5 library choices |
| 0013 | Supports D4 (idempotency model) and D7 (resumable protocol, restart limits) at logic level only |
| Decision D-10 | T3 supported; T4/T5 unresolved |

## 8. Not executed — carried forward
H1 encrypted DB open/query; H2 Keystore tokens vs backup; H3 backup/transfer exclusion; H4 file copy + hash on device; H6 background execution; H7 10⁵-row list performance; H8 250k pack swap; H10 wipe crash-resume; H11 auth-gated key feasibility (D-17); H12 library maturity survey.
