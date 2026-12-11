# Release Blockers (must be resolved before any public release)

Tracked here so deferred items cannot be forgotten. Last updated 2026-12-11 (P-0014). Source: owner decision "keep these requirements visible in the release blockers and product requirements".

| ID | Blocker | Requirement | Depends on | Status |
|---|---|---|---|---|
| RB-01 | **Consent record** (Terms + Privacy acceptance with document version and timestamp) | SRS F-ACC-05 (M·MVP), S-CMP-02 | legal documents (Terms, Privacy Policy) | **Not implemented — deferred from Phase A** |
| RB-02 | **Minimum-age gate** | F-ACC-06, EC-26 | Q-14 (policy), legal | **Not implemented — deferred** |
| RB-03 | Privacy Policy, Terms, support contact published and linked in-app | F-PRV-04, F-ACC-08 | legal | open |
| RB-04 | Out-of-app account/data deletion route | F-DEL-05, Play policy (verify) | Phase D | open |
| RB-05 | Data Safety declaration matches actual data handling | S-CMP-02 | all modules | open |
| RB-06 | "Instagram" name/trademark clearance | S-CMP-04, Q-16 | counsel | open |
| RB-07 | Legal basis / jurisdictions for third-party usernames | S-CMP-03, Q-12 | counsel | open |
| RB-08 | Sign-in methods and email verification decision | Q-1, F-ACC-01..03 | owner | open |
| RB-09 | Penetration test and dependency scan clean | S-VUL-01 | Phase H | open |
| RB-10 | Hosting, backups, restore drill with deletion-ledger replay | Q-18, NF-DUR-01 | owner, Phase D/H | open |
| RB-11 | Audit retention period decided | Q-37 | owner | open |
| RB-12 | Merchant/tax setup (before billing) | Q-17 | owner | open |
Product requirements remain in the SRS (F-ACC-05/06 stay Must·MVP); this list is the release gate.
