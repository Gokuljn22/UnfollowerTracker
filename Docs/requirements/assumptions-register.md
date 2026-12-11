# Assumptions Register

Part of the [SRS](srs.md). An assumption is **not** a confirmed requirement. Each should be validated or converted into a decision. "Impact if wrong" guides priority of validation.

Step 1 assumptions (tagged [A] there) are carried forward; new Step 2 assumptions are marked *(new)*.

| ID | Assumption | Origin | Affects | Impact if wrong | Validation method | Status |
|---|---|---|---|---|---|---|
| A-01 | Followers/following records contain username, a profile link and a timestamp and **no** avatar, display name or bio. | PUA §12 | F-REL-04, F-PRS-04 | Medium (more data = better UX; privacy implications if more is present) | Inspect real exports (Q-2) | Unverified |
| A-02 | Export layout: followers split over numbered JSON files; following in one file; folder paths vary by version/locale. | PUA §12 | F-PRS-01…03 | High | Real exports (Q-2) | Unverified |
| A-03 | The export has no stable account ID; username is the identity. | PUA §12 | C-11, F-CMP-09/10 | High (rename accuracy) | Real exports | Unverified |
| A-04 | The export (or its files) carries a usable export/creation date. *(new emphasis)* | PUA §12 / SRS | F-PRS-14, BR-14 | High (ordering) | Real exports; Q-28 | Unverified |
| A-05 | The "All time" choice makes the Followers/Following lists complete (no date filtering of lists). | PUA §12 | F-GDE-02, F-SNP-08 | High (false "lost followers") | Real exports at differing ranges | Unverified |
| A-06 | Instagram needs minutes to days to prepare an export. | PUA §9.1 | F-GDE-05 | Medium | Observation | Unverified |
| A-07 | Usernames are case-insensitive, ≤ 30 chars of letters/digits/"."/"_". | PUA §12 | F-PRS-05/06, BR-27 | Medium | Instagram help pages, real exports | Unverified |
| A-08 | Typical lists are 200–5,000 entries; heavy accounts 100k–1M+. | PUA §16 | NF-PERF, NF-SCL | Medium | Market research; Q-13 | Unverified |
| A-09 | Only the end User role exists in MVP; no admin tooling. | PUA §7 | S-ISO-05 | Low–Medium | Q-22 | Open |
| A-10 | Out of scope: iOS, web client, other networks, acting on Instagram, content analytics, team features. | PUA §5.3 | Scope | Medium | Q-25 / owner | Awaiting confirmation |
| A-11 | The uploaded ZIP is discarded when processing ends. | PUA §16 / existing security doc | F-IMP-*, §7.3 | High (conflicts with retry – RV-01) | Q-6, Q-10 | Awaiting decision |
| A-12 | Apps in this category face extra Google Play scrutiny; account-deletion and data-safety requirements apply. | PUA §18 | S-CMP-01/02, F-DEL-05 | High (publication) | Read current Play policy text | Unverified |
| A-13 | Digital subscriptions in the app must use Google Play Billing; states include grace/hold/refund. | PUA §18 | F-SUB | High | Play documentation | Unverified |
| A-14 | The owner is India-based; Indian law (DPDP Act 2023) may apply along with others depending on Users. | PUA §18 | S-CMP-03 | High | Legal counsel; Q-12 | Unverified |
| A-15 | Personal and creator/business, public and private, accounts export in the same format. | PUA §12 | F-PRS | Low–Medium | Real exports | Unverified |
| A-16 | Users will accept a manual, multi-step export as the price of privacy/safety. *(new)* | SRS | Business case; NF-USE-01 | High (activation, R-5) | User research / MVP test | Unverified |
| A-17 | Users understand "no longer present" ≠ "unfollowed" when told. *(new)* | SRS | F-CMP-02 | Medium (trust, support load) | Usability test | Unverified |
| A-18 | A User analyses one Instagram account in MVP; more accounts come later/premium. *(new, from Q-4)* | SRS | F-SNP-04 | High if wrong | Q-4 | Open |
| A-19 | Reference device/network (mid-range Android ≤ 4 GB RAM; 4G ≈ 10 Mbps/50 ms) represents the launch audience. *(new)* | SRS §8 | NF-PERF | Medium | Market/device data | Proposal |
| A-20 | Notifications are not required for MVP; status on return suffices. *(new)* | SRS F-NTF-03 | F-IMM-02 | Low | Q-8 | Open |
| A-21 | Entitlement checks need network connectivity; the app does not grant premium offline. *(new)* | SRS | F-PLN-05, Q-21 | Medium | Q-21 | Proposal |
| A-22 | Failed-import metadata may be kept 90 days without a privacy issue. *(new)* | SRS §7.3 | Privacy text | Low | Q-6 | Proposal |
| A-23 | The client and server may be developed from one requirement set without separate offline-first requirements. *(new)* | SRS | NF-RLB-06 | Medium | Q-21 | Proposal |
