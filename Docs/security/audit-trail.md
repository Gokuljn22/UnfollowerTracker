# Audit Trail — Integrity, Access, Retention, Failure Behaviour (Identity, Phase A)

- **Status:** PROPOSED design (P-0014). Interim, Identity-local implementation behind an `IAuditLog` port; the target (Audit module fed by outbox events) depends on **D-09, still open**.

## 1. Purpose and content
Security-relevant facts only (SRS S-LOG-02): the fixed event catalogue in [phase-a plan §6](../development/phase-a-implementation-plan.md). Each entry stores event id, time, type, actor id, subject id (user or role), correlation id and ≤ 1 KB of enums/ids. **Never stored:** email, display name, password, tokens, refresh/idempotency keys, IP address, user agent, usernames from any list.

## 2. Integrity — what is and is not guaranteed
| Guarantee | Mechanism |
|---|---|
| An audit entry exists iff the change committed | written in the **same database transaction** as the change |
| The running API cannot alter history | the API login has `SELECT, INSERT` only on `AuditEntry` (`DENY UPDATE, DELETE`; script `02`), no DDL, no ownership; verified by tests and `03-verify.sql` |
| Misuse is detectable | entries have increasing ids and a per-row sequence; gaps and out-of-order times are flagged by a periodic integrity check (planned with the worker) |
**Not guaranteed — stated plainly:** the table is **access-controlled, not absolutely immutable**. Anyone with administrative rights on the SQL Server or database (sysadmin, `db_owner`, the migrator login, a restore from backup) can alter or delete rows. Tamper-evidence beyond that (hash chaining, write-once/append-only storage, shipping to an external log) is a later option, decided with hosting (Q-18) and Q-37; until then the audit trail must not be described as tamper-proof in any user-facing or compliance text.

## 3. Access
| Principal | Access |
|---|---|
| API login | insert, select (needed to read back); no endpoint exposes the table in Phase A |
| Migrator login | structure only; used by deployment, not runtime |
| Database administrators | full (documented risk above); administrative reads should be logged by the platform (SQL Server audit) when hosting is chosen |
| Application admins (role `Admin`) | **no access** in Phase A; any future viewer is read-only, requires a new decision, and is itself audited |

## 4. Retention and deletion
Proposal 12 months (Q-37 open). Purge needs a job (worker, D-09), so Phase A purges nothing. Entries hold only pseudonymous ids and survive account deletion by design (no personal data); this is stated in the privacy documentation. Backups follow the backup retention (`DELETE_BACKUP_DAYS`).

## 5. Failure behaviour
| Failure | Behaviour |
|---|---|
| Audit insert fails | the whole transaction fails — **no change without audit** (fail closed for state changes) |
| Read of audit data fails | no user-facing effect in Phase A |
| Audit table unavailable | state-changing endpoints return 503 and are retried safely thanks to idempotency |
| Database restore | entries after the restore point are lost with the rest of the data (RPO); documented in the restore runbook |

## 6. Moving to events (D-09)
Same event shape as the future integration events; swapping the adapter to "write outbox event" and letting the Audit module store them is a port change plus (optional) back-fill. See ADR-0014 §6 for table-placement portability.
