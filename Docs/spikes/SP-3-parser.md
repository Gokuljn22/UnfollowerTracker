# SP-3 — Parser against real Instagram exports

- **Status:** BLOCKED (owner, P-0009: until suitable real samples exist and their use is authorised). **Blocked on Q-2**: the repository has no real or anonymised exports, and every statement in the SRS about export content is marked VERIFY.
- **Protocol:** [README.md](README.md). **Real-data handling rules (stricter):** exports are supplied by the owner, stored outside the repository on an encrypted disk, never committed, never uploaded to any service (including AI services), never shared; anonymise (replace usernames with random equivalents preserving structure, case, length and Unicode properties) before wider use; delete the originals when the report is accepted.
- **Related:** SRS F-PRS-*, NF-ACY-02, assumptions A-01…A-07, A-15, [import-file-lifecycle.md](../architecture/import-file-lifecycle.md), ADR-0009 (open/closed parser readers).

## 1. Objective and hypotheses
Replace assumptions about Instagram's export with evidence and test whether the proposed parser approach (content-based identification, streaming read, whitelist, normalisation, duplicate/invalid handling) works on real files.

| H | Hypothesis | Pass criterion |
|---|---|---|
| H1 | Followers and following data can be identified **by structure**, independent of folder names and locale | 100 % of the corpus identified correctly |
| H2 | Followers split across several files are combined without loss or duplication | exact set equality with a manual/independent count on each file set |
| H3 | Each entry yields a username and, where present, a profile link and timestamp (A-01) | field-presence table by export |
| H4 | The export (or its files) carries a usable export date (A-04) | availability rate; if low, F-PRS-14 fallback is the norm |
| H5 | "All time" produces complete lists; date-limited exports produce detectably smaller lists (A-05) | comparison of exports taken with different ranges |
| H6 | Username patterns match assumptions (A-07), including case, length, characters, URL forms, mojibake/encoding anomalies | violations catalogued; normalisation rules (Q-9) validated |
| H7 | HTML-format exports are reliably distinguishable from JSON ones | detection rate |
| H8 | Streaming parse stays within memory/time limits at the largest available export; synthetic scale-up to 10⁶ entries is extrapolated | NF-PERF-01…03 targets, memory ≤ Worker budget |
| H9 | Hostile archive set (zip bomb, traversal, encrypted, nested, deep JSON) is rejected without side effects | 100 % rejected; no writes outside the sandbox |
| H10 | Parser failure categories map cleanly to user-facing categories (F-IMP-15) | mapping table complete |
| H11 | Account identity hints (A-03, BR-18) exist in the export | presence table |

## 2. Corpus (minimum, per NF-ACY-02 proposal CORPUS_MIN = 30, but the spike can start smaller)
Variety required: several accounts (personal, creator/business, private/public), small to very large follower counts, different UI languages/locales, at least two export dates months apart for the **same** account (to test comparisons and renames), different "date range" selections, HTML vs JSON, and one export containing extra categories (e.g. a user who selected more than followers/following) to test the whitelist.
Synthetic additions: generated variants (renamed keys, reordered fields, missing fields, split files) for robustness only — never as evidence of real-world format.

## 3. Method
Parse with a throw-away implementation of the proposed approach (kept outside the repository); compare against independent ground truth (manual counts, a second independent script, and in-app counts as shown by Instagram where the owner can verify); record every deviation; classify differences as parser bug, format variation, or data quirk.

## 4. Decision rules
| Outcome | Consequence |
|---|---|
| H1–H4, H6–H7 pass | SRS VERIFY items for these facts can be converted to confirmed facts (through the change history), parser design stands |
| H4 fails | Export-date fallback becomes the primary rule; revisit ordering semantics (BR-14, Q-28) |
| H5 shows list truncation by date range | Guide wording and anomaly warnings (F-SNP-08) become critical; may add detection requirement |
| H6 reveals encoding issues | Define normalisation/collation before schema freeze (Q-9, ADR-0011) |
| H11 finds identity hints | Strengthen BR-18/F-SNP-07; else keep best-effort language |

## 5. Outputs
Report per [README.md §2](README.md); a **format-facts table** (field presence, file names/paths by export version, date availability, encoding quirks); recommended parser rules; list of SRS requirements/assumptions to confirm or change (feeds the change history, not applied automatically); impact on ADR-0009 (parser readers), ADR-0011 (username type/collation), ADR-0012 (ingestion limits).

## 6. Risks
Small or unrepresentative corpus; one owner's accounts bias; Instagram changing the format after the spike (the corpus becomes the regression suite — NF-MNT-02); privacy risk of handling real exports (rules above).

## 7. Results
*Not executed — awaiting sample exports (Q-2).*
