# Evaluation — Additional Protection for Cached Relationship Lists (Slice 2)

- **Status:** EVALUATION delivered for owner decision. The owner **approved the requirement** (P-0009, Q-47): *additional protection must be required before cached relationship lists are displayed in Slice 2*, and asked for an evaluation of **device authentication** and an **app-level lock** with usability, recovery, device compatibility and security trade-offs. The **mechanism is not yet chosen** → new decision **D-17** (open).
- **Scope:** Slice 2 only. Slice 1 caches no username lists and **aggregate dashboard counts only** (Q-49), which need no lock. Premium data is not cached before Slice 3.
- **Related:** [device-data-privacy.md](device-data-privacy.md), [offline-and-sync.md](../architecture/offline-and-sync.md), [SP-2 plan](../spikes/SP-2-mobile.md) (hypothesis H11).
- Android behaviours below are from general knowledge and are marked **verify**; SP-2 device tests are the evidence (**not yet executed** — no Android toolchain/device on the spike machine).

## 1. What is being protected, and from whom
| Item | Detail |
|---|---|
| Asset | Cached third-party usernames (and follow dates) in the encrypted lists store (class C) |
| Threats addressed | Someone with brief physical access to an unlocked/shared phone; a lost or stolen phone that is switched on; shoulder surfing/recents thumbnails; data readable by a casual attacker after the OS lock screen is bypassed or absent |
| Threats **not** fully addressed | Rooted/compromised device with the user logged in (can hook the app after unlock); a coerced user |
| Not protected by this lock (by design) | Slice 1 data: import statuses, sync metadata, aggregate counts, outbox — no usernames, so the app stays usable and recoverable without authentication |

## 2. Options evaluated
| ID | Option | How it works |
|---|---|---|
| **A** | **Device authentication gating a hardware-backed key** | The key that decrypts the **lists store** is a Keystore key created with *user authentication required*; using it triggers the system biometric/credential prompt (BiometricPrompt with biometric and/or device PIN/pattern/password). No secret is handled by our code |
| **B** | **App-level lock** | The app asks for its own PIN/passcode (optionally biometric shortcut). The PIN is verified against a salted slow hash; the lists store key is wrapped by a key derived from the PIN (and/or a Keystore key), with attempt limiting and wipe after N failures |
| **C** | **Hybrid (A primary, B fallback)** | A where the device has a secure lock screen; B only on devices without one |
| **D** | **Warning only** | Tell the user to set a lock screen. *Does not meet the owner's requirement* — listed for completeness |
| **E** | **Auto-lock policy** (orthogonal layer) | Re-require authentication after the app has been in the background longer than a timeout and on every cold start; applies on top of A, B or C |

## 3. Comparison
| Criterion | A — device authentication | B — app-level lock | C — hybrid |
|---|---|---|---|
| **Security strength** | High: OS-enforced authentication, hardware-backed key, vendor-implemented attempt throttling and lockout; key unusable without a fresh authentication | Medium: PIN entropy is low; offline brute-force against a PIN-derived key is only as slow as our KDF unless the wrap also uses a hardware key; throttling must be implemented by us | High where A is available; medium on the fallback population |
| **Usability** | One familiar prompt (fingerprint/face/PIN) the user already uses to unlock the phone; fast on biometric devices | A **second secret** to remember; friction; more support requests | A for most users; B only for a minority |
| **Recovery (forgot / failure)** | Forgotten device credential is solved by the OS. If the key is **invalidated** (new fingerprint enrolled, lock screen removed, factory reset), the lists store cannot be decrypted → **discard and re-sync**: the cache is disposable and the server holds the data, so there is **no data loss** (outbox and counts are in a separate, ungated store) | Forgotten PIN → "Reset" = wipe lists store + (optionally) log out; again no server data lost; but users forget PINs more often than device credentials | As A / B |
| **Device compatibility** | Needs a secure lock screen and, for biometrics, enrolled biometrics. Combining biometric **and** device-credential with a crypto-bound key is documented as supported from Android 11 (API 30) **(verify)**; on older versions the combination must be handled by separate paths. Behaviour varies by OEM and biometric class (strong/weak) **(verify)** | Works on every device, including those with **no** lock screen | Covers everything |
| **Behaviour without a secure lock screen** | Auth-bound keys cannot be created → option: **do not cache lists on such devices** (browse online only) and explain why | Works (but protects only against casual access, since the device itself is open) | Works via B |
| **Implementation complexity / risk** | Low–medium: platform APIs + one wrapped key; fewer custom crypto parts; main risk is OEM variance (SP-2 H11) | Medium–high: PIN UX, KDF, lockout policy, storage of verifier, reset flow, accessibility; more security-sensitive custom code | Highest (both) |
| **Testing effort** | Device matrix for auth behaviours | PIN lifecycle, brute-force limits, reset, backup exclusion of verifier | Both |
| **Privacy** | No new secret stored by us | Stores a PIN verifier (salted hash) | Both |
| **Accessibility** | System prompts are accessible and familiar | Our PIN pad must meet accessibility requirements | Both |
| **Support cost** | Low | Higher (forgotten PIN) | Medium |

## 4. Timeout policy (option E) — trade-off
| Setting | Security | Usability |
|---|---|---|
| Authenticate on every list screen entry | Highest | Annoying; users will find it intolerable on a browsing app |
| **On cold start and after `APPLOCK_TIMEOUT_MINUTES` in the background (proposal 5; user-selectable 1 / 5 / 15 min; never "off")** | Good | Balanced |
| Only on cold start | Weak (app can stay open in recents for days) | Pleasant |
Also: lock immediately on logout and on session revocation (cache wiped anyway); blur the app switcher thumbnail on list screens (proposal); optional secure-window flag blocking screenshots (decision for the owner — it also blocks legitimate screenshots).

## 5. Recommendation (for D-17; owner decides)
1. **Adopt option A as the mechanism** for Slice 2: the lists store key is a hardware-backed Keystore key requiring device authentication, with the timeout policy E (default 5 min; cold start always).
2. **Devices without a secure lock screen:** do **not** cache lists; the app works online-only for lists and says why (simplest, no weak path). **Do not build option B in Slice 2.** Revisit B only if analytics (Q-7) or support data show a material share of users without lock screens who want offline lists.
3. **Separate stores:** lists store (gated, disposable) vs Slice 1 store (outbox, import statuses, counts, sync metadata — ungated, never discarded silently). Key invalidation or "Reset local data" affects only the lists store.
4. **Always provide "Remove cached lists from this device"** in Settings (no authentication needed to *delete*).
5. **Do not add a custom PIN** unless the owner prefers it for consistency across devices; if so, adopt hybrid C with the fallback limited to devices lacking a lock screen.
Why: it meets the owner's requirement with the **least custom security code**, reuses a secret users already have, fails safe (data unreadable → rebuild from server), and keeps the disposable-cache property that makes recovery trivial.

## 6. Risks and trade-offs of the recommendation
| ID | Risk | Mitigation |
|---|---|---|
| AL-R1 | OEM/biometric-class variance breaks the prompt on some devices | SP-2 H11 device matrix; fall back to "online-only lists" on failure; support articles |
| AL-R2 | Users who disable their lock screen lose offline browsing | Clear explanation; this is intentional |
| AL-R3 | Key invalidation after biometric enrolment surprises users (cache disappears) | Message "Offline lists were removed for your security; they will reload when you are online"; re-download is automatic |
| AL-R4 | Auth prompt fatigue | Default 5-min background timeout; user-selectable up to 15 min; counts and statuses never gated |
| AL-R5 | Prompt reliability while the app is resumed from the background | Test matrix; fail closed (lists hidden) |
| AL-R6 | A rooted device bypasses the gate after unlock | Accepted residual risk (see §1); no credentials to Instagram exist to steal |
| AL-R7 | Offline first launch without biometrics set up in time | Lists simply not cached until a secure lock screen exists |

## 7. Information needed from the owner (D-17)
Mechanism (A / C / B) · behaviour on devices without a lock screen (online-only vs fallback PIN) · default and maximum timeout · blur/secure-window policy · whether to require authentication even when only *deleting* the cache (recommended: no).

## 8. Testing requirements
| ID | Test |
|---|---|
| AL-T1 | Cold start and timeout expiry hide lists until authentication succeeds; counts/statuses remain visible without authentication |
| AL-T2 | Cancel/failed authentication leaves lists hidden; repeated failure handled by the OS lockout; no list data in memory dumps/log/recents after lock |
| AL-T3 | Key invalidation (new biometric, lock screen removed, device credential change) → lists store discarded cleanly, re-sync works, outbox and counts intact, user informed |
| AL-T4 | Device without secure lock screen → lists not cached; message shown; no crash |
| AL-T5 | OS-version/OEM/biometric-class matrix on at least the SP-2 device set |
| AL-T6 | Deep links, notifications, share targets, accessibility services cannot reveal lists while locked |
| AL-T7 | Logout/revocation/account deletion wipe works while locked |
| AL-T8 | Accessibility: system prompt operable with TalkBack; our lock screens (if any) meet NF-A11Y-01 |
| AL-T9 | Switching between apps repeatedly does not cause prompt loops or stale-unlocked state |
