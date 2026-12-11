# Open Questions and Decisions Register

Part of the [SRS](srs.md). **No question below has been answered by the owner.** The "proposed default" column is *my suggestion for approval*, not a decision; nothing proceeds on a default without the owner's explicit acceptance.

Priority: **B** = blocking for the architecture phase · **F** = needed before building the affected feature · **L** = can wait.
Q-1…Q-25 are unchanged from Step 1 §20.2. Q-26…Q-43 are new in Step 2, Q-44…Q-49 in Step 3 (P-0008) and were decided on 2026-12-10 (P-0009).

## 1. Register

| ID | Question | Pri | Blocks (SRS) | Proposed default (needs approval) | Status |
|---|---|---|---|---|---|
| Q-1 | Which sign-in methods (email+password, Google, other)? Email verification? Session lifetime? | B | F-ACC-01…03, S-AUTH | Email + password with verification; Google sign-in later. *P-0007: token mechanics (JWT access + rotating refresh) are fixed by the owner baseline; sign-in methods remain open.* | Open |
| Q-2 | Can real anonymised Instagram exports be supplied (several accounts, languages, sizes)? | B | All F-PRS, NF-ACY-02, every VERIFY item | Obtain ≥ 30 before parser requirements are frozen | Open |
| Q-3 | What must the backend hold? (P-0001 mandates a backend; the extent of server-side storage of user lists is unspecified.) | B | §7, S-PRV, F-DEL | Server stores Snapshots (needed for history, multi-device and entitlement enforcement) | Open |
| Q-4 | One Instagram account per User in MVP, or several (free/premium)? | B | F-SNP-03/04, F-DSH-08, F-PLN | 1 in MVP; model supports many; extra accounts are a Premium candidate | Open |
| Q-5 | Exact Free vs Premium limits, content of "advanced"/"detailed" Premium features, prices, trials, plan durations, regions | B | F-HIS-04/05, F-PLN, F-SUB-09 | Parameters only; defined before R1.2 | Open |
| Q-6 | Retention: how long are Snapshots, import metadata, uploaded ZIPs, backups kept? Deletion time limits? Grace window? | B | §7.3, F-DEL-03/08, F-PRV-01 | ZIP deleted after processing; live deletion ≤ 7 d; backups ≤ 35 d; no grace | Open |
| Q-7 | May product analytics/crash reporting be used? What may be collected? | F | S-PRV-02, S-LOG-01 | Aggregate, non-identifying only; no list data | Open |
| Q-8 | Notifications: any? (completion, refresh reminder, premium); push/email? | F | F-NTF | None in MVP; completion visible on return | Open |
| Q-9 | Username normalisation and validation rules; handling of encoding anomalies | F | F-PRS-05/06/16, BR-07/27 | SRS F-PRS-05 default; confirm against real exports | Open |
| Q-10 | Retry semantics: is the uploaded file retained for retry or must the User re-select it? | B | F-IMM-03, §7.3, RV-01, RV-15 | Re-select file (no retention). *Resolved in architecture by Q-44 (P-0009): device keeps the picked file until a terminal state and at most 48 h after a failure; retry re-uploads from it; server ZIP never beyond 24 h (Q-45).* | Resolved in architecture; SRS amendment pending (D-13) |
| Q-11 | Deleting a Snapshot that other comparisons depend on: recompute neighbours, block, or warn? | F | F-IMM-04, F-SNP-09 | Allow; recompute from remaining Snapshots; warn | Open |
| Q-12 | Jurisdictions/legal basis (GDPR, DPDP, CCPA); data controller; data portability needed? | B | S-CMP-03, F-DEL-07 | Obtain legal advice before launch | Open |
| Q-13 | Target scale (Users, imports/day), max file size, max list size | B | NF-SCL, NF-PERF, §12 limits | NF-SCL-01 proposal | Open |
| Q-14 | Minimum age; Play target-audience/Families posture | F | F-ACC-06 | 13+ declared; not directed at children | Open |
| Q-15 | Partial exports (only followers or only following): reject or accept with reduced features? | F | F-PRS-10 | Reject with explanation | Open |
| Q-16 | App name/branding and permission to use "Instagram"; screenshot use in the guide | F | S-CMP-04, F-GDE-08 | Avoid "Instagram" in the name/icon; text-only guide | Open |
| Q-17 | Business entity, merchant and tax set-up for payouts/GST | F | F-SUB, §7.3 | Owner/finance to action | Open |
| Q-18 | Hosting provider, region, data-residency | B | S-CRY-02, S-CMP-06, NF-RLB | — (owner choice) | Open |
| Q-19 | Launch languages; RTL | F | NF-LOC-01 | English; strings externalised | Open |
| Q-20 | Minimum Android version; low-end device support | F | NF-CMPT-01 | Android 8.0+ (API 26), 360 dp | Open |
| Q-21 | Offline behaviour (cached dashboard readable?) | F | NF-RLB-06, F-DSH-09 | Show last data read-only, marked out of date; no premium grant offline. *P-0007: owner baseline requires offline from the beginning — scope proposed in offline-and-sync.md §2; premium via 72 h lease (D-03).* | Open (direction set, details pending) |
| Q-22 | Is a back-office/admin/support tool in scope? Allowed access? | F | S-ISO-05, F-SUP-03 | None in MVP; manual processes | Open |
| Q-23 | Use optional export files (e.g. "recently unfollowed") to improve accuracy? | L | F-CMP | No, not in MVP | Open |
| Q-24 | KPIs for MVP | L | — | Activation (first successful import), 30-day re-import rate, conversion | Open |
| Q-25 | MVP vs later scope, plus a "commercial readiness" checklist | B | Priorities in SRS | SRS release targets (Step 1 §22) | Open |
| **Q-26** | *(new)* Which plan receives New Followers, Followers No Longer Present, Following Changes, and the matching dashboard cards? What unit is "limited historical comparisons" (number of snapshots, time window, or comparison pairs)? | B | F-PLN-03, F-HIS-04, F-DSH-01 | Free: latest-vs-previous only; Premium: any pair, all retained | Open |
| **Q-27** | *(new)* After a plan lapse, how long is over-limit data kept view-restricted, and what then (keep, delete, notify)? | B | F-SUB-08, BR-23, RV-03 | Keep restricted ≥ 90 d, notify, then User chooses | Open |
| **Q-28** | *(new)* How is the Export Date determined if the export lacks one? Can the User correct it? | F | F-PRS-14, BR-14 | Use server upload time, label as estimated, allow the User to edit | Open |
| **Q-29** | *(new)* Tolerance for invalid entries in a list (skip vs fail) | F | F-PRS-06 | Skip ≤ 5 %, else fail | Open |
| **Q-30** | *(new)* "Identical" re-upload: identical file bytes, or identical lists? | F | F-SNP-06 | Identical lists (F and G) | Open |
| **Q-31** | *(new)* How is a Tracked Account identified (User enters handle; may it change; mismatch rules)? | F | F-SNP-04/07 | User enters handle; one change allowed; mismatch warns | Open |
| **Q-32** | *(new)* Hard cap on stored Snapshots per User regardless of plan | F | F-HIS-01, NF-SCL-02 | Premium cap, e.g. 60 | Open |
| **Q-33** | *(new)* Import rate limits per User/day and per file size | F | F-IMP-08 | 10/day | Open |
| **Q-34** | *(new)* Form of the out-of-app deletion channel (web page, email form) | F | F-DEL-05 | Simple web form + support email | Open |
| **Q-35** | *(new)* Data-subject request handling, contact point, response time | F | S-CMP-03 | Support email; ≤ 30 d | Open |
| **Q-36** | *(new)* Support channel and response targets | L | F-SUP-01 | Email, 2 business days | Open |
| **Q-37** | *(new)* Audit-log retention period | F | S-LOG-02, §7.3 | 12 months, minimal data | Open |
| **Q-38** | *(new)* Free-trial abuse prevention | L | F-SUB-09 | No trial at launch | Open |
| **Q-39** | *(new)* Same store account used by two app accounts | F | F-SUB-10 | One app account per subscription; move on request | Open |
| **Q-40** | *(new)* Availability/RPO/RTO targets and maintenance windows | B | NF-RLB-01, NF-DUR-01 | 99.5 %, RPO 1 h, RTO 4 h | Open |
| **Q-41** | *(new)* Malware scanning of uploads | F | S-UPL-05 | Not required (files are parsed as data, never opened) — security review to confirm | Open |
| **Q-42** | *(new)* Incident/breach response process and notification duties | F | S-CMP-03 | Define before launch with counsel | Open |
| **Q-43** | *(new, from SRD)* Minimum supported app version and forced-update policy | F | SRD SYS-L-02 | Support N-2 releases; forced update only for security | Open |
| **Q-44** | *(new, P-0008)* Failed-import file retention on the device | F | import-file-lifecycle.md §3, ADR-0013 | — | **DECIDED (P-0009): amended to a maximum of 48 hours after failure.** The app must explain the temporary retention, show when the copy will be deleted, allow earlier deletion, delete automatically at 48 h, and require re-selecting the file after expiry. Security and recovery implications documented |
| **Q-45** | *(new)* Server file retention | F | import-file-lifecycle.md §2, §6, §9 | — | **DECIDED CONDITIONALLY (P-0009): 24 h maximum for abandoned uploads and temporary ZIP retention**, provided: lifecycle distinguishes incomplete / uploaded / being-processed files; processing failures have a documented recovery path; cleanup jobs reliably delete expired files; retry needs no indefinite ZIP retention; deletion is verified and auditable. **Not** permission to retain ZIPs indefinitely |
| **Q-46** | *(new)* Username lists in Slice 1 | F | offline §2A | — | **CONFIRMED (P-0009):** Slice 1 must not store follower or following username lists on the device; cached relationship lists belong to Slice 2 |
| **Q-47** | *(new)* Additional protection for cached lists | F | app-lock-evaluation.md, device-data-privacy.md | — | **REQUIREMENT APPROVED (P-0009):** additional protection is required before cached relationship lists are displayed in Slice 2. Device authentication vs app-level lock evaluated; **mechanism selection is open (D-17)** |
| **Q-48** | *(new)* Offline premium | L | offline §9, ADR-0013 D10 | — | **DECIDED (P-0009):** no offline premium in Slice 1 or Slice 2. A signed lease of up to 72 h may remain a **Slice 3 proposal**, requiring security testing and a **separate final approval** before implementation. Backend authoritative whenever connected |
| **Q-49** | *(new)* Counts-only dashboard cache in Slice 1 | L | offline §2A, device-data-privacy.md | — | **APPROVED (P-0009):** only aggregate dashboard counts may be cached; no usernames, follower/following records or other relationship-level data; cleared on logout and account deletion |

Counts: 49 questions — **6 decided in P-0009 (Q-44…Q-49)**; **43 open**: **B (blocking): 14** (Q-1, 2, 3, 4, 5, 6, 10*, 12, 13, 18, 25, 26, 27, 40) · **F: 25** · **L: 4** (Q-23, 24, 36, 38). *Q-10 (retry semantics) is resolved in the architecture by the Q-44 decision (device copy ≤ 48 h, no server ZIP retention beyond 24 h) and awaits only the SRS amendment (D-13).

## 2. Blocking questions, grouped by decision

| Decision area | Questions |
|---|---|
| Data and privacy model | Q-3, Q-6, Q-10, Q-12, Q-18 |
| Accounts and identity | Q-1, Q-4 |
| Monetisation limits | Q-5, Q-26, Q-27 |
| Evidence base | Q-2 |
| Scale and operations | Q-13, Q-40 |
| Release scope | Q-25 |

## 3. Approval checklist for REC/NEW items (owner response needed)

Mark each Approve / Amend / Reject. Unmarked items remain unapproved.

| # | Item | Requirement IDs |
|---|---|---|
| 1 | Terms/Privacy acceptance record and age gate | F-ACC-05, F-ACC-06 |
| 2 | Guide: "waiting for export" state, remote-updatable text, open-Instagram action | F-GDE-05…07 |
| 3 | One active import per Tracked Account; import rate limit | F-IMP-07/08 |
| 4 | Share-to-app intake; upload resume | F-IMP-02/05 |
| 5 | Both lists required to form a Snapshot (reject partial) | F-PRS-10 |
| 6 | Export Date logic with labelled fallback | F-PRS-14 |
| 7 | Tracked Account concept (even if only one in MVP) | F-SNP-03/04 |
| 8 | Chronological ordering; identical-content handling; different-account warning | F-SNP-05…07 |
| 9 | Size-anomaly confirmation state | F-SNP-08 |
| 10 | Sort/filter, ignore list, list export | F-REL-07/09/10 |
| 11 | Staleness indicator, dashboard navigation, offline last-data | F-DSH-06/07/09 |
| 12 | Long-gap notice; rename-pair hints | F-CMP-10/11 |
| 13 | Server-side enforcement; limits as configurable parameters | F-PLN-02/05, BR-16 |
| 14 | Lapse handling (data kept, view-restricted) | F-SUB-08, BR-23 |
| 15 | Account deletion + out-of-app route + time limits | F-DEL-01(c), F-DEL-03/05 |
| 16 | Proposed NFR numeric targets | §8 of SRS |
| 17 | Proposed parameter values | §12 of SRS |
| 18 | Security additions: lockout, token lifetimes, pen-test, scanning | S-AUTH-03/04, S-VUL-01 |
| 19 | Accessibility target WCAG 2.1 AA | NF-A11Y-01 |
| 20 | New business rules | BR-19…BR-30 |
| 21 | Release targets (MVP/R1.1/R1.2/Later) | all "Pri" cells |
