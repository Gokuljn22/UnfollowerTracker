# Software Requirements Specification (SRS) — Instagram Unfollowers Tracker

| Field | Value |
|---|---|
| Document | SRS |
| Version | **0.1 — DRAFT for owner review** (becomes 1.0 only on explicit owner approval) |
| Date | 2026-12-10 (Asia/Kolkata) |
| Primary input | [Product Understanding Assessment](../product/product-understanding-assessment.md) (Step 1, "PUA"); original owner requirements in [P-0001](../prompt-history/P-0001.md) |
| Companion documents | [BRD](brd.md) · [SRD](srd.md) · [Traceability matrix](traceability-matrix.md) · [Business rules register](business-rules-register.md) · [Assumptions register](assumptions-register.md) · [Open questions register](open-questions-register.md) · [Change history](change-history.md) |
| Audience | Technical Architect (next phase), product owner, QA |
| Not in this document | Technology selection, architecture, folder structure, database schema, API design, code |

---

## 1. Introduction

### 1.1 Purpose
This SRS converts the Step 1 assessment into structured, uniquely identified, testable requirements so that the next phase (technical architecture) can start from an agreed baseline.

### 1.2 What this document does *not* do
- It does not change any decision made in Step 1. Where Step 1 left something open, this SRS keeps it **open** and records it in the [open questions register](open-questions-register.md). Nothing in this SRS is an approved business decision unless its status says **CONF**.
- Where measurable numbers are required (performance, retention, limits), numbers are given as **proposed targets (status NEW/REC)** so they can be tested, but they are **not approved** until the owner approves them. Items still blocked by an open question are marked with the question ID.

### 1.3 Requirement ID scheme
`<Class>-<Area>-<nn>`

| Class prefix | Classification |
|---|---|
| **F** | Functional |
| **NF** | Non-functional |
| **BR** | Business rule (full text in the [register](business-rules-register.md); numbering continues Step 1's BR-1…BR-18 as BR-01…BR-18) |
| **S** | Security / privacy / compliance |
| **C** | Constraint |

Area codes: ACC account · GDE guide · IMP import intake · PRS parsing · SNP snapshots/tracked accounts · REL relationship lists · CMP comparison · DSH dashboard · HIS history · IMM import management · PLN plans · SUB subscription · DEL deletion · PRV privacy centre · NTF notifications · SUP support · PERF · REL(iability)=RLB · ACY accuracy · SCL scalability · USE usability · A11Y · LOC · CMPT compatibility · MNT · OBS · DUR durability.

Acceptance criteria use IDs `AC-<Area>-<nn>` (§11). Open questions `Q-nn`; assumptions `A-nn`; review findings `RV-nn`.

### 1.4 Status codes (replaces Step 1's [C]/[A]/[R]/[Q] tags with a more precise set)

| Status | Meaning |
|---|---|
| **CONF** | Explicitly stated by the owner in P-0001 (Step 1 **[C]**). |
| **DER** | *Derived*: a necessary consequence of a CONF requirement, needed to make it testable/complete. Not independent invention. |
| **REC** | Recommendation made in Step 1 (**[R]**), still awaiting approval. |
| **NEW** | Proposed in Step 2 (not present in Step 1) — gaps found while specifying. Awaiting approval. |
| **PEND:Q-nn** | Cannot be finalised until open question Q-nn is answered. The text shows a *proposed default*, not a decision. |
| **VERIFY** | Depends on external platform behaviour that is **unverified** (Instagram export format, Google Play/Meta policy). Must be validated before the requirement is relied on. |

A requirement may carry several codes (e.g. `REC · VERIFY`).

### 1.5 Prioritisation method
**MoSCoW** (Must / Should / Could / Won't-now) combined with a **release target** taken from Step 1 §22: `MVP`, `R1.1`, `R1.2`, `Later`. The release split itself is a Step 1 recommendation and not yet approved (Q-25). Cell format: `M·MVP`.
Rule applied: *Must·MVP* only if the product cannot deliver its stated core value (P-0001 §1, §2, §3 A–C, §4 minimum, §5, §8) without it.

### 1.6 Verification methods
**T** test (automated or manual), **I** inspection/review, **A** analysis, **D** demonstration. Detailed mapping in the [traceability matrix](traceability-matrix.md).

### 1.7 Conventions
"shall" = mandatory within its priority; "should" = recommended; numbers in `[brackets]` are *configurable parameters* whose value is proposed here and requires owner approval. Parameters are listed in §12 so values live in one place.

---

## 2. Overall description

### 2.1 Product perspective
A commercial, Android-first mobile application (**C-01**) with a server-side component (**C-02**) that lets a registered user upload Instagram's official "Download your information" ZIP and receive follower/following analytics. It has **no live connection to Instagram** and **cannot act on Instagram** (C-09, C-10).

### 2.2 Operating context and constraints
See §9 (Constraints). Technology statements in C-02 are owner-stated constraints from P-0001 §9, not architecture decisions made here.

### 2.3 Users and roles
Defined in §3.

### 2.4 Assumptions and dependencies
Registers: [assumptions](assumptions-register.md). External dependencies: §13.

### 2.5 Fundamental modelling concepts (normative definitions)
Requirements below use these terms exactly.

| Term | Definition |
|---|---|
| **User** | A person with an app account. |
| **Tracked Account** | One Instagram account whose exports a User analyses. Every Snapshot, Import, comparison and ignore-list entry belongs to exactly one Tracked Account. The number of Tracked Accounts per User is a plan parameter `[MAX_TRACKED_ACCOUNTS]` (**PEND:Q-4, Q-5**); the requirements are written so that "one" is a special case. |
| **Export** | The ZIP file produced by Instagram and chosen by the User. |
| **Import** | One attempt to process one Export for one Tracked Account; has a lifecycle (§6.1). |
| **Snapshot** | The immutable, normalised pair (Followers set **F**, Following set **G**) obtained from one successful Import, with its Export Date. |
| **Export Date** | The date/time the export represents (see F-PRS-14). Used to order Snapshots. |
| **Username** | The normalised identifier of an Instagram account as extracted from the Export. Identity of an account = its normalised username (C-11: no stable ID assumed). |
| **Followers F / Following G** | Sets of normalised usernames in a Snapshot. |
| **Mutual M** | F ∩ G. |
| **Not Following Back NFB** | G ∖ F. |
| **You Don't Follow Back YDFB** | F ∖ G. |
| **Previous / Current** (for comparison) | Two Snapshots of the same Tracked Account, *Previous* strictly earlier than *Current* in Snapshot order (F-SNP-05). |
| **New Followers** | F_cur ∖ F_prev. |
| **Followers No Longer Present** | F_prev ∖ F_cur. (UI label; never "unfollowed" — BR-28.) |
| **Newly Followed** | G_cur ∖ G_prev. **No Longer Followed**: G_prev ∖ G_cur. |
| **Mutual change** | Newly Mutual = M_cur ∖ M_prev; No Longer Mutual = M_prev ∖ M_cur; and the difference of their counts. |
| **Entitlement** | The set of premium capabilities a User currently holds, derived only from verified store state (BR-22). |

**Worked example (normative for tests).** Previous: F={a,b,c}, G={b,c,d}. Current: F={b,c,e}, G={c,d,e}.
Current: M={c,e}, NFB={d}, YDFB={b}. Comparison: New Followers={e}; No Longer Present={a}; Newly Followed={e}; No Longer Followed={b}; Previous M={b,c} → Newly Mutual={e}, No Longer Mutual={b}; mutual count 2→2 (net 0, though two accounts changed — UI shall show both the net and the member changes).

---

## 3. User roles and permissions (RBAC requirements)

| Role | Status | Description |
|---|---|---|
| **Visitor** (unauthenticated) | DER | May view onboarding/privacy policy/terms (F-ACC-08), register, log in, recover access. No data access. |
| **User – Free** | CONF | Authenticated; features per F-PLN-03. |
| **User – Premium** | CONF | Free + premium capabilities per F-PLN-04, only while Entitlement is active. |
| **Support/Admin** | PEND:Q-22 | Existence not confirmed. If it exists, S-ISO-05 constrains it. |
| **System** | DER | Non-human actor: processes imports, applies retention, reconciles subscriptions, executes deletions. |

| Capability | Visitor | Free | Premium | Admin (if approved) |
|---|---|---|---|---|
| Read policy/terms/guide preview | ✔ | ✔ | ✔ | ✔ |
| Register / log in / recover | ✔ | – | – | – |
| Upload & process export | ✘ | ✔ (within limits) | ✔ (within limits) | ✘ |
| View own NFB / YDFB / Mutual | ✘ | ✔ | ✔ | ✘ |
| View New / No Longer Present / following changes | ✘ | **PEND:Q-26** | ✔ | ✘ |
| Compare snapshots beyond free limit | ✘ | ✘ | ✔ | ✘ |
| Delete own data / account | ✘ | ✔ | ✔ | ✘ |
| Read any other user's analytics data | ✘ | ✘ | ✘ | **✘ by default** (S-ISO-05) |
| View subscription state of a user | ✘ | own | own | support-limited (PEND:Q-22) |

---

## 4. Functional requirements

Columns: **ID · Requirement · Priority · Status · Source** (Source = Step 1 ID / P-0001 section). Acceptance criteria and verification are in the [traceability matrix](traceability-matrix.md) §2.

### 4.1 Account and access (ACC)

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-ACC-01 | The system shall let a Visitor register an account using the credential method(s) approved under Q-1. Proposed default if unanswered: email + password. | M·MVP | CONF (register) · PEND:Q-1 (method) | FR-A1, P-0001 §6.2 |
| F-ACC-02 | The system shall let a User log in and log out. A logged-in session shall persist across app restarts until logout, session expiry `[SESSION_MAX_AGE]` or revocation. | M·MVP | DER | FR-A2 |
| F-ACC-03 | For credential-based accounts the system shall provide account recovery. The recovery response shall be identical whether or not the supplied address is registered (no account enumeration). | M·MVP | DER · PEND:Q-1 | FR-A3 |
| F-ACC-04 | Before the first successful Import, a logged-in User shall see a welcome screen stating (a) what the app does, (b) that no Instagram password is ever requested, (c) the next step (guide). | M·MVP | CONF | FR-A5, P-0001 §6.3 |
| F-ACC-05 | At registration the system shall record the User's acceptance of Terms and Privacy Policy (document version + timestamp). | M·MVP | NEW | Gap (no source); needed by store/privacy compliance (S-CMP-02) |
| F-ACC-06 | The system shall enforce a minimum age gate `[MIN_AGE]` at registration. | M·MVP | NEW · PEND:Q-14 | Gap |
| F-ACC-07 | A User shall be able to end all other sessions ("log out everywhere"). | C·Later | NEW | Gap |
| F-ACC-08 | Privacy Policy, Terms and the no-password statement shall be viewable before registration. | M·MVP | DER | P-0001 §8 ("clearly communicate") |

### 4.2 Guided export instructions (GDE)

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-GDE-01 | The app shall present a guide containing, in order, these ten steps: (1) open Instagram; (2) go to Accounts Center; (3) open "Your information and permissions"; (4) select "Download your information"; (5) choose "Some of your information"; (6) select "Followers and following"; (7) choose "All time"; (8) select "JSON" format; (9) download the ZIP; (10) return to this app and upload it. | M·MVP | CONF · VERIFY (Instagram menu names may differ/change) | FR-G1, P-0001 §2 |
| F-GDE-02 | The guide shall explicitly state the three required choices: Followers and following only, All time, JSON (not HTML). | M·MVP | CONF | FR-G2 |
| F-GDE-03 | The guide shall be reachable from onboarding, the Import screen, Settings/Help and from every import-failure message that is caused by file content (ERR-1…ERR-4). | M·MVP | DER | FR-G6 |
| F-GDE-04 | The guide shall offer a "I already have my file" shortcut to the upload step. | S·MVP | DER | PUA §9.1 |
| F-GDE-05 | The guide shall state that Instagram may take from minutes to days to prepare the file, and the app shall provide a "waiting for my export" state that returns the User to step 10 in one tap. | S·MVP | REC · VERIFY | PUA §9.1 |
| F-GDE-06 | The guide text shall be updatable without releasing a new app version. | S·R1.1 | REC | FR-G4 |
| F-GDE-07 | The guide shall offer an action to open the Instagram app (or its website if absent). | S·MVP | REC | FR-G3 |
| F-GDE-08 | Illustrative screenshots of Instagram's UI shall not be used until trademark/IP position is cleared. | C·Later | REC · PEND:Q-16 | FR-G5 |

### 4.3 Import intake and validation (IMP)

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-IMP-01 | The User shall be able to choose an Export file from device storage for the selected Tracked Account. | M·MVP | CONF | FR-I1 |
| F-IMP-02 | The app shall also accept an Export handed over by the Android share/"open with" mechanism. | S·R1.1 | REC | FR-I12 |
| F-IMP-03 | Before transferring, the app shall check file size against `[MAX_UPLOAD_BYTES]` and tell the User immediately if exceeded, including advice to export only "Followers and following". | M·MVP | DER · PEND:Q-13 | FR-I2, EC-17, ERR-6 |
| F-IMP-04 | During upload the app shall show progress (percentage and bytes), refreshed at least once per second, and allow the User to cancel. | M·MVP | CONF (progress) · DER (cancel) | P-0001 §6, FR-I13 |
| F-IMP-05 | If upload is interrupted (network loss, app backgrounded/killed), the User shall be able to retry without re-selecting the file where the platform allows; automatic resume is a Should. | S·R1.1 | REC | FR-I11, EC-23 |
| F-IMP-06 | On receipt, the system shall create an Import record (unique ID, Tracked Account, status, timestamps) and tell the User the upload succeeded. | M·MVP | DER | FR-M2/M3 |
| F-IMP-07 | The system shall allow at most one non-terminal Import per Tracked Account at a time; a second attempt shall be refused with an explanatory message. | S·MVP | NEW | EC-21 |
| F-IMP-08 | The system shall rate-limit Import attempts per User to `[MAX_IMPORTS_PER_DAY]` and respond with a friendly retry-after message. | S·MVP | NEW · PEND:Q-33 | ERR-13 |
| F-IMP-09 | The system shall validate that the file is a ZIP archive by its content, not by file name or declared type. | M·MVP | CONF | FR-I2, P-0001 §8 |
| F-IMP-10 | The system shall enforce safe-archive limits and reject the **whole Import** on breach: compressed size ≤ `[MAX_UPLOAD_BYTES]`; total uncompressed size ≤ `[MAX_UNCOMPRESSED_BYTES]`; per-entry uncompressed size ≤ `[MAX_ENTRY_BYTES]`; entries ≤ `[MAX_ENTRIES]`; compression ratio ≤ `[MAX_RATIO]`; JSON nesting depth ≤ `[MAX_JSON_DEPTH]`. | M·MVP | CONF (protect against malicious archives) · values NEW | P-0001 §8, ERR-5 |
| F-IMP-11 | The system shall reject archives that are encrypted, nested (ZIP inside ZIP), or multi-part, with a specific message. | M·MVP | DER | EC-16 |
| F-IMP-12 | The system shall reject an archive containing any entry whose path is absolute, contains traversal segments, or is a link, and shall never use entry names to determine where data is written. | M·MVP | CONF (malicious archives) | S-UPL-03 |
| F-IMP-13 | After upload the system shall begin processing automatically; the User may leave the app and shall see the outcome on return. | M·MVP | CONF | P-0001 §2, EC-23 |
| F-IMP-14 | An Import shall end in exactly one terminal state: **Completed**, **Failed**, **Cancelled** or **Discarded** (User declined at confirmation, F-SNP-08). | M·MVP | DER | PUA §13.2 |
| F-IMP-15 | A Failed Import shall show a failure category from a fixed list (not-a-ZIP; no followers/following found; HTML format; unsupported structure; unsafe archive; too large; incomplete export; system error) and an action that tells the User what to do next. | M·MVP | CONF (error messages) · DER (categories) | ERR-1…ERR-9 |
| F-IMP-16 | An Import shall be atomic with respect to User data: it either produces one complete Snapshot or leaves all previously stored data unchanged. | M·MVP | CONF | BR-05, FR-I8 |
| F-IMP-17 | Processing the same Import more than once (e.g. after a fault) shall produce at most one Snapshot. | M·MVP | DER | NFR-R1 |
| F-IMP-18 | A Cancelled or Failed Import shall leave no User analytics data behind; only the Import record (status, reason category, timestamps) may remain. | M·MVP | DER | BR-26 |
| F-IMP-19 | If the chosen file cannot be read (permission denied, deleted, or a cloud-only placeholder not stored on the device), the app shall say so and tell the User how to make the file available locally, without losing the selected Tracked Account. | M·MVP | DER | EC-22 |
| F-IMP-20 | If the User's session expires during an upload, the app shall let the User sign in again and continue the Import without re-requesting the export, re-selecting the file where the platform allows. | S·MVP | DER | ERR-10 |

### 4.4 Parsing, extraction and normalisation (PRS)

> All statements about *which files and fields exist in an Instagram export* are **VERIFY** (PUA §12). Requirements are written against the *capability*, not a fixed layout.

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-PRS-01 | The system shall identify all Followers data in the Export, support Followers data split across multiple JSON files, and merge them into one set regardless of file order. | M·MVP | CONF · VERIFY | FR-I3/I4, BR-08 |
| F-PRS-02 | The system shall identify the Following data in the Export. | M·MVP | CONF · VERIFY | FR-I3 |
| F-PRS-03 | Identification shall rely on content/structure as well as file name/location, and shall tolerate folder-layout differences. | M·MVP | CONF ("handle variations") · VERIFY | FR-I5, EC-18 |
| F-PRS-04 | For each entry the system shall extract the username and, when present, the profile link and the follow timestamp. | M·MVP | CONF (usernames) · DER (others) · VERIFY | FR-I6, FR-R12 |
| F-PRS-05 | The system shall normalise usernames using rules approved under Q-9. Proposed default: remove surrounding whitespace; if the value is a profile URL, take the final path segment; remove a leading "@"; convert to lower case; Unicode-normalise. | M·MVP | CONF (normalise) · PEND:Q-9 | BR-07 |
| F-PRS-06 | The system shall validate each normalised username against Instagram's username rules `[USERNAME_PATTERN]` (proposed: 1–30 characters of letters, digits, "." and "_"). Invalid entries shall be excluded and counted. If invalid entries exceed `[MAX_INVALID_PCT]` of a list, or a list has entries but zero valid ones, the Import shall fail with category "unsupported structure". | M·MVP | CONF (validate) · PEND:Q-9, Q-29 · VERIFY | BR-07, EC-12/13 |
| F-PRS-07 | The system shall remove duplicate usernames within and across files of the same list and report how many were removed. | M·MVP | CONF | BR-07, EC-11 |
| F-PRS-08 | If the archive is recognisably an HTML-format export, the Import shall fail with the category "HTML format" and a message telling the User to re-request JSON. | M·MVP | DER · VERIFY | EC-15, ERR-3 |
| F-PRS-09 | The system shall distinguish "list present and empty" (valid, zero entries) from "list not found". | M·MVP | DER | EC-5 |
| F-PRS-10 | A Snapshot requires both Followers and Following. If either is missing, the Import shall fail with "incomplete export" and a message saying which is missing. *Alternative (accept partial) is not adopted unless Q-15 is answered.* | M·MVP | PEND:Q-15 | EC-14 |
| F-PRS-11 | Where the Export indicates a numbered sequence of Followers files with a gap, the system shall warn the User that the export may be incomplete before committing. | S·R1.1 | REC · VERIFY | EC-10 |
| F-PRS-12 | The system shall ignore, not retain and not log all Export content other than the Followers and Following data. | M·MVP | REC (strengthened by P-0001 §8 minimisation) | BR-25, PUA §16 |
| F-PRS-13 | Unknown or changed structures shall cause a clean failure (ERR-4) and shall produce an operator-visible "unsupported format" signal that contains no User list data. | M·MVP | DER | ERR-4, NF-OBS-01 |
| F-PRS-14 | **Export Date**: the system shall determine the Export Date from the Export's own contents when available; otherwise it shall use the upload time (taken from the server clock, never the device clock — EC-25) and label the Snapshot "date estimated from upload time". The User shall be able to see which applies. | M·MVP | NEW · PEND:Q-28 · VERIFY | BR-14 |
| F-PRS-15 | After parsing, the User shall see a summary: counts of followers and following, duplicates removed, invalid entries skipped. | S·MVP | NEW | FR-I6, UX |
| F-PRS-16 | Character-encoding anomalies in values shall never crash processing; handling is defined by the Q-9 rules. | M·MVP | DER · PEND:Q-9 · VERIFY | EC-13 |

### 4.5 Snapshots and Tracked Accounts (SNP)

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-SNP-01 | Each Completed Import shall create exactly one Snapshot containing F, G, Export Date, processing date and a reference to its Import. | M·MVP | DER | BR-15, P-0001 §3G |
| F-SNP-02 | Snapshots shall be immutable after creation. | M·MVP | DER | BR-20 |
| F-SNP-03 | Every Snapshot, Import and comparison shall belong to one Tracked Account; analyses shall never mix data of different Tracked Accounts. | M·MVP | NEW (formalises Step 1 BR-18) | BR-18, BR-21 |
| F-SNP-04 | The User shall designate the Tracked Account for each Import by entering/confirming its Instagram username; the number of Tracked Accounts is limited by `[MAX_TRACKED_ACCOUNTS]` per plan. | M·MVP (single) / R1.2 (multiple) | NEW · PEND:Q-4, Q-5, Q-31 | Q-4 |
| F-SNP-05 | **Snapshot order**: Snapshots of a Tracked Account are ordered by Export Date; ties by processing time. "Previous" of a Snapshot is its immediate predecessor in this order. A Snapshot uploaded out of chronological order shall be inserted at its chronological position. | M·MVP | REC | BR-14, EC-3 |
| F-SNP-06 | If the Export's content matches an existing Snapshot of the same Tracked Account exactly (same F and G), the system shall not create a new Snapshot, shall mark the Import "Completed – no changes" and shall tell the User. | S·MVP | REC · PEND:Q-30 | BR-17, EC-2 |
| F-SNP-07 | If the Export appears to belong to a different Tracked Account than the one selected (when determinable), the system shall warn and require an explicit User choice (re-assign, or cancel). The system shall not claim certainty; detection is best-effort. | S·MVP | REC · VERIFY · PEND:Q-31 | BR-18, EC-4 |
| F-SNP-08 | **Size-anomaly confirmation**: if the new Snapshot's follower count or following count differs from the Previous Snapshot by more than `[ANOMALY_PCT]` (proposed 30%) **downwards**, the Import shall pause in "Awaiting confirmation", show old vs new counts and likely causes (partial export, wrong date range), and commit only on User confirmation. The paused Import shall expire after `[CONFIRM_TTL]` to Discarded. | S·MVP | REC (Step 1 EC-9) · NEW (state) | EC-9 |
| F-SNP-09 | After every change to the set of Snapshots (add, out-of-order add, delete), all comparisons displayed shall be consistent with the then-current Snapshot set. | M·MVP | DER | EC-3, EC-20, FR-M8 |

### 4.6 Relationship lists (REL)

All lists default to the latest Snapshot and display its Export Date ("as of …").

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-REL-01 | **Not Following Back** list = G ∖ F of the selected Snapshot, with count. | M·MVP | CONF | FR-R1 |
| F-REL-02 | **You Don't Follow Back** list = F ∖ G with count. | M·MVP | CONF | FR-R2 |
| F-REL-03 | **Mutual** list = F ∩ G with count. | M·MVP | CONF | FR-R3 |
| F-REL-04 | Each row shall show the username and, if available in the Export, the follow date. No other profile data (avatar, display name, bio) shall be shown or implied. | M·MVP | CONF ("available profile information") · VERIFY | FR-R1, PUA §12 |
| F-REL-05 | Every list shall support search by username (case-insensitive, substring). | M·MVP | CONF (NFB) · REC (all lists) | FR-R7 |
| F-REL-06 | Every row shall have a "open profile" action which opens the account in the Instagram app if installed, otherwise in a web browser. The target address shall be built only from a validated username or the link in the Export. | M·MVP | CONF | FR-R8, EC-24 |
| F-REL-07 | Lists shall be sortable by username (A→Z, Z→A) and, where available, by follow date. | S·R1.1 | REC | FR-R9 |
| F-REL-08 | Empty lists shall show an explanatory empty state, not a blank screen. | M·MVP | DER | NFR-U1 |
| F-REL-09 | A User may place accounts on a per-Tracked-Account **ignore list**; ignored accounts are removed from the NFB list and count and shown in a separate "Ignored" view; the User may un-ignore. Ignoring shall not alter any Snapshot. | S·R1.2 | REC | FR-R11, BR-29 |
| F-REL-10 | A User may share/export a list as text or CSV. | C·Later | REC · PEND:Q-5 (premium?) | FR-R13 |

### 4.7 Comparison (CMP)

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-CMP-01 | The system shall show **New Followers** (F_cur ∖ F_prev) between two Snapshots. | M·R1.1 | CONF | FR-R4 |
| F-CMP-02 | The system shall show **Followers No Longer Present** (F_prev ∖ F_cur). Wherever this list or its count is displayed — including shared/exported output — it shall be accompanied by a notice that absence does not necessarily mean the person manually unfollowed (possible reasons: deactivation, deletion, suspension, blocking, username change, incomplete export). The UI shall not use the word "unfollowed" for this category. | M·R1.1 | CONF | FR-R5, BR-12, BR-28 |
| F-CMP-03 | The system shall show **Newly Followed** (G_cur ∖ G_prev) and **No Longer Followed** (G_prev ∖ G_cur). | M·R1.1 | CONF | FR-R6 |
| F-CMP-04 | The system shall show the **change in Mutual**: counts for both Snapshots, Newly Mutual and No Longer Mutual members. | M·R1.1 | CONF | FR-H2, P-0001 §3G |
| F-CMP-05 | A comparison summary shall present: Previous and Current follower counts, Previous and Current following counts, New Followers, Followers No Longer Present, change in mutual, and the elapsed time between the two Export Dates. | M·R1.1 | CONF · DER (elapsed time) | FR-H2 |
| F-CMP-06 | The default comparison shall be the latest Snapshot versus its Previous. The User may choose any two Snapshots of the same Tracked Account within plan limits (F-HIS-04). | M·R1.1 | CONF | FR-H3, FR-M5 |
| F-CMP-07 | With only one Snapshot, comparison features shall show an explanatory state ("import again later to see changes") and never zero values presented as results. | M·MVP | DER | EC-1, FR-D7 |
| F-CMP-08 | Comparison output shall be deterministic: the same two Snapshots always yield the same results. | M·R1.1 | DER | NFR-A1 |
| F-CMP-09 | The UI shall state that the app cannot tell a renamed account from a removed one; it shall not claim to identify renames. | M·R1.1 | DER · VERIFY | EC-6, PUA §12 |
| F-CMP-10 | The system may highlight probable rename pairs (an account in "No Longer Present" and one in "New Followers" sharing the same follow timestamp) as *possible*, never as fact. | C·Later | NEW · VERIFY | EC-6 |
| F-CMP-11 | Comparison across Snapshots separated by more than `[LONG_GAP_DAYS]` shall note that changes are cumulative and the timing within the interval is unknown. | S·R1.1 | NEW | PUA §13.6 |

### 4.8 Dashboard (DSH)

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-DSH-01 | The dashboard shall show: total followers, total following, mutual, not following back, you-don't-follow-back, new followers, followers no longer present. | M·MVP (first five) / R1.1 (new, no longer present) | CONF | FR-D1 |
| F-DSH-02 | Every figure shall be computed from stored Snapshots. No sample, placeholder or hard-coded values shall ever be displayed. | M·MVP | CONF | BR-06, FR-D4 |
| F-DSH-03 | With no Snapshot, the dashboard shall show an empty state with a primary action to start the guide/import. | M·MVP | DER | FR-D4 |
| F-DSH-04 | The dashboard shall include summary cards, at least one chart of counts over time (when ≥ 2 Snapshots), a recent-activity list (imports and detected changes) and clear visual change indicators (e.g. up/down). | M·R1.1 (cards MVP) | CONF | FR-D2 |
| F-DSH-05 | An "Import updated data" action shall be visible without scrolling on a 360 dp-wide screen. | M·MVP | CONF | FR-D3 |
| F-DSH-06 | Each metric shall lead to its corresponding list/comparison. | M·MVP | REC | FR-D6 |
| F-DSH-07 | The dashboard shall show the Export Date it reflects and a staleness indicator once the latest Snapshot is older than `[STALE_DAYS]` (proposed 30). | M·MVP | REC | FR-D5 |
| F-DSH-08 | When more than one Tracked Account exists, the dashboard shall show which one is active and allow switching. | M·R1.2 | NEW · PEND:Q-4 | Q-4 |
| F-DSH-09 | On a loading or network error the dashboard shall continue to show the last successfully loaded values with an "out of date" marker if available, otherwise an error state with retry. | S·MVP | NEW · PEND:Q-21 | ERR-8 |

### 4.9 History (HIS)

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-HIS-01 | The system shall keep Snapshots over time, subject to retention limits (§7.3). | M·MVP | CONF | FR-H1 |
| F-HIS-02 | The User shall see a timeline of Snapshots with Export Date and counts. | M·R1.1 | DER | FR-H1 |
| F-HIS-03 | The system shall show count trends across Snapshots (followers, following, mutual). | S·R1.2 | REC | FR-H5 |
| F-HIS-04 | The Free plan shall allow only "limited historical comparisons"; the Premium plan "extended snapshot comparisons". The limits shall be configurable parameters `[FREE_HISTORY_LIMIT]`, `[PREMIUM_HISTORY_LIMIT]` whose unit (number of snapshots / time window / number of comparison pairs) and value are **undecided**. | M·R1.1 | CONF (direction) · PEND:Q-5, Q-26 | FR-H4, BR-13 |
| F-HIS-05 | Premium shall provide detailed follower change reports and advanced analytics whose content is **undefined** until Q-5 is answered. | S·R1.2 | CONF (named) · PEND:Q-5 | FR-H6 |
| F-HIS-06 | When a Free User uses a premium-only capability, the app shall show what is locked and how to unlock it, never an error. | M·R1.2 | DER | PUA §9.4 |

### 4.10 Import management (IMM)

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-IMM-01 | The User shall see a list of Imports with Tracked Account, Export Date, processing date, status and, for Completed, the counts. | M·MVP | CONF | FR-M2 |
| F-IMM-02 | Each Import shall show its status; the displayed status shall reflect the real state within `[STATUS_LAG_SECONDS]` of a change while the screen is open, and on next open otherwise. | M·MVP | CONF | FR-M3, NF-USE-02 |
| F-IMM-03 | For a Failed Import the User shall be able to retry. Whether retry reuses a retained file or requires re-selecting the file is **undecided**; either way the User shall not have to repeat the Instagram export. | M·MVP | CONF (retry) · PEND:Q-10 | FR-M4 |
| F-IMM-04 | The User shall be able to delete a single Import/Snapshot. The effect on comparisons that depended on it shall be as decided under Q-11; until then F-SNP-09 (consistency) is the only fixed requirement. | M·MVP | CONF · PEND:Q-11 | FR-M6, FR-M8 |
| F-IMM-05 | The User shall be able to delete **all** imported data for a Tracked Account. | M·MVP | CONF | FR-M6 |
| F-IMM-06 | The User shall be able to start a new Import from the Import list and from the dashboard. | M·MVP | CONF | FR-M7 |
| F-IMM-07 | The User shall be able to select two Snapshots from the Import list to compare (F-CMP-06). | M·R1.1 | CONF | FR-M5 |

### 4.11 Plans and entitlements (PLN)

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-PLN-01 | The product shall define two plans: **Free** and **Premium** (marketing names undecided). | M·MVP (design) | CONF | P-0001 §7 |
| F-PLN-02 | Plan limits shall be configuration parameters (`[FREE_HISTORY_LIMIT]`, `[PREMIUM_HISTORY_LIMIT]`, `[MAX_TRACKED_ACCOUNTS]`, report availability) changeable without releasing a new app version, and shall be evaluated per User at request time. | S·R1.2 | REC | BR-16 |
| F-PLN-03 | **Free plan** shall include: basic follower analytics (dashboard counts), Not Following Back, You Don't Follow Back, Mutual, and limited historical comparisons. Allocation of New Followers / Followers No Longer Present / Following Changes between plans is **undecided**. | M·MVP | CONF · PEND:Q-26 | P-0001 §7 |
| F-PLN-04 | **Premium plan** shall include: advanced historical analytics, extended snapshot comparisons, detailed follower change reports, advanced analytics, additional account insights — each requiring a precise definition under Q-5 before being built. | S·R1.2 | CONF · PEND:Q-5 | P-0001 §7 |
| F-PLN-05 | Plan limits and entitlements shall be enforced by the server on every relevant request; client-side checks may only improve the UI. | M·R1.2 | REC | BR-16 |
| F-PLN-06 | The app shall show the User's current plan and what each plan includes. | S·R1.2 | DER | PUA §9.4 |
| F-PLN-07 | Changing plan parameters or a plan lapse shall never delete User data (see F-SUB-08). | M·R1.2 | REC | EC-19, BR-23 |

### 4.12 Subscription lifecycle (SUB)

All store-behaviour statements are **VERIFY** (Google Play Billing).

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-SUB-01 | Premium shall be purchasable only through a real, store-supported purchase flow. No simulated, test-only or "demo" purchase shall exist in a production build. If billing is not yet live, no purchase UI shall be displayed. | M·R1.2 | CONF | BR-11, P-0001 §7 |
| F-SUB-02 | Before purchase the app shall show localised price, billing period, renewal terms and how to cancel, as supplied by the store. | M·R1.2 | DER · VERIFY | FR-S3 |
| F-SUB-03 | Entitlement shall be granted only after the purchase has been verified server-side against the store; a client claim alone shall never grant Entitlement. | M·R1.2 | REC | BR-22, S-BIL-01 |
| F-SUB-04 | The system shall represent at least these states per User: *Free, Pending, Active, Active-but-cancelled (until period end), Grace period, On hold, Expired, Refunded/Revoked*, and map each to Entitlement on/off as approved. | M·R1.2 | REC · VERIFY | FR-S5 |
| F-SUB-05 | Store-originated changes (renewal, cancellation, refund, hold, expiry) shall be reflected in the User's Entitlement within `[ENTITLEMENT_SYNC_MIN]` minutes (p95). | M·R1.2 | NEW | FR-S5 |
| F-SUB-06 | The User shall be able to restore purchases after reinstall or on a new device. | M·R1.2 | REC | FR-S4 |
| F-SUB-07 | The app shall show subscription status, renewal/expiry date and a way to manage or cancel it with the store. | M·R1.2 | REC · VERIFY | FR-S3 |
| F-SUB-08 | On lapse (Expired/Refunded) Premium capabilities shall lock; stored data shall remain. Data beyond Free limits shall be view-restricted, not deleted, for at least `[LAPSE_RETENTION_DAYS]` days. What happens afterwards is undecided. | M·R1.2 | REC · PEND:Q-27 | EC-19, BR-23 |
| F-SUB-09 | Trials/introductory offers: availability and abuse prevention undecided. | C·R1.2 | PEND:Q-5, Q-38 | FR-S6 |
| F-SUB-10 | A subscription shall be associated with exactly one app account at a time; behaviour when the same store account is used by a second app account is undecided. | S·R1.2 | NEW · PEND:Q-39 | Gap |
| F-SUB-11 | Account deletion shall not silently leave an active store subscription: the User shall be told it must be cancelled with the store. | M·R1.2 | NEW · VERIFY | UC-13 |

### 4.13 Data deletion (DEL)

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-DEL-01 | The User shall be able to delete (a) one Import/Snapshot, (b) all imported data of a Tracked Account, (c) their whole account and all associated data. | M·MVP | CONF (imported data) · REC (account) | BR-09, FR-A4, FR-P2 |
| F-DEL-02 | Each deletion shall require explicit confirmation stating in plain language what will be removed and that it is irreversible. Account deletion shall additionally require recent re-authentication. | M·MVP | DER | PUA §9.5 |
| F-DEL-03 | Immediately on confirmation the deleted data shall be inaccessible to the User and all other actors; it shall be physically removed from live storage within `[DELETE_LIVE_DAYS]` days and from backups within `[DELETE_BACKUP_DAYS]` days. | M·MVP | CONF (deletion) · NEW (periods) · PEND:Q-6 | BR-09 |
| F-DEL-04 | The system shall never report a deletion as complete unless it has completed; a partially failed deletion shall be retried and the User shall be able to see its status. | M·MVP | DER | ERR-14 |
| F-DEL-05 | A deletion path shall exist outside the app (e.g. a web page or request channel) for people who have uninstalled it. | M·MVP | NEW · VERIFY | Play account-deletion policy (PUA FR-A4) |
| F-DEL-06 | Audit records shall retain only minimal non-sensitive facts (that a deletion occurred, when) and shall not contain usernames lists. | S·MVP | DER | S-LOG-02 |
| F-DEL-07 | Before deletion the User may download their own data (portability), if required by Q-12. | S·Later | NEW · PEND:Q-12 | FR-P4 |
| F-DEL-08 | There is no undo for deletion unless a grace window is approved. | M·MVP | NEW · PEND:Q-6 | BR-24 |

### 4.14 Privacy centre (PRV)

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-PRV-01 | The app shall have a privacy centre explaining in plain language: what is stored (categories), why, for how long, who can access it, and how to delete it. Content shall match actual behaviour. | M·MVP | CONF | BR-10, FR-P1 |
| F-PRV-02 | At the upload step the app shall state that only the Followers and Following data in the file is read and the rest is ignored. | M·MVP | REC | BR-25 |
| F-PRV-03 | The app shall tell the User that uploaded lists include other people's usernames and are used only to compute that User's own results. | S·MVP | REC | PUA §19.1 |
| F-PRV-04 | Privacy Policy, Terms and a support contact shall be reachable from Settings. | M·MVP | REC | FR-P3, FR-P5 |

### 4.15 Notifications (NTF) — conditional on Q-8

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-NTF-01 | If notifications are approved: the User shall be notified when an Import completes or fails while the app is not in the foreground. | S·R1.1 | PEND:Q-8 | PUA §9.1 |
| F-NTF-02 | If approved: an optional reminder to refresh the export after `[REMINDER_DAYS]` days; per-type opt-out in Settings; notifications shall never contain usernames. | C·Later | PEND:Q-8 | FR-P6 |
| F-NTF-03 | If no notification mechanism is approved, F-IMM-02 (status visible on return) is the only completion-feedback requirement. | M·MVP | DER | — |

### 4.16 Support and operations (SUP)

| ID | Requirement | Pri | Status | Source |
|---|---|---|---|---|
| F-SUP-01 | Help/FAQ and a contact route shall be reachable in-app. | S·MVP | REC | FR-P5 |
| F-SUP-02 | The User may report an unsupported export; the report shall not include file contents unless the User explicitly consents, per submission. | S·R1.1 | NEW | ERR-4 |
| F-SUP-03 | Back-office/support tooling for deletions, subscription issues and format incidents: scope undecided. | C·Later | PEND:Q-22 | — |

---

## 5. Inputs, outputs and validation specification

### 5.1 Import file input

| Check | Rule | Failure result | Req |
|---|---|---|---|
| Size | ≤ `[MAX_UPLOAD_BYTES]` | ERR-6 "too large" | F-IMP-03/10 |
| Is ZIP | Content-based | ERR-1 "not a valid ZIP" | F-IMP-09 |
| Not encrypted/nested/multi-part | – | ERR-1 specific | F-IMP-11 |
| Entry safety | No traversal/absolute/link | ERR-5 (generic text) | F-IMP-12 |
| Limits | entries, per-entry size, total size, ratio, depth | ERR-5 (generic text) | F-IMP-10 |
| Followers data found | ≥ 1 | ERR-2 | F-PRS-01 |
| Following data found | ≥ 1 | ERR-2 / "incomplete export" | F-PRS-02/10 |
| Format is JSON | else HTML detection | ERR-3 | F-PRS-08 |
| Structure recognised | else ERR-4 | ERR-4 | F-PRS-03/13 |
| Entry validity | username pattern; invalid ratio ≤ `[MAX_INVALID_PCT]` | skip entry / ERR-4 | F-PRS-06 |
| Duplicates | removed, counted | – | F-PRS-07 |
| Size anomaly | vs previous Snapshot | Awaiting confirmation | F-SNP-08 |
| Same content | vs existing Snapshot | "Completed – no changes" | F-SNP-06 |
| Different account | best-effort | warning + choice | F-SNP-07 |

User-facing messages for ERR-5 shall not disclose which defence triggered.

### 5.2 Other inputs

| Input | Validation | Req |
|---|---|---|
| Registration credentials | per Q-1/S-AUTH rules; email format if email | F-ACC-01 |
| Tracked Account username | username pattern; unique per User | F-SNP-04 |
| Search text | max 100 characters; treated as literal text | F-REL-05 |
| Snapshot selection for comparison | both belong to the same Tracked Account and the User; Previous ≠ Current | F-CMP-06 |
| Ignore action | username must exist in the current Snapshot | F-REL-09 |
| Deletion confirmation | explicit confirm; re-auth for account | F-DEL-02 |

### 5.3 Outputs

| Output | Content | Req |
|---|---|---|
| Import result | status, counts, duplicates removed, invalid skipped, failure category | F-PRS-15, F-IMP-15 |
| Lists | username, optional follow date, count, as-of | F-REL-* |
| Comparison | sets and counts per §2.5, elapsed time, disclaimer | F-CMP-* |
| Dashboard | seven metrics, trend, activity, as-of, staleness | F-DSH-* |
| Subscription view | state, dates, manage link | F-SUB-07 |
| Deletion result | completed / in progress / failed with retry | F-DEL-04 |

---

## 6. Workflows

### 6.1 Import lifecycle (normal, alternative, failure)

```mermaid
stateDiagram-v2
  [*] --> Selected
  Selected --> Uploading
  Uploading --> UploadFailed: network / cancelled / too large
  UploadFailed --> Selected: retry
  Uploading --> Received: complete
  Received --> Processing: automatic
  Processing --> Failed: invalid, unsupported, unsafe, incomplete, system error
  Processing --> AwaitingConfirmation: size anomaly (F-SNP-08)
  AwaitingConfirmation --> Completed: user confirms
  AwaitingConfirmation --> Discarded: user declines or TTL
  Processing --> CompletedNoChange: identical content (F-SNP-06)
  Processing --> Completed: snapshot created
  Uploading --> Cancelled: user cancels
  Processing --> Cancelled: user cancels
  Failed --> Selected: retry (mechanism Q-10)
  Completed --> [*]
  CompletedNoChange --> [*]
  Failed --> [*]
  Cancelled --> [*]
  Discarded --> [*]
```
> `AwaitingConfirmation` and `CompletedNoChange` are **new in Step 2** (Step 1 §15.1 had neither; its §13.2 also listed `Cancelled`, absent from the Step 1 diagram). All are subject to owner approval. Invariant in every path: previously stored Snapshots are unchanged (F-IMP-16).

| Path | Trigger | Outcome |
|---|---|---|
| Normal | valid export | Snapshot created; dashboard updated; User sees summary |
| Alt A | identical content | no new Snapshot; informs User |
| Alt B | older export than latest | inserted chronologically; comparisons adjust (F-SNP-05/09) |
| Alt C | big drop in counts | confirmation required |
| Alt D | different account suspected | warn + choice |
| Alt E | User leaves app | processing continues; outcome visible on return |
| Fail | any ERR-1…ERR-9 | failure category + action; no data change |

### 6.2 Snapshot ordering and comparison

```mermaid
flowchart TD
  A[Completed import] --> B[Determine Export Date F-PRS-14]
  B --> C[Place Snapshot in chronological order F-SNP-05]
  C --> D{Has predecessor?}
  D -- No --> E[No comparison; single-snapshot state]
  D -- Yes --> F[Default comparison: this vs predecessor]
  C --> G{Has successor?}
  G -- Yes --> H[Successor's default comparison now uses this as Previous]
  F --> I[Show results + BR-12 notice]
```

### 6.3 Tracked-account selection at import

```mermaid
flowchart TD
  S[Start import] --> T{Tracked Account exists?}
  T -- No --> U[Enter Instagram username]
  T -- Yes, one --> V[Use it]
  T -- Yes, several --> W[Choose]
  U --> X[Upload]
  V --> X
  W --> X
  X --> Y{Export appears to belong to a different account?}
  Y -- No/unknown --> Z[Proceed]
  Y -- Yes --> Q[Warn: reassign or cancel]
  W -.limit reached.-> L[Upgrade prompt or refuse per plan]
```

### 6.4 Subscription lifecycle (states per F-SUB-04; mapping to Entitlement requires approval)

```mermaid
stateDiagram-v2
  [*] --> Free
  Free --> Pending: purchase started
  Pending --> Active: store verified (F-SUB-03)
  Pending --> Free: failed / cancelled
  Active --> ActiveCancelled: user cancels
  Active --> Grace: payment problem
  Grace --> Active: payment recovered
  Grace --> OnHold: grace over
  OnHold --> Active: recovered
  OnHold --> Expired: not recovered
  ActiveCancelled --> Expired: period ends
  ActiveCancelled --> Active: resubscribed
  Active --> Revoked: refund / chargeback
  Expired --> Pending: new purchase
  Revoked --> Pending: new purchase
  Expired --> Free
  Revoked --> Free
```
Data is retained in all transitions (BR-23, subject to Q-27).

### 6.5 Deletion

```mermaid
flowchart TD
  S[User requests deletion] --> C[Confirm, plain-language consequences, re-auth if account]
  C --> I[Immediately inaccessible]
  I --> L[Removed from live storage within DELETE_LIVE_DAYS]
  L --> B[Removed from backups within DELETE_BACKUP_DAYS]
  I --> E{Any step fails?}
  E -- Yes --> R[Retry; status visible; never reported complete]
  E -- No --> D[Completion confirmed to user]
  S -.account deletion.-> N[Warn: store subscription must be cancelled separately]
```

### 6.6 Use cases ↔ requirements
Use cases UC-01…UC-15 are defined in PUA §14 and are **unchanged**. Mapping: UC-01/02/15 → F-ACC; UC-03 → F-GDE; UC-04 → F-IMP, F-PRS, F-SNP; UC-05 → F-DSH; UC-06 → F-REL; UC-07 → F-CMP, F-HIS; UC-08/09/10 → F-IMM, F-DEL; UC-11/12 → F-PLN, F-SUB; UC-13 → F-DEL, F-SUB-11; UC-14 → F-REL-09.

---

## 7. Data requirements and lifecycle (conceptual — **not** a schema)

### 7.1 Data categories

| Category | Contents (conceptual) | Sensitivity | Why needed |
|---|---|---|---|
| Account | identifier, credential material or external identity, registration/consent records, plan state | PII | access, compliance |
| Tracked Account | Instagram username label, owner, created date, ignore list | Personal | scoping (F-SNP-03) |
| Import record | status, failure category, timestamps, counts | Low | F-IMM |
| Snapshot | F set, G set, Export Date, optional follow timestamps | **High — third-party personal data** | core analytics |
| Subscription | state, dates, store reference | Financial-adjacent | entitlements |
| Audit | minimal security events | Low | S-LOG-02 |
| Transient upload | the ZIP | **Highest** (may contain whole export) | processing only |
| Operational telemetry | counts, durations, failure categories — no list data | Low | NF-OBS |

### 7.2 Data rules
- **D-01** Snapshot data holds only Usernames, optional follow timestamps and derived counts (CONF-minimisation, F-PRS-12).
- **D-02** Data of one User/Tracked Account is never combined with another's (S-ISO).
- **D-03** Snapshots are immutable; deletion removes whole Snapshots (F-SNP-02).
- **D-04** Data from outside Followers/Following is not persisted (BR-25).

### 7.3 Lifecycle and retention expectations (all values proposed; Q-6 governs)

| Data | Created | Retained until | Deleted on | Status |
|---|---|---|---|---|
| Transient upload (ZIP) | at upload | processing end, or up to `[ZIP_RETAIN_HOURS]` if retry-from-stored-file is approved (Q-10); never longer | processing end / expiry / cancel / user deletion | PEND:Q-6, Q-10; proposed: delete at end of processing |
| Snapshot | Completed Import | per plan limit `[FREE_HISTORY_LIMIT]` / `[PREMIUM_HISTORY_LIMIT]`; beyond-limit handling per F-SUB-08 | user deletion; retention rule; account deletion | PEND:Q-5, Q-6, Q-27 |
| Import record | upload | with its Tracked Account | with Tracked Account/account | NEW |
| Failed/Cancelled import metadata | event | `[FAILED_META_DAYS]` (proposed 90) | expiry / account deletion | NEW |
| Account | registration | until account deletion | F-DEL-01(c) | CONF |
| Subscription records | purchase | per legal/tax obligations (undetermined) | statutory minimum then deletion | PEND:Q-12, Q-17 |
| Audit | event | `[AUDIT_RETAIN_DAYS]` (undecided) | expiry | PEND:Q-37 |
| Backups | scheduled | `[DELETE_BACKUP_DAYS]` | expiry | PEND:Q-6 |

---

## 8. Non-functional requirements (measurable)

All numeric targets are **proposals (NEW)** except where P-0001 states a qualitative goal (then CONF for the goal, NEW for the number). "Reference environment" and "reference device" are to be defined by the architecture phase with the owner (a mid-range Android phone of ≤ 4 GB RAM, Android version per Q-20, 4G network ≈ 10 Mbps/50 ms — *proposal*).

### 8.1 Performance (PERF) — goal CONF "fast data processing"

| ID | Requirement | Measure | Pri |
|---|---|---|---|
| NF-PERF-01 | Time from end of upload to terminal Import state, valid exports totalling ≤ 10,000 entries | p95 ≤ 10 s | M·MVP |
| NF-PERF-02 | Same, ≤ 100,000 entries | p95 ≤ 60 s | M·MVP |
| NF-PERF-03 | Same, ≤ 1,000,000 entries | p95 ≤ 5 min; no failure caused by size within `[MAX_UPLOAD_BYTES]` | S·Later |
| NF-PERF-04 | First page of any list visible after tap, lists ≤ 100,000 entries | p95 ≤ 1 s | M·MVP |
| NF-PERF-05 | Scrolling a 100,000-entry list | ≥ 55 fps average, no dropped-frame stalls > 200 ms, and no crash or out-of-memory (ERR-15) on reference device | S·MVP |
| NF-PERF-06 | Search result update, lists ≤ 100,000 entries | p95 ≤ 300 ms after the last keystroke | M·MVP |
| NF-PERF-07 | Dashboard populated after launch with network | p95 ≤ 2 s (warm), ≤ 4 s (cold) | M·MVP |
| NF-PERF-08 | Comparison of two Snapshots ≤ 100,000 entries each | p95 ≤ 3 s | M·R1.1 |
| NF-PERF-09 | Non-import server operations | p95 ≤ 500 ms server-side | S·MVP |
| NF-PERF-10 | App cold start to interactive | p90 ≤ 3 s | S·MVP |

### 8.2 Reliability, availability, durability

| ID | Requirement | Measure | Pri |
|---|---|---|---|
| NF-RLB-01 | Service availability | ≥ 99.5 % per calendar month excluding announced maintenance (≤ 4 h/month) | M·MVP · PEND:Q-40 |
| NF-RLB-02 | Valid exports that fail because of system fault | ≤ 1 % per month | M·MVP |
| NF-RLB-03 | No Import remains non-terminal (other than Awaiting confirmation) | > 30 min without being resolved to a terminal state or a visible "taking longer" status | M·MVP |
| NF-RLB-04 | Previously committed Snapshots lost due to a failure | 0 (zero tolerance, verified by fault-injection tests) | M·MVP |
| NF-RLB-05 | Crash-free sessions | ≥ 99.5 %; ANR/crash rates below Play's published bad-behaviour thresholds | M·MVP · VERIFY |
| NF-RLB-06 | Behaviour with no network | Clear offline state; no data corruption; cached last dashboard readable only if Q-21 approves | S·MVP · PEND:Q-21 |
| NF-DUR-01 | Recovery objectives | RPO ≤ 1 h, RTO ≤ 4 h | M·MVP · PEND:Q-40 |

### 8.3 Accuracy (ACY) — goal CONF "accurate comparisons"

| ID | Requirement | Measure | Pri |
|---|---|---|---|
| NF-ACY-01 | Category and comparison outputs equal an independent reference computation of the §2.5 definitions | 100 % of the test corpus incl. the worked example; 0 discrepancies | M·MVP |
| NF-ACY-02 | Parser success on valid real-world exports | ≥ 99 % of a corpus of ≥ `[CORPUS_MIN]` (proposed 30) real anonymised exports across languages/sizes | M·MVP · PEND:Q-2 |
| NF-ACY-03 | Displayed counts equal the number of rows in the corresponding list | 100 % | M·MVP |
| NF-ACY-04 | Known limits (usernames as identity; stale data; renames) disclosed in UI | present on every comparison screen (inspection) | M·R1.1 |

### 8.4 Scalability and capacity (SCL) — goal CONF "scalability"; targets undecided

| ID | Requirement | Measure | Pri |
|---|---|---|---|
| NF-SCL-01 | Functional behaviour and NF-PERF targets hold at the launch load profile `[LAUNCH_LOAD]` (proposal: 100,000 registered Users; 10,000 Imports/day; 2,000 concurrent app sessions) and at 10× that load with additional resources only | load test | M·MVP · PEND:Q-13 |
| NF-SCL-02 | Per-User data growth bounded by retention limits | max stored Snapshots per User = plan limit (analysis) | M·MVP |
| NF-SCL-03 | Supported list size per Snapshot | ≥ 1,000,000 usernames (Could ≥ 5,000,000) | S·Later · PEND:Q-13 |

### 8.5 Usability, accessibility, localisation, compatibility

| ID | Requirement | Measure | Pri |
|---|---|---|---|
| NF-USE-01 | First-time Import | ≥ 80 % of ≥ 10 test users with a prepared Export complete registration→dashboard unaided in ≤ 3 min | M·MVP |
| NF-USE-02 | Every screen with data defines loading, empty, error and success states | checklist 100 % (inspection) | M·MVP |
| NF-USE-03 | Error messages state what happened, why, and what to do; no internal codes or stack traces | inspection of all ERR-1…ERR-16 messages | M·MVP |
| NF-USE-04 | Maximum steps from dashboard to starting an Import | ≤ 2 taps | M·MVP |
| NF-USE-05 | Consistent visual design system across screens | design review sign-off | M·MVP |
| NF-A11Y-01 | Core flows (register, import, lists, dashboard, delete) | WCAG 2.1 AA applicable criteria; operable with TalkBack; text scaling to 200 % without loss; touch targets ≥ 48 dp | S·MVP · REC |
| NF-LOC-01 | All user-visible text externalised; launch languages `[LAUNCH_LANGS]` | inspection | M·MVP · PEND:Q-19 |
| NF-CMPT-01 | Supported Android versions/devices | `[MIN_ANDROID]`; layouts correct from 360 dp width | M·MVP · PEND:Q-20 |

### 8.6 Maintainability, observability, support

| ID | Requirement | Measure | Pri |
|---|---|---|---|
| NF-MNT-01 | Support for a newly observed Export format variant | deliverable to production ≤ 5 business days after a confirmed report (excl. store review) | S·MVP · VERIFY |
| NF-MNT-02 | Parser regression corpus | 100 % pass before every release | M·MVP |
| NF-OBS-01 | Operational metrics available: import success rate by failure category, processing-time distribution, active-import count, entitlement-sync lag | dashboard exists; contains no usernames, lists or tokens | M·MVP |
| NF-OBS-02 | Alert on: import success rate < 95 % over 1 h; stuck imports; parser "unsupported format" spike | alert rules defined | S·MVP |

---

## 9. Security, privacy and compliance requirements (S)

Source for all CONF items: P-0001 §8. "Controls" are stated as required outcomes; mechanisms are left to architecture.

### 9.1 Authentication and sessions

| ID | Requirement | Pri | Status |
|---|---|---|---|
| S-AUTH-01 | The product shall contain no screen, field, link or API that requests, receives or stores an Instagram password or Instagram session/token. | M | CONF |
| S-AUTH-02 | Account credentials shall be stored only in a form that resists offline cracking (approved adaptive hashing with per-credential salt); never in plain text or reversible form. | M | DER |
| S-AUTH-03 | Repeated failed logins shall be throttled/locked: after `[LOGIN_MAX_FAILS]` failures per account within `[LOGIN_WINDOW_MIN]` min further attempts shall be delayed or blocked without disclosing whether the account exists. | M | NEW |
| S-AUTH-04 | Access credentials issued to the app shall be short-lived (`[ACCESS_TTL_MIN]`), renewable credentials revocable server-side, and revoked on logout, password change and account deletion. | M | NEW |
| S-AUTH-05 | On the device, credentials shall be kept only in the platform's secure storage. | M | REC |

### 9.2 Data isolation

| ID | Requirement | Pri | Status |
|---|---|---|---|
| S-ISO-01 | Every request for User data shall be authorised against the authenticated User and the selected Tracked Account; identity shall never be taken from a client-supplied User identifier. | M | CONF ("never expose one user's data to another") |
| S-ISO-02 | Identifiers of Imports, Snapshots and Tracked Accounts shall not be guessable and a request for another User's object shall be indistinguishable from "not found". | M | DER |
| S-ISO-03 | A test suite shall attempt cross-User and cross-Tracked-Account access on every data-returning operation; 0 successes permitted. | M | DER |
| S-ISO-04 | Aggregations or analytics across Users that expose or derive from usernames shall not exist. | M | REC |
| S-ISO-05 | Support/Admin roles (if approved) shall have no ability to view Snapshot contents by default; any exception requires an explicit, logged, User-consented action. | M | NEW · PEND:Q-22 |

### 9.3 Upload and archive safety

| ID | Requirement | Pri | Status |
|---|---|---|---|
| S-UPL-01 | Archive limits of F-IMP-10 shall be enforced before and during decompression (a declared size shall not be trusted). | M | CONF (protect against malicious archives) |
| S-UPL-02 | The content of an uploaded file shall never be executed, interpreted as anything but data, or served to any User other than its owner. | M | DER |
| S-UPL-03 | Entry names shall never influence storage locations (no path traversal). | M | CONF |
| S-UPL-04 | Processing of untrusted uploads shall be resource-bounded (time, memory, CPU) so that one upload cannot degrade service for others. | M | DER |
| S-UPL-05 | Whether uploaded files are scanned for malware is undecided. | C | PEND:Q-41 |

### 9.4 Data protection, logging, audit

| ID | Requirement | Pri | Status |
|---|---|---|---|
| S-CRY-01 | All client–server communication shall be encrypted in transit; the app shall refuse unencrypted connections. | M | DER |
| S-CRY-02 | User data (Snapshots, accounts) and backups shall be encrypted at rest. | M | REC · PEND:Q-18 |
| S-LOG-01 | Logs, crash reports, analytics events and notifications shall never contain usernames from lists, file contents, credentials or tokens. | M | REC |
| S-LOG-02 | Security-relevant events shall be audit-logged with minimal data: registration, login failure bursts, credential change, import rejected as unsafe, deletion requested/completed, subscription state change, privileged access (if any). | M | DER |
| S-API-01 | Request rate limiting shall protect login, registration, recovery, upload and purchase-verification operations. | M | DER (P-0001 §9 reliability) |
| S-SEC-01 | Secrets (keys, credentials) shall never be stored in source or documentation. | M | CONF (documentation mandate) |
| S-VUL-01 | Before first public release: dependency vulnerability scan with no unresolved High/Critical findings, and an independent penetration test of upload, authentication and isolation. | M | NEW |

### 9.5 Billing security

| ID | Requirement | Pri | Status |
|---|---|---|---|
| S-BIL-01 | Purchases shall be verified server-side with the store before granting Entitlement; replayed or forged purchase tokens shall be rejected. | M | REC · VERIFY |

### 9.6 Privacy and compliance

| ID | Requirement | Pri | Status |
|---|---|---|---|
| S-PRV-01 | Data minimisation: store only what F-PRS-04/D-01 allow. | M | CONF (privacy) · REC |
| S-PRV-02 | Snapshot data shall not be used for advertising, profiling, sale or sharing with third parties, and not for product analytics beyond non-identifying aggregates. | M | REC · PEND:Q-7 |
| S-PRV-03 | The User shall be able to delete their data (F-DEL) and shall be told how long data is kept (F-PRV-01). | M | CONF |
| S-CMP-01 | The product shall comply with Google Play developer policies applicable at submission (user data, account deletion, subscriptions, metadata/trademark). | M | CONF (Play publication intent) · VERIFY |
| S-CMP-02 | The Play Data Safety declaration and privacy policy shall describe the actual data handling accurately. | M | DER · VERIFY |
| S-CMP-03 | Applicable data-protection laws (candidates: GDPR/UK GDPR, India DPDP Act 2023, CCPA) and the lawful basis for processing third-party usernames shall be determined and documented before launch. | M | NEW · PEND:Q-12 |
| S-CMP-04 | Use of the "Instagram" name/marks in the app name, icon, store listing and UI shall be cleared before publication. | M | NEW · PEND:Q-16 · VERIFY |
| S-CMP-05 | The product shall not imply endorsement by or affiliation with Instagram/Meta. | M | DER |
| S-CMP-06 | Data residency / transfer constraints shall be identified once hosting is chosen. | M | NEW · PEND:Q-18 |

---

## 10. Constraints (C)

| ID | Constraint | Status |
|---|---|---|
| C-01 | The client is an Android mobile application (Android-first). | CONF |
| C-02 | The client is built with React Native and the backend is an ASP.NET Core Web API. (Owner-stated in P-0001 §9; recorded as a constraint, *not* as an architecture decision by this SRS.) | CONF |
| C-03 | The only data source is a file the User exports from Instagram; no other Instagram data is processed. | CONF |
| C-04 | No Instagram passwords are requested. | CONF |
| C-05 | No unauthorised scraping or use of unofficial Instagram access. | CONF |
| C-06 | No fake payment functionality. | CONF |
| C-07 | Digital subscriptions sold in the Android app are expected to use Google Play Billing. | REC · VERIFY |
| C-08 | Data is only as current as the User's latest Export; the product has no live data. | DER |
| C-09 | The product cannot perform actions on Instagram (follow/unfollow); it can only open Instagram. | DER |
| C-10 | Export content depends on Instagram's current behaviour (fields, files, timing); this may change without notice. | DER · VERIFY |
| C-11 | Account identity is the username; no stable account ID is assumed to be available. A renamed account is indistinguishable from a different account. | DER · VERIFY |
| C-12 | Documentation lives in the `Docs` directory; ADRs 0001–0008 are *Proposed* only and impose no constraint on this SRS. | CONF (Step 1 §2.3) |
| C-13 | The product is not allowed to display data that is not derived from the User's own uploaded Exports (BR-06). | CONF |

---

## 11. Acceptance criteria

Format: Given/When/Then with measurable outcome. Test datasets **RD-nn** are defined in §11.1. "Real" datasets are blocked until Q-2; synthetic stand-ins are acceptable only for logic tests.

### 11.1 Reference datasets

| ID | Description |
|---|---|
| RD-01 | Typical valid export, ~1,000 followers / ~1,000 following, single followers file |
| RD-02 | Valid export with Followers split across 3 files, overlapping entries |
| RD-03 | Valid export, 100,000 / 100,000 |
| RD-04 | Export with duplicates inside and across files |
| RD-05 | Export with invalid usernames (spaces, > 30 chars, symbols) at 1 % and at 60 % |
| RD-06 | HTML-format export |
| RD-07 | Zip bomb (high ratio) · RD-08: traversal entry names · RD-09: encrypted ZIP · RD-10: nested ZIP |
| RD-11 | Valid export lacking Following · RD-12: lacking Followers |
| RD-13 | Follower count 60 % lower than RD-01-based previous Snapshot |
| RD-14 | Two exports matching the worked example in §2.5 |
| RD-15 | Same export as RD-01 re-uploaded · RD-16: an older export uploaded after a newer one |
| RD-17 | Export with 0 followers and 0 following (structurally valid) |
| RD-18 | Export for a different Instagram account than the Tracked Account (if detectable) |
| RD-19 | Non-ZIP file renamed to .zip · RD-20: ZIP > `[MAX_UPLOAD_BYTES]` |

### 11.2 Criteria

| ID | Feature | Criterion (Given / When / Then) | Verifies |
|---|---|---|---|
| AC-ACC-01 | Register/login | Given a Visitor, when valid registration data is submitted, then an account exists, the acceptance record (version, time) is stored, and the welcome screen is shown; invalid data produces field-specific errors with 0 accounts created. | F-ACC-01/04/05 |
| AC-ACC-02 | Recovery | Given registered and unregistered addresses, when recovery is requested for each, then responses are identical in content and (±100 ms median) timing. | F-ACC-03 |
| AC-ACC-03 | Throttling | Given `[LOGIN_MAX_FAILS]` failures, when another attempt is made inside the window, then it is rejected/delayed and the response does not reveal if the account exists. | S-AUTH-03 |
| AC-GDE-01 | Guide | Given the guide, then the ten steps appear in the specified order with the three required choices; reachable from the five entry points of F-GDE-03 (inspection checklist 100 %). | F-GDE-01…04 |
| AC-IMP-01 | Valid import | Given RD-01, when uploaded, then Import reaches Completed, exactly one Snapshot exists, counts equal the file's distinct valid usernames, and the summary shows duplicates/invalid counts. | F-IMP-06/13/16, F-SNP-01, F-PRS-15 |
| AC-IMP-02 | Multi-file | Given RD-02, then the Followers set equals the union of the three files with no duplicates. | F-PRS-01/07 |
| AC-IMP-03 | Large | Given RD-03, then Completed within NF-PERF-02 and list pages meet NF-PERF-04. | NF-PERF-02/04 |
| AC-IMP-04 | Duplicates/invalid | Given RD-04 → duplicates removed and reported; given RD-05 at 1 % → Completed with invalid count; at 60 % → Failed "unsupported structure" (threshold `[MAX_INVALID_PCT]`). | F-PRS-06/07 |
| AC-IMP-05 | Wrong content | RD-06 → "HTML format" message; RD-19 → "not a valid ZIP"; RD-11/12 → "incomplete export" naming the missing list; RD-20 → "too large" before transfer begins. Each leaves prior data unchanged. | F-IMP-03/09, F-PRS-08/10, F-IMP-15/16 |
| AC-IMP-06 | Hostile archives | RD-07…RD-10 → Failed with generic unsafe/unsupported message; no file written outside processing scope; service p95 latency for other Users degrades < 10 % during the test; security event logged. | F-IMP-10…12, S-UPL-01…04 |
| AC-IMP-07 | Atomicity | Given a fault injected at every processing step, then after recovery either one complete Snapshot exists or none, and earlier Snapshots are byte-for-byte unchanged; 0 stuck Imports beyond NF-RLB-03. | F-IMP-16/17, NF-RLB-03/04 |
| AC-IMP-08 | Interrupted upload | Given network loss at 50 %, when connectivity returns and the User retries, then a Completed Import results without the User re-requesting from Instagram. | F-IMP-05 |
| AC-IMP-09 | Concurrency | Given an Import in progress, when a second is started for the same Tracked Account, then it is refused with a message; for different Tracked Accounts it is allowed. | F-IMP-07 |
| AC-IMP-10 | Cancel | Given upload or processing, when cancelled, then status is Cancelled and no Snapshot or list data exists for it. | F-IMP-14/18 |
| AC-SNP-01 | Order | Given RD-16, then the older Snapshot is placed before the newer; the newer's Previous is the older; counts match NF-ACY-01. | F-SNP-05/09 |
| AC-SNP-02 | Identical | Given RD-15, then no new Snapshot; status "Completed – no changes". | F-SNP-06 |
| AC-SNP-03 | Anomaly | Given RD-13, then Import pauses at Awaiting confirmation showing old/new counts; confirm → Snapshot; decline or TTL → Discarded and no data change. | F-SNP-08 |
| AC-SNP-04 | Different account | Given RD-18 (where detectable), then a warning with reassign/cancel; no silent mixing. | F-SNP-07 |
| AC-REL-01 | Categories | Given the §2.5 example Snapshots, lists equal NFB={d}, YDFB={b}, M={c,e}; each displayed count equals its row count. | F-REL-01…03, NF-ACY-03 |
| AC-REL-02 | Search | Given RD-03 and any 3-letter query, results contain exactly the case-insensitive substring matches; update ≤ 300 ms p95. | F-REL-05, NF-PERF-06 |
| AC-REL-03 | Open profile | Given Instagram installed / not installed, then the profile opens in the app / browser respectively; the address is derived only from the validated username/link. | F-REL-06 |
| AC-REL-04 | No profile data | Given any list row, then only username (+ date if present) is displayed; no avatar or name placeholders. | F-REL-04 |
| AC-REL-05 | Ignore | Given an ignored account, then it is absent from NFB list and count, present in Ignored view; Snapshot data unchanged; un-ignore restores. | F-REL-09 |
| AC-CMP-01 | Comparison | Given RD-14, results equal the §2.5 worked example exactly, including net-zero mutual with two member changes. | F-CMP-01…05, NF-ACY-01 |
| AC-CMP-02 | Notice | Given any view/export of Followers No Longer Present, then the BR-12 notice is present, and the word "unfollowed" is not used for the category (text scan). | F-CMP-02, BR-28 |
| AC-CMP-03 | Single snapshot | Given exactly one Snapshot, then comparison areas show the explanatory state, not zeros. | F-CMP-07 |
| AC-CMP-04 | Deterministic | Given the same two Snapshots, 100 repeated requests → identical results. | F-CMP-08 |
| AC-CMP-05 | Consistency after change | Given Snapshots S1,S2,S3 and S2 deleted (or S2 inserted late), then displayed comparisons match a recomputation from the remaining Snapshots. | F-SNP-09 |
| AC-DSH-01 | Dashboard | Given Snapshots from RD-14, the seven metrics equal §2.5 values; with no Snapshot, empty state and no numbers; text scan finds no hard-coded sample values. | F-DSH-01…03 |
| AC-DSH-02 | Import button | Given a 360 dp-wide screen, "Import updated data" is visible without scrolling. | F-DSH-05 |
| AC-DSH-03 | Staleness | Given latest Snapshot older than `[STALE_DAYS]`, then a staleness indicator shows the date. | F-DSH-07 |
| AC-HIS-01 | Limits | Given a Free User with more Snapshots than `[FREE_HISTORY_LIMIT]`, then requests beyond it are denied server-side with an upgrade prompt, even when the request bypasses the UI; Premium succeeds. | F-HIS-04/06, F-PLN-05 |
| AC-IMM-01 | Import list/status | Given Imports in each state, then list shows date, status, counts; open status changes appear within `[STATUS_LAG_SECONDS]`. | F-IMM-01/02 |
| AC-IMM-02 | Retry | Given a Failed Import, then retry leads to Completed (when the cause is fixed) without re-doing the Instagram export. | F-IMM-03 |
| AC-SUB-01 | Purchase | Given a verified purchase, Entitlement is on ≤ `[ENTITLEMENT_SYNC_MIN]` min; given a forged/replayed token, Entitlement stays off and an audit event is logged. | F-SUB-03/05, S-BIL-01 |
| AC-SUB-02 | Lifecycle | For each state of F-SUB-04, the Entitlement and displayed status equal the approved mapping; data count unchanged before/after lapse. | F-SUB-04/08 |
| AC-SUB-03 | Restore | Given reinstall, restore yields the same Entitlement. | F-SUB-06 |
| AC-SUB-04 | No fake billing | Given production build, no code path grants Entitlement without verification (code review + test). | F-SUB-01, BR-11 |
| AC-DEL-01 | Delete import | Given a deletion confirmed, then the data is immediately inaccessible (API and UI), and absent from live storage ≤ `[DELETE_LIVE_DAYS]` days, backups ≤ `[DELETE_BACKUP_DAYS]` days (audit evidence). | F-DEL-01/03 |
| AC-DEL-02 | Account deletion | Given account deletion, then re-auth required; subscription warning shown; all User data inaccessible; tokens revoked; deletion also possible via out-of-app route. | F-DEL-02/05, F-SUB-11, S-AUTH-04 |
| AC-DEL-03 | Failure handling | Given an injected deletion failure, then it is retried and the status is "in progress", never "complete". | F-DEL-04 |
| AC-PRV-01 | Privacy centre | Given the privacy centre, then each stored category and retention value equals the approved retention table (§7.3) — inspection 100 %. | F-PRV-01 |
| AC-ISO-01 | Isolation | Given Users A and B, then for every data-returning operation, A's attempts on B's object IDs return not-found equivalents; 0 leaks (automated suite covers 100 % of operations). | S-ISO-01…03 |
| AC-SEC-01 | No Instagram credentials | Given the full app and API surface, then none collects Instagram credentials (inspection + traffic review). | S-AUTH-01 |
| AC-SEC-02 | Logs | Given a log/crash/analytics sample after the RD-03 import, then it contains 0 usernames from the file, tokens or credentials (automated scan). | S-LOG-01 |
| AC-NFR-01 | Usability | NF-USE-01 session protocol with ≥ 10 participants. | NF-USE-01 |
| AC-NFR-02 | Accessibility | TalkBack walkthrough of core flows + automated contrast/touch-target checks; 0 blocker issues. | NF-A11Y-01 |

---

## 12. Parameter register (proposed values — all require owner approval)

| Parameter | Proposed value | Depends on |
|---|---|---|
| `MAX_UPLOAD_BYTES` | 100 MB | Q-13 |
| `MAX_UNCOMPRESSED_BYTES` | 1 GB | Q-13 |
| `MAX_ENTRY_BYTES` | 256 MB | Q-13 |
| `MAX_ENTRIES` | 5,000 | Q-13 |
| `MAX_RATIO` | 100 : 1 | — |
| `MAX_JSON_DEPTH` | 32 | — |
| `USERNAME_PATTERN` | 1–30 chars `[a-z0-9._]` after normalisation | Q-9, VERIFY |
| `MAX_INVALID_PCT` | 5 % per list | Q-29 |
| `ANOMALY_PCT` | 30 % decrease | Q-5/UX |
| `CONFIRM_TTL` | 24 h | — |
| `STALE_DAYS` | 30 | — |
| `LONG_GAP_DAYS` | 90 | — |
| `MAX_IMPORTS_PER_DAY` | 10 per User | Q-33 |
| `MAX_TRACKED_ACCOUNTS` | Free 1 · Premium undecided | Q-4, Q-5 |
| `FREE_HISTORY_LIMIT` / `PREMIUM_HISTORY_LIMIT` | undecided (unit and value) | Q-5, Q-26 |
| `ZIP_RETAIN_HOURS` | 0 (delete at end of processing) | Q-6, Q-10 |
| `FAILED_META_DAYS` | 90 | Q-6 |
| `DELETE_LIVE_DAYS` | 7 | Q-6 |
| `DELETE_BACKUP_DAYS` | 35 | Q-6 |
| `LAPSE_RETENTION_DAYS` | 90 | Q-27 |
| `AUDIT_RETAIN_DAYS` | undecided | Q-37 |
| `ENTITLEMENT_SYNC_MIN` | 5 (p95) | — |
| `STATUS_LAG_SECONDS` | 5 | — |
| `SESSION_MAX_AGE` / `ACCESS_TTL_MIN` | undecided / 15 | Q-1 |
| `LOGIN_MAX_FAILS` / `LOGIN_WINDOW_MIN` | 5 / 15 | — |
| `MIN_AGE` | 13 (Instagram minimum; app minimum undecided) | Q-14 |
| `REMINDER_DAYS` | 30 | Q-8 |
| `CORPUS_MIN` | 30 real exports | Q-2 |
| `LAUNCH_LOAD` | see NF-SCL-01 | Q-13 |
| `LAUNCH_LANGS`, `MIN_ANDROID` | undecided | Q-19, Q-20 |

---

## 13. External dependencies (carried from PUA §18; **none verified**)

| Dependency | Requirements affected | Verification needed |
|---|---|---|
| Instagram "Download your information" | F-GDE, F-PRS, F-SNP-07, F-PRS-14, C-10/C-11 | Real exports (Q-2); current menu names; file/field layout; presence of export date; processing time; whether "All time" governs the lists |
| Meta terms/trademark | S-CMP-04/05, F-GDE-08 | Counsel |
| Google Play policies | S-CMP-01/02, F-DEL-05, F-SUB, C-07 | Current policy text at submission |
| Google Play Billing | F-SUB-*, S-BIL-01 | Subscription states, notification mechanism, grace/hold behaviour |
| Hosting/Infrastructure | S-CRY-02, S-CMP-06, NF-RLB-01, NF-DUR-01 | Q-18 |
| Identity provider (if any) | F-ACC-01 | Q-1 |
| Notification provider (if any) | F-NTF | Q-8 |
| Privacy laws | S-CMP-03, F-DEL-03/07 | Q-12 |

---

## 14. Conflicts, ambiguities, dependencies and missing decisions

Summarised here; full detail in §15 (review) and the [open questions register](open-questions-register.md).

- **Conflicts:** RV-01 retry vs. discarding the ZIP; RV-02 BR-05 vs. confirmation hold; RV-03 limited history vs. retention vs. deletion; RV-04 "free: limited comparisons" vs. "new/lost" allocation.
- **Blocking decisions for the architecture phase (14):** Q-1, Q-2, Q-3, Q-4, Q-5, Q-6, Q-10, Q-12, Q-13, Q-18, Q-25, Q-26, Q-27, Q-40 (the eight Step 1 blockers plus Q-10, Q-12, Q-25, Q-26, Q-27, Q-40).
- **Order of dependencies:** Q-4 → F-SNP-03/04, F-DSH-08, F-PLN; Q-6 → F-DEL-03, retention table, F-PRV-01; Q-5/Q-26 → F-PLN-03/04, F-HIS-04/05; Q-2 → F-PRS-*, NF-ACY-02, all VERIFY items.

---

## 15. Independent requirements review

Performed against this SRS as an independent reviewer. Severity: **H** blocks sound architecture; **M** affects design of a feature; **L** clarification.

### 15.1 Contradictions and tensions

| ID | Sev | Finding | Resolution proposed |
|---|---|---|---|
| RV-01 | H | **Retry vs. privacy minimisation.** P-0001 requires "Retry failed imports" (§5) while the privacy goal and assumption A-11 delete the ZIP after processing. Retry without re-upload requires keeping the file. | Q-10. SRS F-IMM-03 fixes the *outcome* only (no repeat of the Instagram export). |
| RV-02 | M | **BR-05 vs. size-anomaly hold (F-SNP-08).** A paused Import means holding unconfirmed data of a not-yet-committed Snapshot, which touches minimisation and requires a new state not in Step 1. | Owner must approve the state and TTL, or drop F-SNP-08 in favour of a post-commit warning. |
| RV-03 | H | **Limited history vs. retention vs. deletion.** "Limited historical comparisons" (free) is undefined; if it means *storage* limits, old data must be deleted (conflicts with BR-23 "never delete on lapse"); if it means *viewing* limits, storage grows unbounded for free users (cost, privacy). | Q-5, Q-26, Q-27. |
| RV-04 | M | **Free-tier allocation ambiguity.** P-0001 §7 lists Free as "basic follower analytics, NFB, YDFB, mutual, limited historical comparisons" and Premium as "advanced history…", but New/Lost followers (P-0001 §3 D–E) and the dashboard's "new"/"no longer present" cards are not assigned. | Q-26. |
| RV-05 | M | **Step 1 state diagram omission.** Step 1 §13.2 lists `Cancelled` but its §15.1 diagram does not. Corrected here (§6.1) — noted in [change history](change-history.md). | Informational. |
| RV-06 | L | **P-0001 "Compare different snapshots" vs. free limits.** Any pair comparison conflicts with "limited" for Free. | Parameterised by F-HIS-04. |

### 15.2 Missing requirements found (added as NEW, awaiting approval)
Terms/Privacy acceptance record (F-ACC-05); age gate (F-ACC-06); one active import per Tracked Account (F-IMP-07); import rate limiting (F-IMP-08); Export Date determination (F-PRS-14); Tracked Account concept (F-SNP-03/04); size-anomaly confirmation (F-SNP-08); out-of-app deletion route (F-DEL-05); deletion time limits (F-DEL-03); subscription–account association and account-deletion interplay (F-SUB-10/11); unsupported-format report (F-SUP-02); pen-test and vulnerability scan (S-VUL-01); log/crash redaction (S-LOG-01); observability and alerting (NF-OBS); long-gap notice (F-CMP-11). Also **not** specified by anyone yet: customer-support process, legal entity/tax (Q-17), data-subject request handling (Q-35), incident/breach response (Q-42).

### 15.3 Unmeasurable or weakly measurable source statements
P-0001's "premium-quality", "smooth navigation", "fast data processing", "consistent UI", "commercial readiness" had no numbers. Measurable proxies are proposed in §8 (all NEW). "Commercial readiness" is **not** operationalised; suggest defining a release-readiness checklist (store compliance, legal, billing, support) — Q-25.

### 15.4 Requirements needing external verification
All **VERIFY** items: export layout and fields; export date availability; menu names; whether "All time" filters follower lists; export generation time; HTML vs JSON detection; Play Billing states and notifications; Play account-deletion web requirement; Play policy on this app category; Meta trademark rules; ANR/crash thresholds.

### 15.5 Requirements likely to cause architecture problems if left unresolved

| ID | Concern | Linked requirements |
|---|---|---|
| RV-10 | **Multi-account decision late** forces data-ownership rework. SRS already scopes everything by Tracked Account; Q-4 still decides limits and UX. | F-SNP-03/04 |
| RV-11 | **Out-of-order insertion and deletion** change "Previous" relationships; results must stay consistent without prescribing storage. | F-SNP-05/09, F-IMM-04 |
| RV-12 | **Very large lists** (≥ 1 M) in lists/search/diff on a phone and in a processing step. | NF-PERF-03/05, NF-SCL-03 |
| RV-13 | **Retention enforcement per plan** (+ lapse handling) implies time-based and plan-dependent behaviour on stored data. | F-HIS-04, F-SUB-08 |
| RV-14 | **Deletion completeness**, including backups and derived data, with time limits. | F-DEL-03, S-CMP |
| RV-15 | **Parser evolution:** if ZIPs are discarded, old Imports cannot be re-parsed when a bug is fixed; if retained, privacy cost. | Q-10, NF-MNT-01 |
| RV-16 | **Long-wait asynchronous processing** with the user absent; needs well-defined status and recovery. | F-IMP-13, NF-RLB-03 |
| RV-17 | **Entitlement while offline / store events delayed**; server is authority (F-PLN-05) but device must show something. | Q-21, F-SUB-05 |
| RV-18 | **Best-effort account matching** is inherently unreliable; requirement must not be over-promised. | F-SNP-07 |
| RV-19 | **Time source:** Export Date may be unavailable; fallback to upload time harms ordering. | F-PRS-14 |
| RV-20 | **Notification infrastructure** is conditional; designing around it vs. without it changes the status mechanism. | F-NTF, F-IMM-02 |
| RV-21 | **Abuse and cost**: unlimited Imports of large files by free users. | F-IMP-08, S-UPL-04 |
| RV-22 | **Back-office** scope (deletion, support) can introduce a privileged-access path conflicting with isolation. | S-ISO-05, Q-22 |

### 15.6 Reviewer's conclusion
The SRS is internally consistent **given its stated open items**. It is a sound *draft baseline* but not yet an *approved* baseline. 221 uniquely identified requirements are specified (140 functional, 36 non-functional, 32 security/privacy/compliance, 13 constraints — see the traceability matrix) together with 30 business rules; roughly one third carry a **PEND** or **VERIFY** flag. The three decisions with greatest architectural leverage are Q-4 (accounts), Q-6/Q-10 (retention and file retention) and Q-5/Q-26 (plan limits).

---

## 16. Approval

| Role | Name | Decision | Date |
|---|---|---|---|
| Product owner | — | pending | — |

Approval means: (1) all **CONF/DER** items accepted; (2) each **REC/NEW** item approved, amended or rejected (a checklist is in the [open questions register](open-questions-register.md) §3); (3) answers or accepted defaults given for blocking questions. Only then does this SRS become v1.0 and the baseline for the architecture phase.
