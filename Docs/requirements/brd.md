# Business Requirements Document (BRD) — Instagram Unfollowers Tracker

| Field | Value |
|---|---|
| Version | **0.1 — DRAFT for owner review** (not approved) |
| Date | 2026-12-10 (Asia/Kolkata) |
| Audience | Product owner, business stakeholders; secondarily the Technical Architect |
| Sources | [P-0001](../prompt-history/P-0001.md) (owner's requirements), [Product Understanding Assessment](../product/product-understanding-assessment.md), [SRS](srs.md) |
| Related | [SRD](srd.md) · [Open questions](open-questions-register.md) · [Business rules](business-rules-register.md) · [Assumptions](assumptions-register.md) |

**Status tags** (same as the SRS): **CONF** confirmed by the owner · **DER** derived · **REC** recommended, unapproved · **NEW** proposed here, unapproved · **PEND:Q-nn** blocked on an open question · **VERIFY** depends on unverified external facts.
**This BRD contains no invented financial figures.** Market size, pricing, costs and revenue are unknown and are listed as decisions needed.

---

## 1. Executive summary
**CONF** The owner wants a premium-quality, Android-first mobile product, publishable on Google Play, that helps Instagram users understand who follows them and whom they follow — using only the official Instagram data export the user uploads. It never asks for an Instagram password and never scrapes. Revenue is intended from a freemium model with a premium subscription.

The business value rests on **trust and privacy** (a safe alternative to apps that demand credentials) and on **history** (change tracking across exports). Its main commercial weakness is **friction and freshness**: the user must manually request an export from Instagram (minutes to days **VERIFY**), and data is never live.

## 2. Business problem and opportunity
| | Statement | Status |
|---|---|---|
| Problem | Instagram users cannot easily see who they follow that does not follow back, or how their follower base changed over time. Instagram offers no simple view. | CONF (P-0001 §1) |
| Pain with alternatives | Many third-party tools ask for Instagram credentials or use unofficial access, risking account safety and violating platform terms. | REC/VERIFY (positioning) |
| Opportunity | A compliant, privacy-first tool built on the official export, with a premium tier for deeper history. | CONF (intent) · market size PEND:Q-24 |
| Market evidence | None gathered. No competitor, size or willingness-to-pay data exists in the project. | gap |

## 3. Business objectives
| ID | Objective | Measure (**proposed**, unapproved) | Status |
|---|---|---|---|
| BO-01 | Publish a polished product on Google Play | Approved store listing live | CONF |
| BO-02 | Earn revenue via a premium subscription | Free→Premium conversion; monthly recurring revenue — targets PEND:Q-5, Q-24 | CONF |
| BO-03 | Be the trustworthy, no-credentials option | Zero credential collection (inspection); privacy-centre completeness; store rating | CONF |
| BO-04 | Deliver accurate, reliable analytics | 100 % match to reference set logic (NF-ACY-01); import success ≥ 98 % of valid exports | CONF (goal) · NEW (numbers) |
| BO-05 | Activate users | Share of registered users completing a first successful import | REC |
| BO-06 | Retain and re-engage | Share of users who import again within 30 days | REC |
| BO-07 | Support growth without redesign | Meets performance targets at launch load and 10× | CONF (goal) · PEND:Q-13 |
| BO-08 | Operate in compliance | Store policy and privacy-law checklist passed before launch | CONF (intent) · PEND:Q-12 |

## 4. Stakeholders
| Stakeholder | Interest | Influence / involvement |
|---|---|---|
| Product owner (business sponsor) | Product success, revenue, decisions | Decision authority; answers open questions |
| End users (free) | Quick, private answers | Primary customers |
| End users (premium) | Deeper history and insights | Revenue source |
| Technical Architect and development team | Clear requirements | Next phase |
| Legal / privacy adviser | Compliance, trademark, data protection | Required before launch (Q-12, Q-16) — not yet engaged |
| Finance / tax | Merchant set-up, GST, payouts | Q-17 |
| Customer support | Handles failures, deletion requests, billing issues | Role undefined (Q-22, Q-36) |
| Google (Play Store, Play Billing) | Distribution and payment rules | External gatekeeper (VERIFY) |
| Meta / Instagram | Source of the export; owner of trademarks and terms | External; no relationship; policy risk (VERIFY) |
| Hosting/infra provider | Operates the service | Q-18 |

## 5. Scope
### 5.1 In scope (CONF unless noted)
Registration and login; guided instructions for obtaining the export; upload and validation of the export ZIP; extraction of followers/following; relationship lists (not following back, you don't follow back, mutual); comparison of snapshots (new, no longer present, following changes); history; dashboard; import management (list, status, retry, compare, delete, refresh); free vs premium split; real subscription billing (later, no fake payments); privacy controls and data deletion; Android app plus backend service.

### 5.2 Out of scope
**CONF:** asking for or storing an Instagram password; unauthorised scraping; processing anything other than user-provided exports; fake payment functionality.
**Assumed (needs confirmation, A-10):** iOS and web clients; other social networks; acting on Instagram (e.g. unfollowing from our app — impossible without Instagram access); content analytics; team/agency features.

### 5.3 Business constraints
No live Instagram data; username-only identity (renames look like removals); dependence on Instagram's export format and Google Play policies (all **VERIFY**). Technology stated by the owner: React Native client, ASP.NET Core Web API backend (SRS C-02).

## 6. Target customers
| Segment | Need | Value proposition | Status |
|---|---|---|---|
| Casual personal users | Who doesn't follow me back? | Fast, safe, free basics | Assumed |
| Creators / small businesses | Follower health over time | History, change reports, premium insights | Assumed |
| Privacy-conscious users | No credential sharing | Official-export-only, deletion, transparency | CONF |
| Large-account owners | Handling 100k+ followers | Performance at scale | Assumed |
| Multi-account users | Several accounts | Possible premium feature | PEND:Q-4 |

Markets, languages, pricing regions and age profile: undecided (Q-19, Q-5, Q-14).

## 7. Current and target business process
**Today (without the product):** the user scrolls through Instagram lists manually; comparison over time is not practical.
**Target process:**

```mermaid
flowchart LR
  A[Register / log in] --> B[Follow guide to request Instagram export]
  B --> C[Wait for Instagram to prepare the file]
  C --> D[Upload ZIP]
  D --> E[Automatic validation and analysis]
  E --> F[Dashboard and lists]
  F --> G[Re-import later]
  G --> H[See changes over time]
  F --> I{Needs deeper history?}
  I -- Yes --> J[Upgrade to Premium]
  F --> K[Delete data at any time]
```

## 8. Business requirements
Each business requirement (BRQ) is traced to SRS requirements. Priority = MoSCoW · release target (release split is a REC, unapproved).

### 8.1 Product value
| ID | Business requirement | Pri | Status | Objective | SRS trace |
|---|---|---|---|---|---|
| BRQ-01 | A user can learn, from their own Instagram data, which accounts they follow that don't follow back, which follow them that they don't follow, and who is mutual. | M·MVP | CONF | BO-04 | F-REL-01…03 |
| BRQ-02 | A user can see what changed between two exports: new followers, followers no longer present, following changes — without being told a missing follower definitely unfollowed. | M·R1.1 | CONF | BO-03/04 | F-CMP-01…05, BR-12, BR-28 |
| BRQ-03 | A user can see history and trends over time. | S·R1.1–R1.2 | CONF | BO-06 | F-HIS-01…05 |
| BRQ-04 | A user sees an at-a-glance dashboard with real data only. | M·MVP | CONF | BO-04 | F-DSH-01…09, BR-06 |
| BRQ-05 | A user can open any listed account's Instagram profile. | M·MVP | CONF | BO-01 | F-REL-06 |

### 8.2 Acquisition and activation
| ID | Business requirement | Pri | Status | Objective | SRS trace |
|---|---|---|---|---|---|
| BRQ-06 | A new user is guided step by step to obtain the right export, including the waiting period. | M·MVP | CONF | BO-05 | F-GDE-01…08 |
| BRQ-07 | A first-time user can reach a working dashboard in ≤ 3 minutes once they hold the file. | M·MVP | NEW | BO-05 | NF-USE-01 |
| BRQ-08 | Failed imports explain the cause and what to do, so users are not lost. | M·MVP | CONF | BO-05 | F-IMP-15, NF-USE-03 |
| BRQ-09 | The product can adapt quickly when Instagram changes its export. | S·MVP | CONF (maintainability) | BO-04 | F-PRS-03/13, NF-MNT-01 |

### 8.3 Monetisation
| ID | Business requirement | Pri | Status | Objective | SRS trace |
|---|---|---|---|---|---|
| BRQ-10 | Two plans exist: Free and Premium. Free includes basic analytics, not-following-back, you-don't-follow-back, mutual and limited historical comparison. | M·MVP (design) | CONF | BO-02 | F-PLN-01/03 |
| BRQ-11 | Premium offers advanced history, extended comparisons, detailed change reports, advanced analytics and extra insights (definitions not yet decided). | S·R1.2 | CONF · PEND:Q-5 | BO-02 | F-PLN-04, F-HIS-05 |
| BRQ-12 | Plan limits are adjustable by the business without a new app release, and enforced server-side. | S·R1.2 | REC | BO-02 | F-PLN-02/05, BR-16 |
| BRQ-13 | Premium is sold only through a real store billing flow; no simulated payments. | M·R1.2 | CONF | BO-02/08 | F-SUB-01…11 |
| BRQ-14 | The business can see subscription health (active, cancelled, lapsed, refunded). | S·R1.2 | NEW | BO-02 | F-SUB-04, NF-OBS-01 (reporting detail PEND:Q-22/Q-24) |
| BRQ-15 | Lapsed customers keep their data; premium features lock. | M·R1.2 | REC · PEND:Q-27 | BO-02/03 | F-SUB-08, BR-23 |

### 8.4 Trust, privacy and compliance
| ID | Business requirement | Pri | Status | Objective | SRS trace |
|---|---|---|---|---|---|
| BRQ-16 | The product never asks for an Instagram password and never scrapes. | M | CONF | BO-03 | S-AUTH-01, C-03…05 |
| BRQ-17 | No user can see another user's data. | M | CONF | BO-03 | S-ISO-01…05 |
| BRQ-18 | Uploaded files are validated and malicious archives are rejected. | M | CONF | BO-03 | F-IMP-09…12, S-UPL |
| BRQ-19 | Users can delete imported data (and their account) and are told clearly what is stored and for how long. | M·MVP | CONF | BO-03/08 | F-DEL, F-PRV |
| BRQ-20 | The business can legally publish and operate: store policy compliance, privacy law, trademark use, tax/merchant set-up. | M | CONF (intent) · PEND:Q-12/16/17 | BO-08 | S-CMP-01…06 |
| BRQ-21 | User list data is never used for advertising, profiling or sale. | M | REC | BO-03 | S-PRV-02 |

### 8.5 Quality and operations
| ID | Business requirement | Pri | Status | Objective | SRS trace |
|---|---|---|---|---|---|
| BRQ-22 | The product feels fast and polished and works smoothly on mid-range Android devices. | M·MVP | CONF (goal) · NEW (numbers) | BO-01/04 | NF-PERF, NF-USE, NF-CMPT-01 |
| BRQ-23 | Analytics are exactly correct and known limitations (stale data, renames) are disclosed. | M | CONF | BO-04 | NF-ACY-01…04 |
| BRQ-24 | The service is reliable; a failed import never damages existing data. | M | CONF | BO-04 | BR-05, NF-RLB |
| BRQ-25 | The product can grow to a large user base without redesign. | M | CONF (goal) · PEND:Q-13 | BO-07 | NF-SCL |
| BRQ-26 | Support can handle user problems (failed import, billing, deletion) without seeing users' lists. | S | NEW · PEND:Q-22/36 | BO-03 | F-SUP, S-ISO-05 |
| BRQ-27 | The business receives product metrics (activation, import success by failure type, conversion) with no list data. | S·MVP | NEW · PEND:Q-7/24 | BO-05/06 | NF-OBS-01, S-LOG-01 |
| BRQ-28 | The app is accessible and ready for multiple languages. | S·MVP | REC · PEND:Q-19 | BO-01 | NF-A11Y-01, NF-LOC-01 |

## 9. Success criteria (proposed, for owner approval)
| Criterion | Target | Status |
|---|---|---|
| Launch readiness | Store compliance, legal and billing checklist complete | NEW (checklist to define, Q-25) |
| Activation | ≥ 50 % of registered users complete a first import within 7 days | NEW (placeholder) |
| Import success | ≥ 98 % of valid exports | NEW |
| Re-import | ≥ 25 % of activated users import again within 30 days | NEW (placeholder) |
| Conversion | target undefined | PEND:Q-5/Q-24 |
| Trust | 0 credential-collection findings; 0 cross-user data exposures | NEW |

Placeholders have no market basis and exist only so the owner can overwrite them.

## 10. Phasing (recommendation, unapproved)
| Release | Business value delivered |
|---|---|
| MVP | Core promise: guide, import, dashboard, three lists, privacy and deletion |
| R1.1 | Change tracking: new/no longer present, comparisons |
| R1.2 | Revenue: premium, real billing, ignore list, trends |
| Later | Reminders, sharing/export, multi-account, localisation, iOS |

## 11. Financial considerations
Not available. **Decisions needed:** pricing and plan structure (Q-5); trial policy (Q-5/Q-38); Google Play service fee and tax treatment (VERIFY, Q-17); development, hosting and support budget (Q-18, Q-13); break-even assumptions; refund policy. This BRD makes no estimates.

## 12. Business risks
| ID | Risk | Likelihood | Impact | Mitigation direction |
|---|---|---|---|---|
| BR-R1 | Instagram changes or restricts the export | High over time | High | Flexible parsing; fast fix process; diversification later |
| BR-R2 | Users abandon during the export wait | High | High | Resume state, reminders, honest expectations |
| BR-R3 | Google Play rejects or removes the app (category scrutiny, trademark, privacy) | Medium | High | Early policy review; branding without "Instagram"; accurate Data Safety form |
| BR-R4 | Data is stale/limited, so value is below competitors that use live data | High | High | Position on trust and history; "as of" labelling |
| BR-R5 | Legal exposure from storing third-party usernames | Medium | High | Minimisation, deletion, legal advice |
| BR-R6 | Free tier too generous or too restrictive | Medium | Medium | Configurable limits; test with early users |
| BR-R7 | Product assumptions about export format are wrong (no samples yet) | High now | High | Obtain real exports before freezing requirements (Q-2) |
| BR-R8 | Monetisation delayed by entity/tax/billing set-up | Medium | Medium | Start early (Q-17) |
| BR-R9 | Support load from "lost follower" misunderstandings | Medium | Medium | Clear wording (BR-12/28), help content |

## 13. Dependencies and assumptions
Dependencies: Instagram export; Google Play and Play Billing; hosting; legal advice; business entity set-up (SRS §13). Assumptions: see [assumptions register](assumptions-register.md) — especially A-02/A-04/A-05 (export contents), A-12/A-13 (store policy), A-16 (users accept manual export).

## 14. Decisions required from the business
| # | Decision | Question |
|---|---|---|
| 1 | Sign-in methods | Q-1 |
| 2 | Real export samples | Q-2 |
| 3 | What the service stores (privacy model) and retention | Q-3, Q-6, Q-10 |
| 4 | Single vs multiple Instagram accounts | Q-4 |
| 5 | Free vs premium allocation, limits, pricing | Q-5, Q-26, Q-27 |
| 6 | Legal basis and jurisdictions; trademark; entity/tax | Q-12, Q-16, Q-17 |
| 7 | Scale targets, hosting, availability | Q-13, Q-18, Q-40 |
| 8 | MVP scope and launch-readiness definition | Q-25 |
| 9 | KPIs and success targets | Q-24 |
| 10 | Support model | Q-22, Q-36 |

## 15. Approval
| Role | Name | Decision | Date |
|---|---|---|---|
| Product owner | — | pending | — |
