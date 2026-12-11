# API Documentation

> **Status: PARTIALLY IMPLEMENTED (2026-12-10, P-0010).** Only the Identity endpoints below exist. The catalogue must stay in sync with the implemented API (OpenAPI document available in Development at `/openapi/v1.json`).

## Conventions (agreed direction, not implemented)
- REST over HTTPS, JSON. Hosted in `Hosts/Api`; endpoints grouped per module under `Endpoints/<Module>`.
- **Versioning:** URL segment (`/api/v1/...`); breaking changes require a new version; the mobile app sends its supported version.
- **Auth:** JWT bearer access token (short-lived) + rotating refresh token; every endpoint authenticated except registration/login/refresh/health. Token details: [security](../security/overview.md).
- **Errors:** RFC 9457 `application/problem+json` with a stable machine-readable `code`. Validation errors list fields. No stack traces or internal details.
- **Pagination:** cursor or page-based with a server-side maximum page size.
- **Uploads:** size limit enforced at the edge and in the handler; returns `202 Accepted` with an import id; status is polled.
- **Rate limiting:** per user and per IP; stricter on auth and upload endpoints. Exact limits *pending*.
- **Idempotency:** upload and purchase-related operations accept an idempotency key.

## Endpoint catalogue (implemented)
All paths under `/v1`. JSON. Errors: `application/problem+json` with `status`, `title`, `code` (stable), `traceId` for 5xx. 422 = validation/business rule, 409 = conflict, 404 also for "not yours" resources (when ownership applies), 429 on auth rate limit.
| Method & path | Auth | Request → Success | Notable error codes |
|---|---|---|---|
| POST /auth/register | anonymous, rate-limited | {email, password, displayName?} → 201 {accessToken, accessTokenExpiresAt, refreshToken} | user.email_invalid, user.password_too_short, user.email_taken (409) |
| POST /auth/login | anonymous, rate-limited | {email, password, deviceId?} → 200 tokens | auth.invalid_credentials (401), auth.locked_out, auth.account_disabled |
| POST /auth/refresh | anonymous, rate-limited | {refreshToken, deviceId?} → 200 tokens (rotated) | auth.invalid_refresh_token (401) |
| POST /auth/logout | anonymous | {refreshToken} → 204 (idempotent) | — |
| POST /auth/change-password | bearer | {currentPassword, newPassword} → 204; all sessions revoked | user.current_password_wrong |
| GET /users/me | bearer | → 200 user | — |
| GET /users?limit&cursor&search | Admin | → 200 {items, nextCursor} (keyset, limit ≤ 100) | page.cursor_invalid |
| GET /users/{id} | Admin | → 200 user | user.not_found |
| POST /users | Admin | {email, password, displayName?, roleIds?} → 201 | user.email_taken, role.unknown |
| PUT /users/{id} | Admin | {email, displayName?, status: Active\|Disabled} → 200 | user.cannot_disable_self, user.last_admin, user.status_invalid |
| PUT /users/{id}/roles | Admin | {roleIds} → 200 | user.cannot_demote_self, user.last_admin, role.unknown |
| DELETE /users/{id} | Admin | → 204 | user.cannot_delete_self, user.last_admin |
| GET /roles, GET /roles/{id} | Admin | → 200 role {id,name,description,isSystem,userCount} | role.not_found |
| POST /roles | Admin | {name, description?} → 201 | role.name_taken, role.name_invalid |
| PUT /roles/{id} | Admin | {name, description?} → 200 | role.system_immutable, role.name_taken |
| DELETE /roles/{id} | Admin | → 204 | role.system_immutable, role.in_use |
| GET /health | anonymous | → 200 | — |
Not yet implemented from the conventions above: `Idempotency-Key`, ETag/conditional reads, version-support policy headers.

## API change history
| Date | Version | Change |
|---|---|---|
| 2026-12-10 | v1 (initial) | Identity endpoints added (auth, users, roles) — P-0010 |
