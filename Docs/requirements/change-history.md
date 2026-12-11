# Requirements Change History

Part of the [SRS](srs.md). Append-only. Every change to requirements, rules, assumptions or questions is recorded here with its reason. Requirement IDs are never reused; a removed requirement is marked *withdrawn*, not deleted.

## Versioning
`0.x` = draft under review · `1.0` = approved baseline (owner approval recorded in SRS §16) · after 1.0, each change gets a version bump and an entry here.

## Entries

### v0.1 — 2026-12-10 (Asia/Kolkata) — initial SRS draft (prompt P-0005)

**Basis:** Step 1 Product Understanding Assessment (unchanged) and P-0001.

**Step 1 decisions preserved:** No Step 1 decision, status or priority was altered. Every Step 1 **[C]** item is **CONF** or **DER** here; every **[R]** is **REC**; every **[A]** is in the assumptions register; every **[Q]** is in the open questions register (Q-1…Q-25 unchanged).

**Added (all awaiting approval — status NEW unless noted):**

| Area | Added | Reason |
|---|---|---|
| Terminology | Normative definitions (SRS §2.5), worked example | Make comparisons testable |
| Tracked Account | F-SNP-03/04, BR-21; account-scoped dashboard F-DSH-08 | Multi-account (Q-4) is open; scoping from the start avoids later rework |
| Accounts | F-ACC-05 consent record, F-ACC-06 age gate, F-ACC-07 | Compliance gaps |
| Import | F-IMP-07 one active import; F-IMP-08 rate limit; F-IMP-19 unreadable file (EC-22); F-IMP-20 session expiry (ERR-10) | Step 1 edge cases lacked a requirement |
| Parsing | F-PRS-14 export date; F-PRS-15 summary; F-PRS-16 encoding | Ordering depends on date (BR-14) |
| Snapshot | F-SNP-08 size-anomaly confirmation; new states **AwaitingConfirmation**, **CompletedNoChange**, **Discarded** | Makes Step 1 EC-9/EC-2 testable (see RV-02) |
| Comparison | F-CMP-10 rename hints; F-CMP-11 long-gap notice | Accuracy/transparency |
| Subscription | F-SUB-05 sync time; F-SUB-10 one-account link; F-SUB-11 deletion interplay | Lifecycle gaps |
| Deletion | F-DEL-03 time limits; F-DEL-05 out-of-app route; F-DEL-08 | Privacy/compliance (values PEND:Q-6) |
| Security | S-AUTH-03/04, S-ISO-05, S-LOG-01, S-VUL-01 | Beyond Step 1 summary |
| NFR | Numeric proposals for all NF-* | Step 1 had qualitative goals only |
| Business rules | BR-19…BR-30 | Formalisation of implied rules |
| Questions | Q-26…Q-42 | Ambiguities found while specifying |
| Assumptions | A-16…A-23 new; A-01…A-15 carried from Step 1 | — |
| Parameters | SRS §12 parameter register | Single place for tunable values |

**Corrected / clarified relative to Step 1 (no change of intent):**

| Item | Step 1 | SRS v0.1 | Reason |
|---|---|---|---|
| Import state machine | §15.1 omitted `Cancelled` although §13.2 listed it | `Cancelled` added | Internal inconsistency in Step 1 (RV-05) |
| BR-15 | Marked as assumption | Marked DER | It follows necessarily from BR-05 |
| "Lost followers" naming | Mixed use | "Followers No Longer Present" (UI) with BR-28 | Avoid asserting an unfollow |
| BR numbering | BR-1…18 | BR-01…18 | Zero-padding only |
| Release split | §22 recommended | Reused as release-target column; still unapproved | — |

**Counts at v0.1:** 221 requirements (F 140, NF 36, S 32, C 13) · 30 business rules · 47 acceptance criteria · 23 assumptions · 42 open questions (14 blocking) · 71 requirements (32 %) flagged PEND or VERIFY.

**Review of the SRS:** SRS §15 (independent review) — 19 findings (RV-01…RV-06 contradictions and tensions; RV-10…RV-22 architecture-affecting).

**Known gaps in v0.1 (to be closed in v0.2):** acceptance criteria for requirements marked "gap" in the traceability matrix; numeric values for every parameter await approval; reference device and environment need to be fixed with the owner.

**Approval state:** not approved.

### v0.1a — 2026-12-10 (Asia/Kolkata) — BRD and SRD added (prompt P-0006)

- **Added documents:** [brd.md](brd.md) (business requirements BRQ-01…BRQ-28, objectives BO-01…BO-08, stakeholders, risks, success criteria) and [srd.md](srd.md) (system context, capabilities SYS-CAP-01…12, system-level requirements SYS-F/IF/D/P/R/S/OP/E/L/C).
- **No SRS requirement changed.** BRQ and SYS items trace to existing SRS IDs.
- **New question:** Q-43 (minimum supported app version / forced-update policy). Register now 43 questions (14 blocking).
- **Terminology note:** the BRD objectives BO-01…BO-08 refine Step 1's BO-1…BO-6 (activation, retention, scale and compliance become separate objectives; none removed). Success-criteria numbers in BRD §9 are placeholders (NEW), not approved.
- **Approval state:** BRD and SRD not approved.
