# ADR-0015: Session model, revocation and signing-key rotation

- **Date/time:** 2026-12-11 (IST), prompt P-0014
- **Status:** **Proposed** — owner approved the Session table and revocation design for Phase A (P-0014 §4).
- **Plan:** [phase-a-implementation-plan.md §5](../development/phase-a-implementation-plan.md). **Refines:** ADR-0009 D4/D5.

## Decision
1. **Explicit `Session` entity** (`Id` = JWT `sid`, user, device, created/last-refreshed, absolute expiry, `RevokedAt/Reason`). **Refresh tokens are session-bound** (FK); a refresh can never create or extend a session beyond its absolute expiry.
2. **Revocation checks.** *Sensitive routes* (all user/role mutations and reads under admin policy, change-password, session management, account deletion): **direct database lookup on every request — revocation is effective immediately.** *All other authenticated routes:* in-memory cache, **TTL 30 s maximum** (explicit local invalidation on revoke) — revocation is observed within 30 s even on other instances. Database unavailable → 503 (fail closed).
3. **Operations:** logout (current session), revoke one session, logout everywhere, revoke-all on password change / disable / delete, reuse detection revokes the session; every revocation carries a reason and an audit event.
4. **Client contract:** revoked/expired/unknown session → `401` with `WWW-Authenticate: Bearer error="invalid_token", error_description="session_revoked"` and problem `code auth.session_revoked`; mobile wipes local data on this code (device-data-privacy.md).
5. **Signing-key rotation with controlled overlap:** tokens are signed only with the current key (`kid`); validation accepts the current key plus configured retired **public** keys during the overlap window (≥ access-token lifetime + clock skew, i.e. ≥ 16 min; recommended 24 h); rotation runbook: add new key → deploy as current while old stays in `PreviousPublicKeysPem` → wait overlap → remove old. Unknown `kid` → 401.
6. Flag `Identity:SessionChecks = Enforce | AuditOnly | Off` for emergency relaxation (Off is logged at startup and audited).

## Consequences
One PK lookup on sensitive routes; cache bounded staleness documented; session rows grow with logins (cleanup by retention job, worker needed later; expired sessions harmless meanwhile).

## Testing requirements (owner conditions)
Revoked, **expired**, **disabled-user** and **concurrent** sessions: parallel refresh races (one wins, reuse rules hold), simultaneous logout-all and refresh, concurrent revoke of the same session (idempotent), 100 parallel requests across a revoke boundary respect the 0 s (sensitive) / ≤ 30 s (cached) bounds, key rotation overlap (old-kid token valid during overlap, rejected after), tampered `sid`, deleted user token, DB-down fail-closed.
