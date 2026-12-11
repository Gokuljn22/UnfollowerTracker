# Business Rules Register

Part of the [SRS](srs.md). Rules BR-01…BR-18 are Step 1's BR-1…BR-18 (numbering zero-padded, **wording made precise, intent unchanged**). BR-19…BR-30 are **new in Step 2** and need approval (status NEW/REC).
Status codes: CONF · DER · REC · NEW · PEND:Q-nn · VERIFY (see SRS §1.4).

| ID | Rule (precise) | Status | Source | Realised by | Exceptions / notes |
|---|---|---|---|---|---|
| BR-01 | The product never requests, receives, stores or transmits an Instagram password or Instagram session credential. | CONF | P-0001 §1, §8; Step 1 BR-1 | S-AUTH-01, C-04 | None |
| BR-02 | Only files that the User supplied from Instagram's official export are processed; no unauthorised scraping or unofficial Instagram access is used. | CONF | P-0001 §8; BR-2 | C-03, C-05 | — |
| BR-03 | A User can never see, infer or modify another User's data. | CONF | P-0001 §8; BR-3 | S-ISO-01…04 | Support/Admin access: S-ISO-05 (PEND:Q-22) |
| BR-04 | Every uploaded archive is validated; archives that are malicious or exceed limits are rejected as a whole. | CONF | P-0001 §8; BR-4 | F-IMP-09…12, S-UPL | Limit values: Q-13 |
| BR-05 | A failed, cancelled or incomplete import never replaces, alters or removes previously successful data. | CONF | P-0001 §5; BR-5 | F-IMP-16…18 | — |
| BR-06 | Every number displayed is derived from the User's own stored Snapshots. No sample/placeholder data is ever shown; before any Snapshot exists the UI shows an empty state. | CONF | P-0001 §4; BR-6 | F-DSH-02/03, C-13 | — |
| BR-07 | Usernames are normalised and validated, and duplicates are removed, before any analysis. Two usernames are the same account iff equal after normalisation. | CONF (intent) · PEND:Q-9 (exact rules) | P-0001 §2; BR-7 | F-PRS-05…07 | Rename = different account (C-11) |
| BR-08 | Followers data split across several files in one export is combined into one set. | CONF | P-0001 §2; BR-8 | F-PRS-01 | — |
| BR-09 | A User can delete imported data (and, per REC, their account). | CONF | P-0001 §5, §8; BR-9 | F-DEL | Irreversible (BR-24) |
| BR-10 | The product clearly communicates what is stored and for how long. | CONF · PEND:Q-6 (actual policy) | P-0001 §8; BR-10 | F-PRV-01 | Text must equal behaviour |
| BR-11 | No fake payment functionality exists; billing is real or absent. | CONF | P-0001 §7; BR-11 | F-SUB-01 | — |
| BR-12 | A follower absent from a later Snapshot is described as "no longer present", with a visible explanation that this does not necessarily mean a manual unfollow. | CONF | P-0001 §3E; BR-12 | F-CMP-02 | Applies also to shared/exported output |
| BR-13 | Free plan: basic analytics, NFB, YDFB, Mutual, limited historical comparisons. Premium: advanced history, extended comparisons, detailed change reports, advanced analytics, additional insights. | CONF (direction) · PEND:Q-5, Q-26 (limits, allocation) | P-0001 §7; BR-13 | F-PLN-03/04, F-HIS-04 | Limits are parameters |
| BR-14 | Snapshots are ordered by Export Date, not upload date; Previous/Current are defined by that order. | REC · PEND:Q-28 | Step 1 BR-14 | F-SNP-05, F-PRS-14 | Fallback to upload time (server clock) is labelled |
| BR-15 | A Snapshot exists only for a fully successful Import; one Import → at most one Snapshot. | DER (Step 1: assumption) | BR-15 | F-SNP-01, F-IMP-17 | "Completed – no changes" creates none |
| BR-16 | Plan limits are enforced by the server, authoritatively; the client only reflects them. | REC | BR-16 | F-PLN-05 | — |
| BR-17 | Re-uploading identical content does not create duplicate history. | REC · PEND:Q-30 | BR-17 | F-SNP-06 | Q-30: identical *file* vs identical *lists* |
| BR-18 | An upload is detected, best-effort, as belonging to a different Instagram account than the Tracked Account; the User must then choose explicitly. | REC · VERIFY · PEND:Q-31 | BR-18 | F-SNP-07 | Detection may be impossible |
| BR-19 | Relationship categories are exactly: Mutual = F∩G, Not Following Back = G∖F, You Don't Follow Back = F∖G, computed on normalised usernames of one Snapshot. | NEW (formalises CONF §3 A–C) | P-0001 §3 | SRS §2.5, F-REL-01…03 | — |
| BR-20 | Snapshots are immutable after creation; they can only be deleted whole. | DER | BR-15 | F-SNP-02 | — |
| BR-21 | Comparisons and analytics never combine Snapshots of different Tracked Accounts or Users. | NEW | BR-18 | F-SNP-03 | — |
| BR-22 | Entitlement derives only from server-verified store state; a client statement never grants it. | REC | Step 1 FR-S, BR-16 | F-SUB-03, S-BIL-01 | — |
| BR-23 | A plan lapse or limit change never deletes User data; data beyond limits becomes view-restricted for at least `[LAPSE_RETENTION_DAYS]`. After that: undecided. | REC · PEND:Q-27 | EC-19 | F-SUB-08, F-PLN-07 | Conflicts with storage-limited history if Q-26 resolves to "storage limit" (RV-03) |
| BR-24 | Deletion is irreversible unless a grace window is approved. | NEW · PEND:Q-6 | — | F-DEL-08 | — |
| BR-25 | Nothing outside the Followers/Following data of an export is persisted or logged, even if the file contains it. | REC | P-0001 §8 (minimisation) | F-PRS-12 | — |
| BR-26 | Failed or cancelled Imports leave no analytics data; only status metadata may remain. | DER | BR-5 | F-IMP-18 | — |
| BR-27 | Username comparison is case-insensitive after normalisation. | NEW · PEND:Q-9 · VERIFY | — | F-PRS-05 | Instagram usernames are believed case-insensitive |
| BR-28 | The product never labels a missing follower as having "unfollowed" the User. | DER | BR-12 | F-CMP-02, AC-CMP-02 | Wording rule applies to all UI, store text and notifications |
| BR-29 | Ignoring an account is a presentation filter only; it never alters Snapshots or comparison data. | REC | FR-R11 | F-REL-09 | — |
| BR-30 | At most one non-terminal Import per Tracked Account. | NEW | EC-21 | F-IMP-07 | — |
