# CI Pipeline (Phase A / A2)

- **File:** `.github/workflows/ci.yml` (+ `.github/dependabot.yml`). **Status:** written and every command verified locally; **cannot run remotely** because no repository exists yet (owner has not approved `git init` or a remote; platform not yet confirmed — GitHub Actions is the direction).
| Job | What it enforces | Verified locally |
|---|---|---|
| build-test | locked restore, build with warnings as errors, `dotnet format --verify-no-changes`, unit + architecture tests, coverage artefact | yes |
| integration | SQL Server 2022 container (random password generated at run time, masked), integration tests via `TEST_SQL_CONNECTION` | tests yes (LocalDB); container steps **no** |
| security | `dotnet list package --vulnerable --include-transitive` fails on any finding; gitleaks secret scan; dependency-review on PRs | vulnerability scan yes; others **no** |
| contract | regenerate OpenAPI and `git diff --exit-code openapi/v1.json` (skipped with a notice until the file exists in step A7) | **no** (A7) |
| migrations | no pending model changes; idempotent script generated and applied twice to an empty database; script uploaded as artefact | yes (script applied twice on LocalDB) |
**Not in Phase A:** deployment, required-check/branch protection, release pipeline. Reproducibility: lock files committed, `--locked-mode` restore. To fix after the repository exists: pin the gitleaks image version, enable Dependabot alerts, add required checks.
**Developer parity:** the same commands run locally from `backend/` (`dotnet restore --locked-mode`, `dotnet build -warnaserror`, `dotnet format --verify-no-changes`, `dotnet test`, `dotnet list package --vulnerable --include-transitive`, `dotnet ef migrations has-pending-model-changes`).
