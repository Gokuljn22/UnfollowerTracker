# Security and Privacy

> **Status: PLANNED — security controls below are design intent, none are implemented.** Never record real secrets, tokens or credentials in this repository or its docs.

## Principles
- The app never asks for, receives or stores an Instagram password; no scraping; only user-provided export files are processed.
- Collect the minimum: usernames and timestamps from the export. The original ZIP is deleted after processing.
- A user can never reach another user's data.

## Threats and planned mitigations
| Threat | Planned mitigation |
|---|---|
| Zip bomb / decompression attack | Limit compressed size, total uncompressed size, per-entry size, entry count, compression ratio; abort on breach |
| Zip-slip / path traversal | Never extract to disk; read only whitelisted entries by name from the stream; reject entries with `..`, absolute paths or symlinks |
| Malicious or huge JSON | Streaming reader, max size and nesting depth, strict schema detection, reject on unknown/invalid structure |
| Non-ZIP content disguised as ZIP | Validate by content (magic bytes), not extension/MIME alone |
| Parser abuse starving the API | Parsing runs in the Worker with CPU/memory limits ([ADR-0005](../adr/0005-api-and-worker-hosts.md)) |
| Cross-user data access (IDOR) | `UserId` taken only from the validated token, applied through central query scoping; automated cross-user tests |
| Credential attacks | Strong password hashing (Argon2id or PBKDF2 via ASP.NET Identity with a modern work factor — decision pending), lockout/throttling, rate limiting |
| Token theft | Short-lived access tokens, rotating refresh tokens with reuse detection, secure storage on device (Android Keystore) |
| Forged purchases | Server-side verification with Google Play; entitlements derive only from verified state |
| Secret leakage | Secrets via environment/secret store, never in source or docs |
| Sensitive data in logs | Structured logging with redaction; no usernames lists, tokens or file contents in logs |

## Data protection
- TLS everywhere; database and backups encrypted at rest (hosting-dependent, *pending*).
- Audit log (Audit module) records security-relevant events with minimal data.
- Mobile: tokens only in secure storage; optional app lock (*future*).

## Privacy and deletion
- Users can delete imported data and delete their account; deletion fans out to every module via `UserDeletionRequested`.
- Retention policy and user-facing privacy text: *pending*, must be written before any Play Store submission (also Data Safety form, privacy policy).
- Third-party usernames are personal data: processed only for the owner user, never shared, never used for analytics.

## Open items
Password hashing choice; JWT lifetimes; social sign-in; scanning of uploads (AV) — to be decided in ADRs before implementation.
