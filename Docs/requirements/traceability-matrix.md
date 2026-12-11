# Requirements Traceability Matrix (RTM)

Part of the [SRS](srs.md). Version 0.1 (draft). Method: V = verification (T test · I inspection · A analysis · D demonstration). AC IDs are defined in SRS §11.2. "**gap**" = no acceptance criterion yet (to be written when the owning question is answered).

Traceability chain: **P-0001 requirement → Step 1 ID → SRS requirement → acceptance criterion → verification**.

## 1. Forward trace: Step 1 → SRS (completeness check)

### 1.1 Step 1 functional requirements (70) — every one is covered

| Step 1 | SRS | Step 1 | SRS | Step 1 | SRS |
|---|---|---|---|---|---|
| FR-A1 | F-ACC-01 | FR-R1 | F-REL-01, 04 | FR-M1 | F-IMM-06 |
| FR-A2 | F-ACC-02 | FR-R2 | F-REL-02 | FR-M2 | F-IMM-01, F-IMP-06 |
| FR-A3 | F-ACC-03 | FR-R3 | F-REL-03 | FR-M3 | F-IMM-02 |
| FR-A4 | F-DEL-01(c), F-DEL-05 | FR-R4 | F-CMP-01 | FR-M4 | F-IMM-03 |
| FR-A5 | F-ACC-04 | FR-R5 | F-CMP-02 | FR-M5 | F-IMM-07, F-CMP-06 |
| FR-G1 | F-GDE-01 | FR-R6 | F-CMP-03 | FR-M6 | F-IMM-04, 05, F-DEL-01 |
| FR-G2 | F-GDE-02 | FR-R7 | F-REL-05 | FR-M7 | F-IMM-06 |
| FR-G3 | F-GDE-07 | FR-R8 | F-REL-06 | FR-M8 | F-SNP-09, F-IMM-04 |
| FR-G4 | F-GDE-06 | FR-R9 | F-REL-07 | FR-S1 | F-PLN-01…04 |
| FR-G5 | F-GDE-08 | FR-R10 | NF-PERF-04…06, NF-SCL-03 | FR-S2 | F-SUB-01 |
| FR-G6 | F-GDE-03 | FR-R11 | F-REL-09 | FR-S3 | F-SUB-02, 07 |
| FR-I1 | F-IMP-01, 04 | FR-R12 | F-PRS-04, F-REL-04 | FR-S4 | F-SUB-06 |
| FR-I2 | F-IMP-03, 09…12 | FR-R13 | F-REL-10 | FR-S5 | F-SUB-04, 05, 08 |
| FR-I3 | F-PRS-01, 02 | FR-D1 | F-DSH-01 | FR-S6 | F-SUB-09 |
| FR-I4 | F-PRS-01 | FR-D2 | F-DSH-04 | FR-P1 | F-PRV-01 |
| FR-I5 | F-PRS-03 | FR-D3 | F-DSH-05 | FR-P2 | F-DEL-01 |
| FR-I6 | F-PRS-04…07 | FR-D4 | F-DSH-02, 03 | FR-P3 | F-PRV-04, F-ACC-08 |
| FR-I7 | F-IMP-13, 14 | FR-D5 | F-DSH-07 | FR-P4 | F-DEL-07 |
| FR-I8 | F-IMP-16…18 | FR-D6 | F-DSH-06 | FR-P5 | F-SUP-01 |
| FR-I9 | F-PRS-10 | FR-D7 | F-CMP-07 | FR-P6 | F-NTF-02 |
| FR-I10 | F-PRS-14, F-SNP-05 | FR-H1 | F-HIS-01, 02 | | |
| FR-I11 | F-IMP-05 | FR-H2 | F-CMP-04, 05 | | |
| FR-I12 | F-IMP-02 | FR-H3 | F-CMP-06 | | |
| FR-I13 | F-IMP-04, 18 | FR-H4 | F-HIS-04 | | |
| | | FR-H5 | F-HIS-03 | | |
| | | FR-H6 | F-HIS-05 | | |

### 1.2 Step 1 business rules (18) → see [business rules register](business-rules-register.md): BR-1…18 map 1:1 to BR-01…18.

### 1.3 Step 1 edge cases (27) and failure scenarios (16)

| Step 1 | SRS | Step 1 | SRS | Step 1 | SRS |
|---|---|---|---|---|---|
| EC-1 | F-CMP-07, F-DSH-03 | EC-10 | F-PRS-11 | EC-19 | F-SUB-08, F-PLN-07 |
| EC-2 | F-SNP-06 | EC-11 | F-PRS-07 | EC-20 | F-IMM-04, F-SNP-09 |
| EC-3 | F-SNP-05 | EC-12 | F-PRS-05, 06 | EC-21 | F-IMP-07 |
| EC-4 | F-SNP-07 | EC-13 | F-PRS-16 | EC-22 | **F-IMP-19** (added) |
| EC-5 | F-PRS-09 | EC-14 | F-PRS-10 | EC-23 | F-IMP-05, 13 |
| EC-6 | F-CMP-09, 10, C-11 | EC-15 | F-PRS-08 | EC-24 | F-REL-06 |
| EC-7 | F-CMP-02 | EC-16 | F-IMP-11 | EC-25 | F-PRS-14 (server clock) |
| EC-8 | none — no data effect (private/public switch); noted in assumptions A-15 | EC-17 | F-IMP-03, 10 | EC-26 | F-ACC-06 |
| EC-9 | F-SNP-08 | EC-18 | F-PRS-03, NF-MNT-01 | EC-27 | F-REL-09 |

| Step 1 | SRS | Step 1 | SRS |
|---|---|---|---|
| ERR-1 | F-IMP-09, 15 | ERR-9 | NF-RLB-03, F-IMM-02 |
| ERR-2 | F-PRS-01, 02, 10 | ERR-10 | **F-IMP-20** (added) |
| ERR-3 | F-PRS-08 | ERR-11 | F-SUB-03 |
| ERR-4 | F-PRS-13 | ERR-12 | F-SUB-06, F-SUP-01 |
| ERR-5 | F-IMP-10…12, S-UPL | ERR-13 | F-IMP-08, S-API-01 |
| ERR-6 | F-IMP-03 | ERR-14 | F-DEL-04 |
| ERR-7 | F-IMP-05 | ERR-15 | NF-PERF-05 (amended) |
| ERR-8 | F-DSH-09, NF-RLB | ERR-16 | S-AUTH-02…04, S-API-01 |

### 1.4 Step 1 NFRs and risks

| Step 1 | SRS |
|---|---|
| NFR-P1/P2 | NF-PERF-01…10 |
| NFR-S1 | NF-SCL-01…03 |
| NFR-A1 | NF-ACY-01…04 |
| NFR-R1, R2, D1 | NF-RLB-01…06, NF-DUR-01 |
| NFR-SEC1, PRV1 | S-* (§9) |
| NFR-U1, U2 | NF-USE-01…05 |
| NFR-ACC1 | NF-A11Y-01 |
| NFR-L1, C1 | NF-LOC-01, NF-CMPT-01 |
| NFR-M1, O1 | NF-MNT-01/02, NF-OBS-01/02 |
| NFR-I1 | NF-RLB-06 |
| NFR-CMP1 | S-CMP-01…06 |
| R-1 | C-10, NF-MNT-01, F-PRS-13 |
| R-2 | F-DSH-07, NF-ACY-04, F-CMP-09 |
| R-3 | S-CMP-01/02/04 |
| R-4 | F-CMP-02, F-SNP-08 |
| R-5 | F-GDE-05, NF-USE-01 |
| R-6 | S-PRV, S-CMP-03 |
| R-7 | S-UPL, F-IMP-10…12 |
| R-8…R-12 | F-PLN-02 (parameterised), Q-4/Q-5 |

## 2. Backward trace: SRS requirement → acceptance → verification

Priority and status are in the SRS tables and are not repeated here.

### 2.1 Functional

| SRS requirement | Acceptance criteria | V |
|---|---|---|
| F-ACC-01, 04, 05 | AC-ACC-01 | T |
| F-ACC-02 | AC-ACC-01 (session persistence step: **gap** — add on Q-1) | T |
| F-ACC-03 | AC-ACC-02 | T |
| F-ACC-06 | gap (Q-14) | T |
| F-ACC-07 | gap (Later) | T |
| F-ACC-08 | AC-GDE-01 (policy reachable) — partial | I |
| F-GDE-01…04 | AC-GDE-01 | I |
| F-GDE-05…08 | AC-GDE-01 (05, 07); 06 gap; 08 gap | I/D |
| F-IMP-01, 06, 13, 14 | AC-IMP-01 | T |
| F-IMP-02 | gap (R1.1) | T |
| F-IMP-03 | AC-IMP-05 | T |
| F-IMP-04 | AC-IMP-08, AC-IMP-10 | T/D |
| F-IMP-05, 20 | AC-IMP-08 | T |
| F-IMP-07 | AC-IMP-09 | T |
| F-IMP-08 | gap (Q-33) | T |
| F-IMP-09, 11 | AC-IMP-05, AC-IMP-06 | T |
| F-IMP-10, 12 | AC-IMP-06 | T |
| F-IMP-15 | AC-IMP-05 | T/I |
| F-IMP-16, 17, 18 | AC-IMP-07, AC-IMP-10 | T |
| F-IMP-19 | gap (add manual test case) | T |
| F-PRS-01, 02 | AC-IMP-01, AC-IMP-02 | T |
| F-PRS-03 | AC-IMP-01 + NF-ACY-02 corpus | T |
| F-PRS-04, 05 | AC-IMP-01 (Q-9 pending for 05) | T |
| F-PRS-06, 07 | AC-IMP-04 | T |
| F-PRS-08, 10 | AC-IMP-05 | T |
| F-PRS-09 | gap (RD-17 case) | T |
| F-PRS-11 | gap (R1.1) | T |
| F-PRS-12 | AC-SEC-02 | T |
| F-PRS-13 | AC-IMP-05 (unsupported structure) — partial | T |
| F-PRS-14 | gap (Q-28) | T |
| F-PRS-15 | AC-IMP-01 | T |
| F-PRS-16 | gap (Q-9) | T |
| F-SNP-01, 02 | AC-IMP-01 | T/A |
| F-SNP-03, 04 | AC-ISO-01 (account scoping) + gap for limit (Q-4/Q-5) | T |
| F-SNP-05, 09 | AC-SNP-01, AC-CMP-05 | T |
| F-SNP-06 | AC-SNP-02 | T |
| F-SNP-07 | AC-SNP-04 | T |
| F-SNP-08 | AC-SNP-03 | T |
| F-REL-01…03 | AC-REL-01 | T |
| F-REL-04 | AC-REL-04 | I |
| F-REL-05 | AC-REL-02 | T |
| F-REL-06 | AC-REL-03 | T/D |
| F-REL-07, 08, 10 | gap | T |
| F-REL-09 | AC-REL-05 | T |
| F-CMP-01…05 | AC-CMP-01 | T |
| F-CMP-02 (notice) | AC-CMP-02 | I |
| F-CMP-06 | AC-CMP-01, AC-HIS-01 | T |
| F-CMP-07 | AC-CMP-03 | T |
| F-CMP-08 | AC-CMP-04 | T |
| F-CMP-09 | AC-CMP-02 (partial); NF-ACY-04 | I |
| F-CMP-10, 11 | gap | T |
| F-DSH-01…03 | AC-DSH-01 | T/I |
| F-DSH-04 | gap (visual elements: design review) | I |
| F-DSH-05 | AC-DSH-02 | T |
| F-DSH-06 | gap | T |
| F-DSH-07 | AC-DSH-03 | T |
| F-DSH-08, 09 | gap (Q-4, Q-21) | T |
| F-HIS-01, 02 | AC-IMM-01 (partial) | T |
| F-HIS-03 | gap (R1.2) | T |
| F-HIS-04, 06 | AC-HIS-01 (values pending Q-5/Q-26) | T |
| F-HIS-05 | gap (Q-5) | T |
| F-IMM-01, 02 | AC-IMM-01 | T |
| F-IMM-03 | AC-IMM-02 (mechanism Q-10) | T |
| F-IMM-04 | AC-CMP-05, AC-DEL-01 (semantics Q-11) | T |
| F-IMM-05 | AC-DEL-01 | T |
| F-IMM-06, 07 | AC-DSH-02, AC-CMP-01 | D/T |
| F-PLN-01…04 | AC-HIS-01 (limits); feature allocation **gap** (Q-5, Q-26) | T/I |
| F-PLN-05 | AC-HIS-01 | T |
| F-PLN-02, 06, 07 | gap; AC-SUB-02 (07) | T |
| F-SUB-01 | AC-SUB-04 | I/T |
| F-SUB-02, 07 | gap (UI inspection at R1.2) | I |
| F-SUB-03, 05 | AC-SUB-01 | T |
| F-SUB-04, 08 | AC-SUB-02 | T |
| F-SUB-06 | AC-SUB-03 | T |
| F-SUB-09, 10 | gap (Q-5, Q-39) | T |
| F-SUB-11 | AC-DEL-02 | T |
| F-DEL-01…03 | AC-DEL-01, AC-DEL-02 | T/A |
| F-DEL-04 | AC-DEL-03 | T |
| F-DEL-05 | AC-DEL-02 | D |
| F-DEL-06, 07, 08 | gap | I |
| F-PRV-01 | AC-PRV-01 | I |
| F-PRV-02, 03, 04 | AC-PRV-01 (extend) | I |
| F-NTF-01…03 | gap (Q-8) | T |
| F-SUP-01…03 | gap | I |

### 2.2 Non-functional, security, constraints

| SRS requirement | Acceptance / evidence | V |
|---|---|---|
| NF-PERF-01…03 | AC-IMP-03 (RD-03); load test for 01/03 | T |
| NF-PERF-04…06 | AC-IMP-03, AC-REL-02; device benchmark | T |
| NF-PERF-07…10 | benchmark protocol (to define in test strategy) | T |
| NF-RLB-01, DUR-01 | monitoring evidence / DR exercise | A/D |
| NF-RLB-02, 03 | AC-IMP-07 | T |
| NF-RLB-04 | AC-IMP-07 (fault injection) | T |
| NF-RLB-05 | store/pre-launch vitals | A |
| NF-RLB-06 | gap (Q-21) | T |
| NF-ACY-01, 03 | AC-CMP-01, AC-REL-01 | T |
| NF-ACY-02 | corpus run (Q-2) | T |
| NF-ACY-04 | inspection of comparison screens | I |
| NF-SCL-01…03 | load test (parameters Q-13) | T/A |
| NF-USE-01 | AC-NFR-01 | D |
| NF-USE-02…05 | design/UX review checklist | I |
| NF-A11Y-01 | AC-NFR-02 | T/I |
| NF-LOC-01, CMPT-01 | inspection; device matrix | I/T |
| NF-MNT-01, 02 | process evidence; CI record | A/I |
| NF-OBS-01, 02 | AC-SEC-02 (no PII) + alert rule review | I |
| S-AUTH-01 | AC-SEC-01 | I |
| S-AUTH-02…05 | AC-ACC-03 (03); others gap (design review + test) | T/I |
| S-ISO-01…04 | AC-ISO-01 | T |
| S-ISO-05 | gap (Q-22) | I |
| S-UPL-01…04 | AC-IMP-06 | T |
| S-UPL-05 | gap (Q-41) | A |
| S-CRY-01, 02 | gap (security review; Q-18 for 02) | I/A |
| S-LOG-01 | AC-SEC-02 | T |
| S-LOG-02 | gap (audit-event checklist) | I |
| S-API-01 | gap (rate-limit tests) | T |
| S-SEC-01 | repository secret scan | T |
| S-VUL-01 | scan and pen-test reports | A |
| S-BIL-01 | AC-SUB-01 | T |
| S-PRV-01…03 | AC-PRV-01, AC-SEC-02, AC-DEL-01 | I/T |
| S-CMP-01…06 | pre-submission compliance checklist; legal sign-off | I |
| C-01…C-13 | inspection of design/architecture conformance (constraints are tested by architecture review) | I |

## 3. Coverage summary

| Measure | Value |
|---|---|
| Step 1 functional requirements traced forward | 70 / 70 |
| Step 1 business rules traced | 18 / 18 |
| Step 1 edge cases with an SRS requirement | 26 / 27 (EC-8 = no behaviour needed) |
| Step 1 failure scenarios with an SRS requirement | 16 / 16 |
| SRS requirements (F 140 · NF 36 · S 32 · C 13) | 221 |
| Acceptance criteria defined | 47 (AC-*) |
| SRS requirements with **no** acceptance criterion yet ("gap") | listed above; most are blocked by an open question or are later-release items |


Every "gap" row is a deliberate to-do for SRS v0.2; each cites the question or release that blocks it.
