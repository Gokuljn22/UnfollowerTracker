# System Requirements Document (SRD) — Instagram Unfollowers Tracker

| Field | Value |
|---|---|
| Version | **0.1 — DRAFT for owner review** (not approved) |
| Date | 2026-12-10 (Asia/Kolkata) |
| Audience | Technical Architect (next phase), QA, product owner |
| Position in the document set | [BRD](brd.md) (why/what for the business) → **SRD (what the system as a whole must be and do)** → [SRS](srs.md) (detailed, testable requirements) |
| Rule | The SRD does **not** repeat SRS detail; it states system-level requirements and points to the SRS. It selects **no technology, architecture, folder structure, schema or API design.** |

Status tags as in the SRS (CONF · DER · REC · NEW · PEND:Q-nn · VERIFY). Technology named in constraint SYS-C-02 is an owner statement (P-0001 §9), not an architecture decision made here.

---

## 1. System purpose and boundary
**Purpose.** Accept a user-supplied Instagram export, derive relationship analytics and history for that user only, present them on an Android device, manage plans and subscriptions, and delete data on request.

**System boundary (logical).** The *system* comprises everything the product team builds and operates: the Android application, the server-side services, and the data they hold. Everything else is external.

```mermaid
flowchart LR
  U[User - Android device] <--> SYS[[Unfollowers Tracker system]]
  IG[(Instagram - export source)] -. user downloads ZIP manually .-> U
  U -. opens profile link .-> IGAPP[Instagram app / website]
  SYS <--> PLAY[Google Play Billing and store services]
  SYS <-.optional.-> IDP[Identity provider]
  SYS -.optional.-> NOTIF[Notification channel]
  OPS[Operations / support staff] --> SYS
  LEGAL[Regulators / legal obligations] -.constrain.-> SYS
```
There is **no** direct interface between the system and Instagram's servers (SYS-C-03). Dotted lines marked *optional* depend on Q-1/Q-8.

## 2. System context: actors and external systems
| ID | Actor / external system | Interaction | Direction | Status |
|---|---|---|---|---|
| EXT-01 | End user (Visitor, Free, Premium) | All product functions | both | CONF |
| EXT-02 | Instagram export (file) | ZIP chosen by user | in (offline, user-mediated) | CONF · VERIFY |
| EXT-03 | Instagram app/website | Receives a profile-open request from the user's device | out (no data sent back) | CONF · VERIFY |
| EXT-04 | Google Play Billing / Play services | Purchase, verification, store events | both | REC · VERIFY |
| EXT-05 | Identity provider | Sign-in federation | in | PEND:Q-1 |
| EXT-06 | Notification channel | Delivery of user notices | out | PEND:Q-8 |
| EXT-07 | Operations / support personnel | Monitoring, incident, deletion and billing support | both | PEND:Q-22 |
| EXT-08 | Hosting environment | Runs the server side | — | PEND:Q-18 |

## 3. System capabilities
High-level capabilities and the SRS areas that detail them.

| ID | System capability | Pri | Status | SRS detail |
|---|---|---|---|---|
| SYS-CAP-01 | Identify and authenticate users and keep their sessions | M | CONF · PEND:Q-1 | F-ACC, S-AUTH |
| SYS-CAP-02 | Present export instructions | M | CONF | F-GDE |
| SYS-CAP-03 | Accept, validate and safely process export files | M | CONF | F-IMP, F-PRS, S-UPL |
| SYS-CAP-04 | Maintain immutable, ordered snapshots per tracked account | M | DER | F-SNP |
| SYS-CAP-05 | Derive relationship categories and snapshot comparisons exactly | M | CONF | F-REL, F-CMP, SRS §2.5 |
| SYS-CAP-06 | Present dashboard, lists, history and import management | M | CONF | F-DSH, F-HIS, F-IMM |
| SYS-CAP-07 | Apply plan limits and entitlements | M | CONF | F-PLN |
| SYS-CAP-08 | Manage the subscription lifecycle with the store | M·R1.2 | CONF | F-SUB |
| SYS-CAP-09 | Delete data and accounts; explain privacy | M | CONF | F-DEL, F-PRV |
| SYS-CAP-10 | Notify users (if approved) | C | PEND:Q-8 | F-NTF |
| SYS-CAP-11 | Provide support, monitoring and administration | S | PEND:Q-22 | F-SUP, NF-OBS |
| SYS-CAP-12 | Record minimal audit events | M | DER | S-LOG-02 |

## 4. System-level requirements

### 4.1 Functional behaviour of the system as a whole
| ID | Requirement | Pri | Status | SRS trace |
|---|---|---|---|---|
| SYS-F-01 | The system shall perform every analysis from stored snapshots only, never from live Instagram data or sample data. | M | CONF | BR-06, C-13 |
| SYS-F-02 | The system shall treat every user's and every tracked account's data as a separate scope; no function shall combine scopes. | M | CONF | BR-03, BR-21, S-ISO |
| SYS-F-03 | The system shall process imports asynchronously from the user's point of view: the user may leave the app and see the result later. | M | CONF | F-IMP-13 |
| SYS-F-04 | The system shall make every import atomic: all-or-nothing with respect to stored data. | M | CONF | BR-05, F-IMP-16 |
| SYS-F-05 | The system shall make every operation that can be repeated (processing, deletion, store event handling) safe to repeat without double effect. | M | DER | F-IMP-17, F-DEL-04, F-SUB-05 |
| SYS-F-06 | The system shall keep results consistent with the current snapshot set after any addition, out-of-order addition or deletion. | M | DER | F-SNP-09 |
| SYS-F-07 | The system shall apply plan limits on the server for every relevant request. | M·R1.2 | REC | F-PLN-05, BR-16 |
| SYS-F-08 | The system shall expose plan, retention and size limits as configuration changeable without releasing a new app version. | S·R1.2 | REC | F-PLN-02, SRS §12 |
| SYS-F-09 | The system shall support the lifecycle states of an import (selected, uploading, received, processing, awaiting confirmation, completed, completed-no-change, failed, cancelled, discarded). | M | DER/NEW | SRS §6.1 |

### 4.2 System modes and states
| Mode | Description | Requirement |
|---|---|---|
| Normal | All functions available | — |
| Degraded | Server side unavailable or slow: the app shows a clear offline/error state, keeps previously loaded data readable per Q-21, grants no premium offline | SYS-OP-03 |
| Maintenance | Planned downtime announced in advance; within availability budget | NF-RLB-01 |
| Billing-not-live | Purchase UI absent (SRS F-SUB-01) | CONF |
| Recovery | After a fault, interrupted imports reach a terminal state with visible status | NF-RLB-03 |

### 4.3 External interface requirements (logical)
| ID | Interface | Requirement | Status | SRS trace |
|---|---|---|---|---|
| SYS-IF-01 | **User interface** | Touch-first Android UI; every screen has loading, empty, error, success states; accessible (WCAG 2.1 AA target); externalised text | CONF · REC | NF-USE, NF-A11Y, NF-LOC |
| SYS-IF-02 | **File input** | The system shall accept one ZIP per import chosen via device file access or share/open-with; size, structure and content limits per SRS §5.1 | CONF | F-IMP-01…12 |
| SYS-IF-03 | **Instagram export content** | The system shall depend on the export only through a documented, versioned set of recognised structures; unknown structures fail cleanly | DER · VERIFY | F-PRS-03/13, C-10 |
| SYS-IF-04 | **Profile opening** | The system shall hand a profile address to the device so Instagram or a browser opens it; no user data is sent to the target | CONF | F-REL-06 |
| SYS-IF-05 | **Store billing** | The system shall create entitlements only from server-verified store state and reconcile store events within `[ENTITLEMENT_SYNC_MIN]` | REC · VERIFY | F-SUB, S-BIL-01 |
| SYS-IF-06 | **Identity provider** | Only if approved under Q-1 | PEND:Q-1 | F-ACC-01 |
| SYS-IF-07 | **Notification channel** | Only if approved under Q-8; no usernames in notifications | PEND:Q-8 | F-NTF |
| SYS-IF-08 | **Operations interface** | Operators can observe health, import success, failure categories and entitlement lag without access to list data | NEW | NF-OBS, S-ISO-05 |
| SYS-IF-09 | **Policy publication** | Privacy policy, terms and a deletion route are reachable from outside the app | NEW · VERIFY | F-DEL-05, F-ACC-08 |

### 4.4 Data (system level — no schema)
| ID | Requirement | Pri | Status | SRS trace |
|---|---|---|---|---|
| SYS-D-01 | The system shall hold only: account data, tracked-account labels, import metadata, snapshots (usernames, optional follow dates, counts), subscription state, minimal audit records, and transient uploads. | M | REC | SRS §7 |
| SYS-D-02 | Content of an export other than followers/following shall never be persisted or logged. | M | REC | BR-25, F-PRS-12 |
| SYS-D-03 | The transient upload shall exist no longer than the approved retention (default: end of processing). | M | PEND:Q-6/Q-10 | SRS §7.3 |
| SYS-D-04 | Snapshots shall be immutable; retention and plan limits shall govern their number and visibility. | M | DER | BR-20, F-HIS-01 |
| SYS-D-05 | Deletion shall make data inaccessible immediately and remove it from live storage and backups within approved periods. | M | CONF · PEND:Q-6 | F-DEL-03 |
| SYS-D-06 | User data and backups shall be encrypted at rest and in transit. | M | REC | S-CRY-01/02 |
| SYS-D-07 | Data location shall follow residency decisions once hosting is chosen. | M | PEND:Q-18 | S-CMP-06 |

### 4.5 Performance and capacity allocation (system level)
| ID | Requirement | Measure (proposed) | SRS trace |
|---|---|---|---|
| SYS-P-01 | Import processing time | Per SRS NF-PERF-01/02/03 | NF-PERF |
| SYS-P-02 | Interactive responsiveness (lists, search, dashboard, comparison) | Per NF-PERF-04…08 on the reference device | NF-PERF |
| SYS-P-03 | Capacity | Launch load and 10× per NF-SCL-01 without functional change | NF-SCL, PEND:Q-13 |
| SYS-P-04 | Isolation of load | One user's heavy import shall not degrade other users' interactive operations by more than 10 % at p95 | AC-IMP-06 |
| SYS-P-05 | Data volume | Per-user stored volume bounded by retention limits | NF-SCL-02 |

### 4.6 Reliability, availability, recoverability
| ID | Requirement | Measure (proposed) | SRS trace |
|---|---|---|---|
| SYS-R-01 | Availability | ≥ 99.5 % per month | NF-RLB-01 · PEND:Q-40 |
| SYS-R-02 | Committed-data durability | Zero loss of committed snapshots; RPO ≤ 1 h; RTO ≤ 4 h | NF-RLB-04, NF-DUR-01 |
| SYS-R-03 | No import left unresolved | ≤ 30 min in a non-terminal state without visible status | NF-RLB-03 |
| SYS-R-04 | Client stability | Crash-free sessions ≥ 99.5 % | NF-RLB-05 |
| SYS-R-05 | Fault behaviour | System faults never corrupt stored data; verified by fault injection | AC-IMP-07 |

### 4.7 Security and privacy (system level)
| ID | Requirement | SRS trace |
|---|---|---|
| SYS-S-01 | No Instagram credential is requested, received or stored anywhere in the system. | S-AUTH-01 |
| SYS-S-02 | Every data access is authorised against the authenticated user and selected tracked account. | S-ISO-01…04 |
| SYS-S-03 | Untrusted uploads are processed within resource ceilings and without effect outside their processing scope. | S-UPL-01…04 |
| SYS-S-04 | Credentials, tokens and personal data are protected in storage, transit and logs. | S-AUTH, S-CRY, S-LOG |
| SYS-S-05 | Sensitive events are audit-logged with minimal data. | S-LOG-02 |
| SYS-S-06 | Abuse protection (rate limiting, lockout) applies to login, registration, recovery, upload and purchase verification. | S-API-01, S-AUTH-03 |
| SYS-S-07 | Compliance obligations (store policy, privacy law, trademark) are identified and met before launch. | S-CMP |
| SYS-S-08 | Pre-launch vulnerability scan and independent penetration test. | S-VUL-01 |

### 4.8 Operational requirements
| ID | Requirement | Status | SRS trace |
|---|---|---|---|
| SYS-OP-01 | Operators shall be alerted to: import success rate < 95 % per hour, stuck imports, unsupported-format spikes, entitlement-sync lag. | NEW | NF-OBS-02 |
| SYS-OP-02 | A new export-format variant shall be deployable to production within 5 business days of a confirmed report (store review excluded). | NEW · VERIFY | NF-MNT-01 |
| SYS-OP-03 | The app shall behave clearly when the server is unreachable (error/offline state; no data corruption). | NEW · PEND:Q-21 | NF-RLB-06 |
| SYS-OP-04 | Guide text and plan limits shall be changeable without an app release. | REC | F-GDE-06, F-PLN-02 |
| SYS-OP-05 | The system shall support documented backup, restore and incident-response procedures. | NEW · PEND:Q-40/Q-42 | NF-DUR-01 |
| SYS-OP-06 | Support staff shall resolve deletion, billing and failed-import cases without seeing a user's lists. | NEW · PEND:Q-22/36 | S-ISO-05 |
| SYS-OP-07 | A regression corpus of real anonymised exports shall pass before every release. | REC | NF-MNT-02, NF-ACY-02 |

### 4.9 Environment and compatibility
| ID | Requirement | Status |
|---|---|---|
| SYS-E-01 | Android versions and device classes: `[MIN_ANDROID]`, down to 360 dp width; reference device = mid-range, ≤ 4 GB RAM | PEND:Q-20 |
| SYS-E-02 | Network: usable on 4G (≈ 10 Mbps, 50 ms) and tolerant of interruptions during upload | NEW |
| SYS-E-03 | Launch languages `[LAUNCH_LANGS]`; text externalised | PEND:Q-19 |
| SYS-E-04 | Server-side environment per hosting decision | PEND:Q-18 |

### 4.10 Lifecycle: installation, update, retirement
| ID | Requirement | Status |
|---|---|---|
| SYS-L-01 | The app is distributed through Google Play; updates follow store release processes. | CONF (intent) · VERIFY |
| SYS-L-02 | Server-side changes shall not break installed older app versions without a defined support window. | NEW · PEND:Q-43 (minimum supported app version policy) |
| SYS-L-03 | On retirement or account deletion, all user data is removed per SYS-D-05. | DER |
| SYS-L-04 | Data model/format changes shall preserve existing user snapshots. | DER |

### 4.11 Constraints (system level)
| ID | Constraint | Source |
|---|---|---|
| SYS-C-01 | Android-first client | C-01 |
| SYS-C-02 | React Native client, ASP.NET Core Web API server (owner statement, not an SRD decision) | C-02 |
| SYS-C-03 | Only the user-provided official export is the data source; no live Instagram access, no scraping | C-03…05 |
| SYS-C-04 | No fake payments; store billing for digital subscriptions (expected) | C-06/07 |
| SYS-C-05 | Account identity = username; renames undetectable | C-11 |
| SYS-C-06 | Dependence on Instagram's export and Google's policies, which can change | C-10 |

## 5. System verification approach
| Level | Method | Evidence |
|---|---|---|
| Requirement → test | Traceability matrix | [traceability-matrix.md](traceability-matrix.md) |
| Correctness of analytics | Reference computation over test corpus and the worked example | NF-ACY-01, AC-CMP-01 |
| Parser | Regression run on real anonymised exports | NF-ACY-02 (needs Q-2) |
| Safety | Hostile-archive set RD-07…RD-10, isolation suite | AC-IMP-06, AC-ISO-01 |
| Resilience | Fault injection | AC-IMP-07 |
| Performance | Reference-device and load tests | NF-PERF, NF-SCL |
| Compliance | Pre-submission checklist and legal sign-off | S-CMP |

## 6. System-level traceability (SRD → BRD and SRS)
| SRD area | BRD requirements | SRS areas |
|---|---|---|
| SYS-CAP-01…02 | BRQ-06, 16 | F-ACC, F-GDE |
| SYS-CAP-03…05 | BRQ-01, 02, 08, 09, 18, 23, 24 | F-IMP, F-PRS, F-SNP, F-REL, F-CMP |
| SYS-CAP-06 | BRQ-03, 04, 05, 07 | F-DSH, F-HIS, F-IMM |
| SYS-CAP-07…08 | BRQ-10…15 | F-PLN, F-SUB |
| SYS-CAP-09 | BRQ-19, 20, 21 | F-DEL, F-PRV, S-PRV, S-CMP |
| SYS-CAP-10…12 | BRQ-14, 26, 27 | F-NTF, F-SUP, NF-OBS |
| SYS-S-* | BRQ-16…21 | S-* |
| SYS-P / R / OP | BRQ-22, 24, 25, 28 | NF-* |

## 7. Open points affecting the SRD
Q-1, Q-3, Q-6, Q-8, Q-10, Q-13, Q-18, Q-19, Q-20, Q-21, Q-22, Q-40, Q-42 (all in the [register](open-questions-register.md)) plus **Q-43 (new)**: minimum supported app version and forced-update policy.

## 8. Approval
| Role | Name | Decision | Date |
|---|---|---|---|
| Product owner | — | pending | — |
