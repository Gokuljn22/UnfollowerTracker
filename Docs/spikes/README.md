# Technical Spikes — Protocol and Index

Spikes SP-1, SP-2 and SP-3 were **approved by the owner (P-0008, D-15)** as isolated, throw-away experiments. **Execution of SP-1 and SP-2 was approved on 2026-12-10 (P-0009); SP-3 remains blocked.** Status: SP-1 executed, SP-2 partially executed, SP-3 blocked. See [decision-register.md §5](../architecture/decision-register.md).

| ID | Spike | Plan | Gates | Status |
|---|---|---|---|---|
| SP-1 | Database: normalised snapshot model at scale | [SP-1-database.md](SP-1-database.md) | **ADR-0011 acceptance** | **Executed 2026-12-10** — [SP-1-results.md](SP-1-results.md) |
| SP-2 | Mobile native capabilities and large-list performance | [SP-2-mobile.md](SP-2-mobile.md) | ADR-0010, ADR-0013 | **Partially executed** (logic simulations only) — [SP-2-results.md](SP-2-results.md) |
| SP-3 | Parser against real Instagram exports | [SP-3-parser.md](SP-3-parser.md) | Parser design, SRS VERIFY items, NF-ACY-02 | Planned — **blocked on Q-2** (no real exports) |

## 1. Isolation rules (owner's constraints, binding)
A spike **must not**:
1. modify production source code, or add code to any production folder (`backend/`, `mobile/`, `e2e/`, `deploy/`, `.github/`);
2. create, alter or point at a production database schema or any shared/hosted database;
3. change existing configuration, CI, or deployment infrastructure;
4. use secrets, real user data, or any network service other than what the spike itself starts locally.

A spike **must**:
- keep **all code outside the repository** in a disposable sandbox directory (path recorded in the report; deleted after the report is accepted; nothing committed). Only the **report** (Markdown) and small, clearly-labelled result tables are stored here in `Docs/spikes/`;
- use a **disposable** local database instance (container or local engine) created for the spike and destroyed after it;
- use **synthetic data** (SP-1, SP-2). SP-3 uses real exports supplied by the owner: they are treated as sensitive, stored outside the repository, never committed or uploaded to any service, anonymised if possible, and securely deleted after the spike;
- record exact tool versions, hardware and environment so results are reproducible and comparable;
- be time-boxed (proposal: SP-1 5 working days, SP-2 5, SP-3 3) with a stop rule: when the pass/fail question is answered, stop.

## 2. Mandatory report structure (owner's list)
Every spike report contains, in this order:
1. **Objective and hypothesis** (falsifiable).
2. **Test scenarios and representative data** (how data was generated/obtained and why it represents reality; known gaps).
3. **Measured results** (raw tables; repeat runs; variance).
4. **Performance observations** (bottlenecks, plans, resource use).
5. **Limitations and risks** of the experiment itself (what it does **not** prove).
6. **Recommendation based on evidence** (accept / amend / reject the hypothesis; confidence level).
7. **Impact on the proposed ADRs** (exact ADR and decision affected; proposed wording change; no ADR is changed by the spike itself).
Plus a header: environment, tool versions, dates, owner of the run, sandbox path, and a confirmation checklist that the isolation rules were respected and the sandbox was destroyed.

## 3. Review and acceptance
A report is **evidence**, not a decision. The owner reviews it; ADR changes follow the normal ADR process. A failed hypothesis is a valid and valuable outcome and triggers the fallback named in the plan.
