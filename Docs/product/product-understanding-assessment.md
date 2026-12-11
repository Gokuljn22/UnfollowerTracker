# Product Understanding Assessment — Instagram Unfollowers Tracker

- **Document type:** Step 1 — Product Understanding & Discovery
- **Date:** 2026-12-10 · **Time zone:** Asia/Kolkata (IST)
- **Prepared for:** the Technical Architect who will design the system in Step 2
- **Scope of this document:** product only. It does **not** choose or endorse any technical architecture, folder layout or technology.
- **Sources inspected:** `Docs/prompt-history/P-0001.md` (the only product-requirements source, verbatim), `Docs/development/status.md`, `Docs/security/overview.md`, `Docs/README.md`, and the existing architecture docs/ADRs 0001–0008 (read for context only; see §2.3).

## 0. How to read this document

Every statement is tagged so confirmed facts are never confused with guesses.

| Tag | Meaning |
|---|---|
| **[C]** | **Confirmed** — stated by the product owner in P-0001 (or later explicit owner answer). |
| **[A]** | **Assumption** — reasonable inference, *not* confirmed. Must be validated before it is relied on. |
| **[R]** | **Recommendation** — my proposal; becomes a requirement only if the owner approves. |
| **[Q]** | **Unresolved question** — needs an owner decision or external verification. Indexed in §20. |
| **[V]** | **Needs verification** against real Instagram exports / current platform policy. No sample exports exist in the repository. |

IDs: `FR-` functional, `NFR-` non-functional, `BR-` business rule, `UC-` use case, `EC-` edge case, `ERR-` failure scenario, `Q-` question, `R-` risk.

---

## 1. Executive summary

The product is a **commercial, Android-first mobile app** that lets an Instagram user understand their follower/following relationships by **uploading the ZIP produced by Instagram's official "Download your information"** feature. The app reads the followers/following files, computes who does not follow back, who the user does not follow back, mutual accounts, and — across successive uploads — who is new or gone. It never asks for an Instagram password and never scrapes. A free tier plus a planned premium tier (subscription) is intended.

The central product truth that shapes everything: **the app has no live connection to Instagram.** All data is a point-in-time file the user must manually produce and upload. Every number is therefore only as fresh as the user's last export, and many "nice" features users expect from competitors (avatars, "who unfollowed you right now", notifications of unfollows) are **not achievable** under the confirmed constraints. Managing that expectation gap is the product's biggest design challenge.

**Readiness verdict (detail in §21):** core product intent is clear and sufficient to start architecture *for the MVP core*, but several owner decisions and one factual validation (real export samples) are outstanding. See §21.

---

## 2. Context and current project state

### 2.1 What exists
- One requirements document: the original prompt P-0001 **[C]**.
- Design documentation, ADRs 0001–0008, and an **empty** folder scaffold. No application code, schema, API or tests.

### 2.2 Previously stated, still-unanswered owner questions (from `status.md`)
Authentication methods; availability of real anonymized export samples; hosting provider; multi-account in MVP vs premium; approval of ADRs. These carry forward into §20.

### 2.3 Note on pre-existing architecture material
The repository already contains architecture ADRs (all *Proposed*, none approved). Per the Step-1 instructions I **did not rely on them or evaluate them**; they are treated as out of scope and unapproved. Where they embed product assumptions (e.g. snapshot retention counts, push notifications) I list those as questions here, not as decisions.

### 2.4 Case-sensitivity note
The documentation folder is named `Docs` (capital D); the task and earlier prompts say `docs`. This assessment is placed in the existing `Docs` folder. Renaming is already a pending owner item (status.md).

---

## 3. Product vision

**[C]** A modern, premium-quality, commercially publishable Android app that helps Instagram users understand their follower and following relationships, simply and privately, using only data the user exports from Instagram themselves.

**[R]** Vision statement for alignment: *"The most trustworthy and clearest way to see who isn't following you back — without ever handing over your Instagram login."* Trust and privacy are the differentiator against the many unfollower apps that demand credentials or are scams.

## 4. Business objectives

| # | Objective | Status |
|---|---|---|
| BO-1 | Publish a polished product on Google Play | **[C]** |
| BO-2 | Generate revenue through a freemium model with a premium subscription | **[C]** (plans/prices **[Q]**) |
| BO-3 | Be a safe, privacy-respecting alternative to credential-based unfollower apps | **[C]** (privacy), positioning **[R]** |
| BO-4 | Achieve high accuracy and reliability of comparisons | **[C]** |
| BO-5 | Design for scale ("scalability" listed as quality goal) | **[C]**; target volumes **[Q]** |
| BO-6 | Success metrics (installs, import-completion rate, free→premium conversion, retention) | **[Q]** none defined. **[R]** adopt: activation = first successful import; D30 re-import rate; conversion rate. |

## 5. Product scope and boundaries

### 5.1 In scope — confirmed **[C]**
Registration/login; guided instructions for obtaining the export; ZIP upload and validation; extraction of follower/following usernames; categories (not following back, you don't follow back, mutual); snapshot comparison (new/lost followers, following changes); history; dashboard; import management (list, status, retry, compare, delete, refresh); free vs premium split; privacy controls incl. data deletion; Android app + ASP.NET Core Web API backend.

### 5.2 Explicitly out of scope — confirmed **[C]**
- Asking for or storing an Instagram password.
- Unauthorized scraping of Instagram.
- Processing any data other than user-provided exports.
- **Fake payment functionality** (billing must be real or absent; planned for proper integration later).

### 5.3 Out of scope — assumed **[A]** (confirm)
iOS app; web app; tablet-specific UX; support for other social networks; acting on Instagram on the user's behalf (e.g. one-tap unfollow inside our app — not possible without Instagram API access); analyzing *other* people's accounts; content analytics (posts, likes, reach); team/agency features.

### 5.4 Boundary risks
- **[Q]** The pasted requirement says "Android application" in the title but the future may include iOS; the product decision affects store policy and billing rules.
- "Available profile information" for each account (§A of P-0001) is bounded by what the export contains — see §12.

---

## 6. Target users

| Persona | Description | Needs | Source |
|---|---|---|---|
| **P1 Casual user** | Personal Instagram user, 200–2,000 follows | Quick answer: who doesn't follow me back | **[A]** |
| **P2 Growth-minded creator / small business** | Tracks follower health regularly | History, trends, change reports, premium analytics | **[A]** (premium list implies it) |
| **P3 Privacy-conscious user** | Distrusts apps asking for credentials | Proof of no-password, deletion, clear retention | **[C]** (privacy emphasis) |
| **P4 Heavy account (100k+)** | Large audiences | Performance with very large files | **[A]** (scalability goal) |
| **P5 Multi-account user** | Manages several accounts | Switch accounts | **[Q]** |

**[A]** Primary markets, languages and age profile are unspecified. **[Q-14]** Minimum age: Instagram requires 13+; the app must set its own age gate and Play "Families"/child-data posture.

## 7. User roles and permissions

**[C]** Only the end user is described. Everything is "per-user private" — no user may see another's data.

| Role | Status | Permissions |
|---|---|---|
| Anonymous visitor | **[A]** | See onboarding/welcome (if shown before login — **[Q]**), register, log in |
| Registered user (Free) | **[C]** | Import, view basic analytics, manage/delete own data, subscribe |
| Registered user (Premium) | **[C]** | All free + advanced analytics, extended comparisons, detailed reports |
| Support / Admin | **[Q]** not mentioned | **[R]** minimum back-office to handle deletion requests, subscription issues; must *not* be able to browse users' follower lists by default |
| System (background) | **[A]** | Processes imports, expires data |

## 8. Product-level glossary

- **Export** — the ZIP downloaded from Instagram.
- **Snapshot** — the normalized followers list + following list extracted from one export, as of that export's date.
- **Import** — one upload attempt and its processing outcome (success/failed). A successful import yields one snapshot.
- **Follower** — account that follows the user. **Following** — account the user follows.
- **Mutual** = in both lists. **Not following back** = following ∧ ¬follower. **You don't follow back** = follower ∧ ¬following.
- **Lost follower** — present in the previous snapshot's followers, absent in the current. **Not equal to "unfollowed"** (§10 BR-12).

---

## 9. User journeys

### 9.1 Primary journey — first-time user (from P-0001 §6) **[C]**

```mermaid
journey
  title First-time user
  section Onboarding
    Open app: 4: User
    Register or log in: 3: User
    See welcome / how it works: 5: User
  section Obtain data (outside our app)
    Follow guided steps in Instagram: 2: User
    Request export (JSON, followers & following, all time): 2: User
    Wait for Instagram to prepare the file: 1: User
    Download ZIP: 3: User
  section Import
    Upload ZIP to our app: 4: User
    Watch progress and processing: 4: User, System
  section Value
    View dashboard: 5: User
    Explore categories: 5: User
```

```mermaid
flowchart TD
  A[Open app] --> B{Has account?}
  B -- No --> C[Register]
  B -- Yes --> D[Log in]
  C --> E[Welcome: what the app does + privacy promise]
  D --> F{Has any successful import?}
  E --> G[Guided steps: download Instagram data]
  F -- No --> G
  F -- Yes --> H[Dashboard]
  G --> I[User leaves app, requests export in Instagram]
  I --> J[Instagram prepares export — minutes to days]
  J --> K[User downloads ZIP]
  K --> L[Return to app, choose ZIP]
  L --> M[Upload with progress]
  M --> N[Validate and process]
  N -- success --> H
  N -- failure --> O[Clear error + retry / re-guide]
  O --> G
  H --> P[Explore: Not following back / Mutual / ...]
```

Key insight: the user **leaves the app mid-journey** for an indeterminate time (Instagram says the export can take from minutes to days **[V]**). The app must make resuming easy and must not look "stuck". **[R]** a "waiting for my export" state with an optional reminder.

### 9.2 Returning user — refresh data **[C]**
Dashboard → "Import updated data" → guided reminder (steps) → upload new ZIP → processing → dashboard now shows changes vs previous snapshot.

```mermaid
flowchart LR
  D[Dashboard] --> I[Import updated data]
  I --> U[Upload ZIP]
  U --> V{Valid & newer than last snapshot?}
  V -- Yes --> P[Process] --> C[Compare with previous snapshot] --> S[Show new/lost, changes]
  V -- Same or older --> W[Warn: not newer. Ask: store as history? ]
  V -- Invalid --> E[Error, previous data untouched]
```

### 9.3 Import management journey **[C]**
List imports (date, status) → open one → compare two snapshots → retry failed → delete one/all.

### 9.4 Free-to-premium journey **[A on mechanics]**
User hits a limit (older comparison, advanced report) → sees what Premium unlocks (without misleading numbers) → purchases via platform billing → entitlement active → feature unlocks. Downgrade/expiry → premium features lock but **user data is kept** **[R]**.

### 9.5 Data deletion journey **[C]**
Settings → delete an import / all imported data / (**[R]**) delete account → confirmation with plain-language consequences → confirmation of completion.

### 9.6 Failure journey (invalid file) — see §17.

---

## 10. Business rules

| ID | Rule | Status |
|---|---|---|
| BR-1 | The app never requests, receives or stores an Instagram password. | **[C]** |
| BR-2 | Only user-provided official exports are processed; no unauthorized scraping. | **[C]** |
| BR-3 | A user can never see another user's data. | **[C]** |
| BR-4 | Uploaded ZIPs are validated; malicious archives are rejected. | **[C]** |
| BR-5 | An incomplete or invalid import **must not** replace previously successful data. | **[C]** |
| BR-6 | Dashboard numbers come only from real imported data (never sample/placeholder values). Before any import: empty state, not fake numbers. | **[C]** |
| BR-7 | Usernames are normalized and validated; duplicate records removed before analysis. | **[C]**; exact normalization **[Q-9]** |
| BR-8 | Multiple follower JSON files in one export are combined (Instagram splits large lists). | **[C]** |
| BR-9 | Users can delete their imported data. | **[C]** |
| BR-10 | Storage and retention practices are clearly communicated to the user. | **[C]**; the actual policy **[Q-6]** |
| BR-11 | Real billing only; no fake payment flow. | **[C]** |
| BR-12 | "Lost follower" UI must explain that disappearing does not necessarily mean the person manually unfollowed (could be deactivation, suspension, rename, block, account deleted/private change, data-scope differences). | **[C]** |
| BR-13 | Free plan: basic analytics, not-following-back, you-don't-follow-back, mutual, **limited** historical comparisons. Premium: advanced history, extended comparisons, detailed change reports, advanced analytics, additional insights. | **[C]** direction; **exact limits [Q-5]** |
| BR-14 | Comparisons are between **snapshots**, ordered by the *export's* date, not upload date. | **[R]** — otherwise out-of-order uploads produce false "new/lost" results |
| BR-15 | A new snapshot is created only from a fully successful import; one export = one snapshot. | **[A]** (follows from BR-5) |
| BR-16 | Plan limits are enforced authoritatively server-side; the client only reflects them. | **[R]** |
| BR-17 | Re-uploading the identical export must not create duplicate history. | **[R]** |
| BR-18 | Exports belong to one Instagram account; the app must detect when an upload belongs to a *different* account than prior imports and not silently mix them. | **[R]** (see Q-4) |

---

## 11. Functional requirements

Priority is **[R]** unless stated (MoSCoW proposal). Source column shows P-0001 section.

### 11.1 Account and access
| ID | Requirement | Source | Priority |
|---|---|---|---|
| FR-A1 | Register and log in; methods unspecified | **[C]** (exists) / methods **[Q-1]** | Must |
| FR-A2 | Sign out; session persistence on device | **[A]** | Must |
| FR-A3 | Password reset / account recovery (if password-based) | **[A]** | Must |
| FR-A4 | Delete account and all associated data | **[R]** (implied by privacy + Play policy requires in-app account deletion for apps with account creation **[V]**) | Must |
| FR-A5 | Welcome screen explaining the app | **[C]** | Must |

### 11.2 Guided export instructions
| ID | Requirement | Source | Priority |
|---|---|---|---|
| FR-G1 | Show the 10-step guide (Open Instagram → Accounts Center → Your information and permissions → Download your information → Some of your information → Followers and following → All time → JSON → Download ZIP → return and upload) | **[C]** | Must |
| FR-G2 | Guide must state correct format choices (JSON, not HTML; date range All time) | **[C]** | Must |
| FR-G3 | Provide an action to open Instagram | **[R]** | Should |
| FR-G4 | Keep guide text updatable without a new app release, because Instagram changes menus often | **[R]** | Should |
| FR-G5 | Screenshots/illustrations in the guide | **[R]** (Instagram UI imagery may carry IP concerns **[Q]**) | Could |
| FR-G6 | Guide accessible later from Settings/Help and from the import screen | **[R]** | Must |

### 11.3 Import and processing
| ID | Requirement | Source | Priority |
|---|---|---|---|
| FR-I1 | Choose a ZIP from device storage and upload with visible progress | **[C]** | Must |
| FR-I2 | Validate the file (is a ZIP, size, structure, expected content) | **[C]** | Must |
| FR-I3 | Read archive, identify followers and following JSON files | **[C]** | Must |
| FR-I4 | Support multiple follower files (e.g. `followers_1`, `followers_2`…) | **[C]** | Must |
| FR-I5 | Tolerate export-structure variations (folder layout, key names, locale/format differences) | **[C]** "variations"; which ones **[V]** | Must |
| FR-I6 | Extract usernames; normalize; validate; deduplicate | **[C]** | Must |
| FR-I7 | Process automatically after upload; show status | **[C]** | Must |
| FR-I8 | Never replace previous good data with a failed/incomplete import | **[C]** | Must |
| FR-I9 | Handle a ZIP that contains only followers or only following (partial export) | **[A]** | Must |
| FR-I10 | Detect and read the export's own timestamp/date to order snapshots | **[R]** | Must |
| FR-I11 | Resume or retry after a connection loss mid-upload (no need to re-pick file when possible) | **[R]** | Should |
| FR-I12 | Accept the file via Android "share to"/"open with" from the Downloads/Files app | **[R]** | Should |
| FR-I13 | Cancel an in-progress upload/processing | **[R]** | Should |

### 11.4 Relationship categories
| ID | Requirement | Source | Priority |
|---|---|---|---|
| FR-R1 | **Not following back**: I follow them, they don't follow me. Show username, available profile information, search, profile-opening action | **[C]** | Must |
| FR-R2 | **You don't follow back**: they follow me, I don't follow them | **[C]** | Must (free) |
| FR-R3 | **Mutual followers** | **[C]** | Must (free) |
| FR-R4 | **New followers**: in current followers, not in previous | **[C]** | Must |
| FR-R5 | **Lost followers**: in previous, not in current; with explanation (BR-12) | **[C]** | Must |
| FR-R6 | **Following changes**: newly followed, no longer followed | **[C]** | Must |
| FR-R7 | Search within every list | **[C]** for FR-R1, **[R]** extend to all lists | Must |
| FR-R8 | Open the account's profile in Instagram (app if installed, else browser) | **[C]** "profile-opening action" | Must |
| FR-R9 | Sort and filter lists (A–Z, date followed where available) | **[R]** | Should |
| FR-R10 | Handle very large lists smoothly (no UI freeze) | **[C]** (performance) | Must |
| FR-R11 | Ignore/whitelist list: exclude chosen accounts (e.g. celebrities, brands) from "not following back" | **[R]** (common competitive feature) | Should |
| FR-R12 | Show the relevant date info the export provides (timestamp of follow) | **[A]** [V] | Should |
| FR-R13 | Export/share a list (CSV/text) | **[R]** | Could (premium candidate) |

### 11.5 Dashboard
| ID | Requirement | Source | Priority |
|---|---|---|---|
| FR-D1 | Show total followers, total following, mutual, not following back, you don't follow back, new followers, followers no longer present | **[C]** | Must |
| FR-D2 | Summary cards, charts, recent activity, clear visual indicators | **[C]** | Must |
| FR-D3 | Prominent "Import updated data" button | **[C]** | Must |
| FR-D4 | All numbers from real data; empty state if none | **[C]** | Must |
| FR-D5 | Show "data as of <export date>" and staleness indicator | **[R]** | Must |
| FR-D6 | Tapping a card opens the matching list | **[R]** | Must |
| FR-D7 | With only one snapshot, "new/lost" cards show a meaningful empty state ("import again later to see changes") — not zero | **[R]** | Must |

### 11.6 History and comparison
| ID | Requirement | Source | Priority |
|---|---|---|---|
| FR-H1 | Retain history of imports | **[C]** | Must |
| FR-H2 | Per comparison show previous/current follower count, previous/current following count, new followers, followers no longer present, change in mutual | **[C]** | Must |
| FR-H3 | Compare *any* two snapshots (subject to plan) | **[C]** "Compare different snapshots" | Must |
| FR-H4 | Free users limited; premium extended — limits TBD | **[C]**/**[Q-5]** | Must |
| FR-H5 | Trend charts over time | **[A]** (implied by "historical analytics", "charts") | Should |
| FR-H6 | "Detailed follower change reports" (premium) | **[C]** named, content undefined **[Q-5]** | Should |

### 11.7 Import management
| ID | Requirement | Source | Priority |
|---|---|---|---|
| FR-M1 | Upload new ZIP | **[C]** | Must |
| FR-M2 | List previous imports with dates | **[C]** | Must |
| FR-M3 | Show processing status (e.g. uploading, processing, completed, failed) | **[C]** | Must |
| FR-M4 | Retry failed imports | **[C]** | Must — **[Q-10]**: can a retry happen without re-uploading? Depends on whether the file is kept (conflicts with privacy minimization) |
| FR-M5 | Compare snapshots | **[C]** | Must |
| FR-M6 | Delete import data (single, all) | **[C]** | Must |
| FR-M7 | Refresh analytics by importing newer data | **[C]** | Must |
| FR-M8 | Deleting a snapshot recalculates comparisons that depended on it | **[R]** (needs rule: what do "new/lost" mean after a middle snapshot is deleted?) **[Q-11]** | Must |

### 11.8 Subscription / monetization
| ID | Requirement | Source | Priority |
|---|---|---|---|
| FR-S1 | Free and Premium plans with feature gating | **[C]** | Must (design), billing can be later |
| FR-S2 | Real purchase flow later; no fake payments | **[C]** | — |
| FR-S3 | Show current plan, entitlements, renewal state, manage/cancel link | **[R]** (Play policy expectation **[V]**) | Must when billing ships |
| FR-S4 | Restore purchases on a new device/reinstall | **[R]** | Must when billing ships |
| FR-S5 | Handle grace period, cancellation, refund, expiry, chargeback | **[R]** | Must when billing ships |
| FR-S6 | Pricing, trial, regional pricing, plan duration | **[Q-5]** | — |

### 11.9 Settings, privacy, support
| ID | Requirement | Source | Priority |
|---|---|---|---|
| FR-P1 | Plain-language data storage & retention explanation in app | **[C]** | Must |
| FR-P2 | Delete imported data; delete account | **[C]**/**[R]** | Must |
| FR-P3 | Privacy policy + terms in app and Play listing | **[R]** (store requirement **[V]**) | Must |
| FR-P4 | Download my data (data portability) | **[A]** if GDPR/DPDP applies **[Q-12]** | Should |
| FR-P5 | Help/FAQ/contact support | **[R]** | Should |
| FR-P6 | Notification preferences | **[R]** only if notifications exist (**[Q-8]**) | Could |

---

## 12. The most important constraint: what the Instagram export actually gives us

> **[V] All content in this section comes from general knowledge of Instagram's export format, not from files in this repository. P-0001's own record states the same limitation. It must be verified with real exports before architecture depends on it.**

| Topic | Understanding | Product consequence |
|---|---|---|
| Content of followers/following records | Believed to contain: username, a profile URL, and a follow timestamp. **No** display name, avatar, bio, verified flag or follower counts. **[V]** | "Available profile information" (FR-R1) is limited to username + link + date. Avatars/names are **not obtainable** without scraping (out of scope **[C]**). UI must be designed for text-only rows. |
| File naming/structure | Believed: `followers_1.json`, `followers_2.json`… (a JSON array of entries) and `following.json` (an object wrapping an array under a key). Folder path has changed between versions. Different languages/regions may alter text but usually not file names. **[V]** | Parser must identify by content/structure, not just fixed paths (FR-I5). |
| Alternate formats | HTML export also exists; user chose JSON per guide. Users may pick HTML by mistake. | Detect HTML-format export and give a specific corrective message (ERR-3). **[R]** |
| Possibly useful extra files | Believed present on some exports: recently unfollowed profiles, pending follow requests, blocked accounts, close friends, etc. **[V]** | **[R]** "recently unfollowed" could improve lost-follower accuracy for *accounts the user unfollowed*, not accounts who unfollowed the user. Optional enhancement; do not rely on it. |
| Timeliness | Export reflects the moment of request, produced asynchronously (minutes to days). | Dashboard is never "live". Show "as of". |
| Scope of "All time" | If user selects a date range, lists may be incomplete (**[V]** whether followers lists are date-filtered). | Wrong date range → misleading "lost" results. Guide + validation (detect suspiciously small list vs previous → warn, EC-9). |
| Account type | Personal and creator/business accounts both export; private accounts too. | Same pipeline; no per-type behavior needed. **[A]** |
| Account identity | Export may include the account's own username in other files; a followers/following-only export may not state whose export it is. | Detecting "different account" (BR-18) may be impossible or heuristic. **[Q-4]** |
| Unicode/format | Usernames: letters, digits, `.` and `_`, ≤30 chars (Instagram rule **[V]**); JSON may contain mojibake (Instagram historically mis-encodes non-ASCII in exports **[V]**). | Normalization rules must be defined (lowercase? Unicode? trailing dots?) **[Q-9]**. |
| Renames | Users change usernames; export identifies accounts by username only (no stable ID) **[V]**. | A renamed account looks like "lost + new" — a real source of false "lost followers" (EC-6). Cannot be solved with the data; must be disclosed. |
| Stable identifier | If no numeric ID is present, identity = username (mutable). | Accuracy limit for BO-4 "accurate comparisons". Must be stated in the product's accuracy claims. |

**Competitive implication:** apps that use unofficial API/credentials show live data and avatars but violate Instagram terms and risk account bans/credential theft. Our compliant approach trades convenience for trust — the product must make that trade feel like a feature.

---

## 13. Feature specifications (key features)

### 13.1 Guided export instructions
- **Purpose:** get a non-technical user to produce the correct export.
- **Behavior:** step-by-step with progress; option "I already have my file"; always reachable.
- **Content risks:** Instagram renames menus ("Accounts Center", "Your information and permissions"); instructions can go stale. **[R]** make content remotely updatable (FR-G4) and include a "can't find it?" fallback.
- **Acceptance:** a new user with no help completes the export on first attempt (target rate **[Q]**).

### 13.2 Import (upload → result)
- **States (product-level):** `Selected → Uploading → Uploaded → Processing → Completed | Failed | Cancelled` **[A]**.
- **Acceptance:** On success the user sees the dashboard updated and a summary ("1,204 followers, 987 following"). On failure: a specific, actionable reason (see §17). Previous data unchanged.
- **Open:** maximum accepted file size **[Q-13]**; expected processing time target (NFR-P1).

### 13.3 Relationship lists
- Per-list: count, search, sort, tap → open profile. Row = username (+ date if available). **[R]** Show "as of <date>" at top.
- "Not following back" is the flagship list; must be fast and correct for 100k+ entries.
- Accounts that cannot be "unfollowed from our app": the app can only open Instagram; the user acts there. **[A]** — set this expectation in UI to avoid disappointment.

### 13.4 New / Lost followers and following changes
- Defined strictly by set difference between two snapshots (§8).
- Lost followers always carries the BR-12 explanation. **[R]** Add a "possible reasons" panel (renamed, deactivated, blocked you, unfollowed) and, where the user follows/can verify, a link to check the profile.
- **Edge:** first import has no previous → no new/lost (FR-D7).

### 13.5 Dashboard
As FR-D1…D7. **[R]** "Net change since last import" headline. All visual elements (charts, activity) are derived from stored snapshots only.

### 13.6 History and comparison
- Timeline of snapshots; pick two; see the five deltas of FR-H2.
- Gaps: comparing snapshots months apart shows cumulative change, cannot tell *when* in-between.
- **[R]** Free = compare latest vs immediately previous (or last N); Premium = any pair, full timeline, trends. Exact numbers **[Q-5]**.

### 13.7 Import management — see FR-M1…M8.

### 13.8 Subscription — see FR-S1…S6; rules in BR-13, BR-16.

### 13.9 Privacy centre
Shows: what is stored (usernames + timestamps, counts), what is deleted when (original ZIP after processing **[A]**, per existing design doc, not confirmed by owner **[Q-6]**), how to delete, and the "we never ask for your Instagram password" promise.

---

## 14. Use cases

| ID | Use case | Actor | Main success scenario | Key alternatives/failures |
|---|---|---|---|---|
| UC-01 | Register | Visitor | Enter credentials → account created → welcome | Duplicate account; weak password; offline; (social login **[Q-1]**) |
| UC-02 | Log in | User | Credentials → dashboard or onboarding | Wrong credentials; locked; expired session; offline |
| UC-03 | View guided instructions | User | Step through 10 steps | Instagram UI differs; user can't find option |
| UC-04 | Upload export | User | Pick ZIP → upload → process → success | Wrong file; too large; network loss; invalid structure; same export again; older export |
| UC-05 | View dashboard | User | See real metrics | No imports (empty state); one import (no deltas); stale data |
| UC-06 | Browse category list | User | Open list → search/sort → open profile | Huge list; no results; Instagram not installed |
| UC-07 | Compare snapshots | User | Select two → see deltas | Plan limit hit; only one snapshot; snapshot deleted |
| UC-08 | Review import history | User | List imports, statuses, dates | Many imports; failed ones |
| UC-09 | Retry failed import | User | Retry → process | File no longer available → must re-upload (**[Q-10]**) |
| UC-10 | Delete import(s) | User | Confirm → data removed | Deleting the only snapshot → dashboard back to empty state; deleting a middle snapshot (**[Q-11]**) |
| UC-11 | Upgrade to premium | User | View plans → purchase → entitlement | Payment fails; pending; cancelled; already subscribed on another device |
| UC-12 | Manage/cancel subscription | User | Via store | Refund; grace period; expiry |
| UC-13 | Delete account | User | Confirm → all data removed → signed out | Active subscription (cancel does not auto-happen via deletion **[V]**); recent-login requirement |
| UC-14 | Ignore an account | User | Mark ignored → removed from "not following back" count | Un-ignore; ignored account later follows back |
| UC-15 | Reset/recover access | User | Recovery flow | Unverified email; abuse |

---

## 15. Product-level workflows

### 15.1 Import workflow (product view, no technology implied)

```mermaid
stateDiagram-v2
  [*] --> FileSelected
  FileSelected --> Uploading
  Uploading --> UploadFailed: network / size / cancelled
  UploadFailed --> FileSelected: retry
  Uploading --> Processing: file received
  Processing --> Failed: invalid / unsupported / empty / unsafe
  Processing --> Completed: lists extracted and snapshot saved
  Failed --> FileSelected: user retries with same or new file
  Completed --> [*]
  note right of Failed: previous snapshot stays untouched (BR-5)
```

### 15.2 Comparison logic (product rules)

```mermaid
flowchart TD
  A[Two snapshots: Previous P, Current C] --> B[Followers: C minus P = New followers]
  A --> C[Followers: P minus C = Lost followers]
  A --> D[Following: C minus P = Newly followed]
  A --> E[Following: P minus C = No longer followed]
  A --> F[Mutual P vs Mutual C = Mutual change]
  C --> G[Show BR-12 disclaimer]
```

Within one snapshot: Mutual = F∩G; Not following back = G∖F; You don't follow back = F∖G (F = followers, G = following).

### 15.3 Subscription workflow (product view)

```mermaid
flowchart LR
  F[Free user] -->|hits limit| U[Upgrade prompt]
  U --> P[Store purchase]
  P -->|verified| PR[Premium active]
  P -->|failed/cancelled| F
  PR -->|expires/cancels/refund| G[Grace or lapse]
  G --> F
  F -.data kept.- PR
```

### 15.4 Data deletion workflow

```mermaid
flowchart TD
  S[Settings] --> T{What to delete?}
  T -- One import --> C1[Confirm] --> R1[Remove snapshot; recompute history views]
  T -- All imported data --> C2[Confirm] --> R2[Remove all snapshots; dashboard empty]
  T -- Account --> C3[Confirm + re-auth] --> R3[Remove all data and account; sign out]
  R1 & R2 & R3 --> Done[Show confirmation]
```

---

## 16. Data requirements (product-level; not a schema)

| Data | Why needed | Sensitivity | Status |
|---|---|---|---|
| Account identity (email/credential or social id) | Sign in | PII | **[C]** need; form **[Q-1]** |
| Instagram usernames of followers/following | Core analytics | Personal data of the user **and third parties** | **[C]** |
| Follow timestamps | Date display, ordering | Low | **[A]** [V] |
| Snapshot metadata: export date, upload date, counts | History, charts | Low | **[C]** |
| Import record: status, timestamps, failure reason | Import management | Low | **[C]** |
| Plan / subscription state | Entitlements | Financial-adjacent | **[C]** |
| Ignore list | FR-R11 | Personal | **[R]** |
| Original ZIP | Only transiently needed | High (contains whole export) | **[A]** discard after processing; retry impact **[Q-10]** |
| Other files inside the ZIP (messages? only if user over-selected) | Must **not** be read/stored | High | **[R]** product rule: ignore & never persist anything outside followers/following; state it |
| Usage analytics/crash data | Product improvement | Low–medium | **[Q-7]** not specified |
| Instagram account's own username | Account matching (BR-18) | Medium | **[Q-4]** |

**Volumes (unconfirmed [Q-13]):** typical 200–5,000 per list; heavy accounts 100k–1M+. Retention of snapshots per plan **[Q-5]**.

---

## 17. Edge cases, errors and failure scenarios

### 17.1 Edge cases

| ID | Edge case | Proposed product handling |
|---|---|---|
| EC-1 | First import: no previous snapshot | No new/lost; explanatory empty states |
| EC-2 | Same export uploaded twice | Detect identical content; do not duplicate; inform user **[R]** |
| EC-3 | Older export uploaded after newer | Order by export date (BR-14); ask/inform; comparisons use chronological neighbors |
| EC-4 | Export from a different Instagram account | Detect if possible (**[Q-4]**); otherwise user-confirmed; prevent mixing silently |
| EC-5 | User with 0 followers or 0 following | Valid; show zero state properly, not error |
| EC-6 | Username changed between snapshots | Appears as lost+new; disclose; no fix possible without stable ID **[V]** |
| EC-7 | Account deactivated/deleted/suspended/blocked-us | Appears as lost; BR-12 text |
| EC-8 | User switches Instagram account private/public | No data effect; follow requests are separate |
| EC-9 | Newer export dramatically smaller (e.g. 90% fewer) | Warn "this looks incomplete — wrong date range or partial export?" before committing **[R]** |
| EC-10 | Export split into many follower files, one missing | Detect gaps in numbering where possible; warn |
| EC-11 | Duplicates inside/between follower files | Deduplicate (BR-7) |
| EC-12 | Mixed case, whitespace, `@` prefix, URL-only entries, trailing slash | Normalize (**[Q-9]**) |
| EC-13 | Non-ASCII/emoji/mojibake in values | Define handling; never crash |
| EC-14 | Followers file present, following file absent (or vice versa) | Partial import policy **[Q-15]**: reject vs accept-partial |
| EC-15 | HTML export instead of JSON | Specific message with guide link |
| EC-16 | Multiple exports bundled/nested ZIP, password-protected ZIP, split ZIP parts | Reject with clear reason |
| EC-17 | Very large export (GBs because user selected media/messages) | Size limit with advice: "export only Followers and following" (**[Q-13]**) |
| EC-18 | Export in another language/locale; structure change after Instagram update | Content-based detection; monitoring for new variants; ability to ship parser fixes quickly |
| EC-19 | Premium lapses with >free-limit snapshots stored | Keep data, restrict viewing; don't delete silently **[R]** |
| EC-20 | Delete a snapshot that is the baseline for comparison | **[Q-11]** |
| EC-21 | User uploads from two devices at once | Serialize per user; consistent outcome |
| EC-22 | Device storage/permission: file not readable, cloud-only file (Drive placeholder) | Clear error, guide to download locally |
| EC-23 | App killed / phone locked / app backgrounded during upload or processing | Resume/inform; processing continues server-side; status visible on return |
| EC-24 | User opens profile link but Instagram app absent / link scheme changes | Fall back to browser |
| EC-25 | Time zones / device clock wrong | Use export's own timestamps; avoid relying on device clock for ordering |
| EC-26 | Account under minimum age, or region-restricted | Policy **[Q-14]** |
| EC-27 | A very high-follower account where "not following back" is mostly celebrities | Ignore list (FR-R11) |

### 17.2 Failure scenarios

| ID | Failure | User-facing expectation |
|---|---|---|
| ERR-1 | Not a ZIP / corrupt ZIP | "This doesn't look like an Instagram export ZIP." + guide |
| ERR-2 | ZIP valid but no followers/following files found | Explain likely cause (wrong data category); show correct steps |
| ERR-3 | JSON format missing (HTML export) | Tell user to re-request as JSON |
| ERR-4 | Unsupported/new structure | "We couldn't read this export format yet" + report option; failure logged for the team |
| ERR-5 | Malicious/unsafe archive (zip bomb, traversal) | Reject generically; do not reveal detection internals; log security event |
| ERR-6 | File too large | State limit and how to export less |
| ERR-7 | Upload interrupted / network failure / timeout | Retry; resume if possible |
| ERR-8 | Server error / backend down | Friendly error; retry; no data loss; previous data intact |
| ERR-9 | Processing exceeds time budget | Status "taking longer"; eventual result or failure with retry |
| ERR-10 | Authentication expired during upload | Re-auth without losing the picked file where possible |
| ERR-11 | Purchase failed/pending/unverifiable | Do not grant premium until verified; clear status |
| ERR-12 | Entitlement out of sync (paid but locked) | Restore purchases action; support path |
| ERR-13 | Rate limit / abuse (many uploads) | Friendly "try again later"; limits **[Q]** |
| ERR-14 | Deletion partly fails | Never report success if incomplete; retry mechanism; user told status |
| ERR-15 | Out-of-memory/very large list on device | Paginate/virtualize; never crash |
| ERR-16 | Account takeover / credential stuffing | Standard protections (see §19) |

---

## 18. External dependencies and platform restrictions

| Dependency | Nature | Risk / restriction |
|---|---|---|
| **Instagram "Download your information"** | The sole data source | Format, menu names, availability, processing delay and rate limits are controlled by Meta and change without notice. Product viability depends on it **[V]**. Highest-impact dependency (R-1). |
| **Instagram Terms of Service / Platform Terms** | Legal | Using official user-requested exports is permitted for the user; the app must not scrape, use credentials, or imply Meta affiliation. Trademark use ("Instagram" in app name/icon/store listing) is restricted — name and branding need care **[V][Q-16]**. |
| **Google Play** | Distribution | Policies for: user-generated/third-party personal data, Data Safety form, privacy policy, account-deletion requirement (in-app and web link), "Spam/minimum functionality", impersonation, permissions. Apps in the "unfollower tracker" category have faced scrutiny **[V]**. Review rejection is a real schedule risk (R-3). |
| **Google Play Billing** | Payments | Digital subscriptions sold in-app must use Play Billing; fee share, server-side verification, refunds, grace/hold, regional taxes **[V]**. Tax/GST/legal entity needed to receive payouts **[Q-17]**. |
| **Android file access** | Device | Scoped storage/file picker; large-file handling; cloud-backed files |
| **Push/email provider** | Optional | Only if notifications/email verification/reset are included **[Q-1, Q-8]** |
| **Identity provider (e.g. Google sign-in)** | Optional | **[Q-1]** |
| **Hosting/infrastructure** | Operational | Provider, region, data residency unknown **[Q-18]** |
| **Legal/privacy regimes** | Compliance | GDPR (EU/UK), India DPDP Act 2023 (owner appears India-based **[A]**), CCPA. Third parties' usernames are personal data; the user uploads them without those people's consent — legality basis needs counsel **[Q-12]**. |

---

## 19. Non-functional requirements

Targets are **[R]** unless the owner gave them. P-0001 states quality *goals* only (no numbers).

| ID | Category | Requirement | Status |
|---|---|---|---|
| NFR-P1 | Performance | Import of a typical export (≤5k entries) completes quickly; proposal: ≤10 s from upload end; 100k entries ≤60 s | Goal **[C]** ("fast data processing"); numbers **[R]/[Q]** |
| NFR-P2 | Performance | Lists scroll and search smoothly with 100k+ rows; dashboard opens ≤2 s after warm start | **[R]** |
| NFR-S1 | Scalability | Support growth to a large user base without redesign of the product model | **[C]** goal; targets **[Q-13]** |
| NFR-A1 | Accuracy | Comparisons must be exactly correct set operations; known limits (renames) disclosed | **[C]** |
| NFR-R1 | Reliability | Failed processing never corrupts prior data; processing idempotent and recoverable | **[C]** (BR-5) |
| NFR-R2 | Availability | Target uptime (e.g. 99.5%) | **[Q]** |
| NFR-SEC1 | Security | Per BR-1…BR-4, §19.1 | **[C]** |
| NFR-PRV1 | Privacy | Data minimization, deletion, transparency | **[C]** |
| NFR-U1 | Usability | Few steps, progress feedback, empty/loading/error/success states everywhere | **[C]** |
| NFR-U2 | Consistency | Consistent premium visual design | **[C]** |
| NFR-ACC1 | Accessibility | Screen-reader labels, contrast, scalable text, touch targets | **[R]** (Play quality expectation) |
| NFR-L1 | Localization | Languages supported at launch; RTL | **[Q-19]**; **[R]** design for externalized text from day one |
| NFR-C1 | Compatibility | Minimum Android version, low-end devices, small screens | **[Q-20]** |
| NFR-M1 | Maintainability | Parser adaptable quickly to export format changes | **[C]** (maintainability) |
| NFR-O1 | Observability | Know import success rate, failure reasons by category, without logging user lists | **[R]** |
| NFR-D1 | Data durability | Backup/restore of user data; RPO/RTO | **[Q]** |
| NFR-I1 | Offline | Behavior without network: cached last dashboard readable? | **[Q-21]** |
| NFR-CMP1 | Compliance | Store, privacy-law and tax compliance | **[C]** commercial intent; details **[Q-12, Q-17]** |

### 19.1 Security and privacy expectations (product level)

**[C]** (from P-0001 §8): never request Instagram password; no unauthorized scraping; process only user-provided exports; keep each user's data private; never expose one user's data to another; validate ZIPs; protect against malicious archives; allow deletion; communicate storage/retention.

**[R]** additions the product should adopt:
- Treat followers/following lists as **sensitive personal data**; never use them for advertising, analytics profiling, or sale; never share with third parties.
- Process only the followers/following files; ignore and never retain any other content in the ZIP, even if the user uploaded their full export (messages, etc.).
- Original upload not kept longer than needed to process (**[Q-6, Q-10]**).
- Password/credential protection, lockout, rate limiting, recoverable but secure account recovery.
- No sensitive lists in logs, crash reports, or analytics events.
- Deletion is real: removes data from live systems on request and from backups within a stated period.
- Security-relevant events recorded for audit with minimal data.
- Clear, readable privacy policy and a Play Data Safety declaration that matches actual behavior.
- Notice in-app that "followers you upload belong to other people; we use only to compute your results".

### 19.2 Legal-sensitivity note
Not legal advice. A counsel review is recommended before launch on: Instagram trademark use, third-party data processing basis, jurisdictions, terms, refund policy, age rating.

---

## 20. Risks and unresolved questions

### 20.1 Risk register

| ID | Risk | Likelihood | Impact | Mitigation direction |
|---|---|---|---|---|
| R-1 | Meta changes export format/process; parser breaks | High over time | High | Content-based detection, fast hotfix path, remote-updatable guide, failure telemetry (no user data) |
| R-2 | Product value is limited by data freshness and username-only data; user disappointment vs live-data competitors | High | High | Honest messaging; "as of" labels; reminders to re-export; value in history & privacy |
| R-3 | Google Play rejection / policy conflict (category scrutiny, data safety, trademark) | Medium | High | Early policy review, careful naming/branding, compliant privacy posture |
| R-4 | False "lost follower" conclusions (renames, deactivation, partial exports) | High | Medium (trust) | BR-12, EC-9 warnings, wording |
| R-5 | Export friction: many users abandon during the wait for Instagram's file | High | High (activation) | Resume states, reminders, clear expectations of wait time |
| R-6 | Privacy/legal exposure from storing third-party usernames | Medium | High | Minimization, deletion, counsel review |
| R-7 | Malicious uploads | Medium | High | BR-4; product requires safe rejection |
| R-8 | Free tier gives too much → low conversion; or too little → poor retention | Medium | Medium | Validate limits with early users |
| R-9 | Scale/cost of storing large histories | Medium | Medium | Retention limits per plan **[Q-5]** |
| R-10 | Lack of real export samples → incorrect assumptions | High right now | High | Obtain several anonymized real exports before Step 2 completes |
| R-11 | Billing/tax/entity setup delays monetization | Medium | Medium | Start early; billing may follow MVP |
| R-12 | Single-account assumption wrong (multi-account demand) | Medium | Medium | Decide **[Q-4]** now to avoid data-model rework |

### 20.2 Unresolved questions (prioritized)

**Blocking for Step 2 (architecture):**

| ID | Question | Why it matters |
|---|---|---|
| Q-1 | Authentication methods: email+password only, Google sign-in, others? Email verification? | Identity design, abuse, recovery, Play policy |
| Q-2 | Can we obtain **real, anonymized Instagram export samples** (several accounts, languages, sizes)? | Entire import design (R-10) |
| Q-3 | Is a backend-stored model required, or could analytics run on-device and sync nothing? (P-0001 mandates ASP.NET Core backend **[C]**, but *what* the backend must hold is not specified.) | Privacy model, cost, deletion scope |
| Q-4 | One Instagram account per user in MVP, or multiple (free/premium)? How to detect an upload belonging to another account? | Data model |
| Q-5 | Exact free vs premium limits, prices, trials, plan durations, regions | Entitlement model, retention |
| Q-6 | Retention policy: keep snapshots how long/how many? Keep or discard the uploaded ZIP? Backups? | Storage, privacy text |
| Q-13 | Target scale (users, uploads/day), maximum file size and list size to support | Capacity, limits |
| Q-18 | Hosting provider/region/data-residency requirements | Compliance, latency |

**Needed before build of the related feature:**

| ID | Question |
|---|---|
| Q-7 | Product analytics/crash reporting allowed? What may be collected? |
| Q-8 | Notifications: any? (import done, "time to refresh export" reminder, premium). Push, email, both? |
| Q-9 | Username normalization rules (case, Unicode, whitespace, `@`, URL forms) |
| Q-10 | Retry semantics: is the uploaded file retained for retry, or must the user re-upload? |
| Q-11 | Deleting a snapshot that other comparisons depend on — recompute vs block? |
| Q-12 | Jurisdictions and legal basis (GDPR, DPDP, CCPA); who is the data controller; need for legal review |
| Q-14 | Age policy; Play "target audience" |
| Q-15 | Partial exports (only followers or only following): reject or accept with limited features? |
| Q-16 | App name/branding: permission to use the word "Instagram"; trademark risk |
| Q-17 | Business entity, merchant/tax setup for Play payouts and GST |
| Q-19 | Launch languages |
| Q-20 | Minimum Android version and low-end device support |
| Q-21 | Offline behavior expectations |
| Q-22 | Is a back-office/admin or customer-support tooling in MVP? |
| Q-23 | Should the "recently unfollowed" and other optional export files be used (FR improvement)? |
| Q-24 | Success metrics/KPIs for MVP |
| Q-25 | MVP scope cut: what is in Release 1 vs later? (see §22) |

---

## 21. Assessment of readiness

| Area | Understanding | Comment |
|---|---|---|
| Product purpose, users, core value | Clear | P-0001 is explicit |
| Core features (lists, comparisons, dashboard) | Clear | Definitions precise, set logic unambiguous |
| Import behavior | Mostly clear, **unverified** | Export format knowledge not grounded in samples (Q-2) |
| Import management | Clear except retry and deletion semantics | Q-10, Q-11 |
| Monetization | **Direction clear, details missing** | Q-5, Q-17 |
| Privacy/security | Principles clear; policy details missing | Q-6, Q-12 |
| Account/identity | Under-specified | Q-1, Q-4 |
| NFR targets | Qualitative only | Q-13 and numbers in §19 |
| Release scoping | Not defined | Q-25 |

**Conclusion:** sufficiently understood to begin architecture design **for the MVP core flow** (register → guide → upload → process → dashboard → lists → second import → comparisons → delete), provided that the **eight blocking questions** are answered or explicitly accepted as assumptions. The two highest-leverage items are real export samples (Q-2) and the data-location/privacy model (Q-3, Q-6).

## 22. Proposed release slicing **[R]** (for owner approval; not a technical plan)

| Release | Content |
|---|---|
| **MVP** | Account, guide, import with validation and safe failure, dashboard, three basic lists, search, open-profile, import list/status/retry/delete, data deletion, privacy centre, empty/error states |
| **R1.1** | New/lost followers, following changes, snapshot comparison (limited), history counts, "as of" and staleness, warnings (EC-9) |
| **R1.2** | Premium: extended history, trend charts, change reports, ignore list; real Play Billing |
| **Later** | Reminders, export/share lists, multi-account, localization, iOS |

(P-0001 treats all of these as one product; slicing is a recommendation only. Billing may be last because the owner wants it designed-for but not faked.)

---

## 23. Summary table of status counts

| Category | Count |
|---|---|
| Business rules | 18 (13 confirmed, 5 recommended/assumed) |
| Functional requirements | ~70 (≈45 confirmed or directly implied) |
| Edge cases | 27 |
| Failure scenarios | 16 |
| Open questions | 25 |
| Risks | 12 |

---

## 24. Document control
- Created: 2026-12-10 (IST), prompt P-0004.
- Supersedes: none. Revisions will be new versions, not silent edits.
- Next document: Step 2 (system architecture) — not started and must not start until owner approval of this assessment.
