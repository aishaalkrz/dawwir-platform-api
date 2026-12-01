# Database operations

Security and release requirements: [SECURITY.md](../../SECURITY.md). Use .NET 10 SDK, SQL Server, EF Core 10.0.12 and SSMS (or the established SQL execution workflow). Keep credentials, personal data and backups out of Git.

## Installation and existing schemas

1. Explicitly configure/confirm `ConnectionStrings:DefaultConnection` through User Secrets or environment (`ConnectionStrings__DefaultConnection`); never assume the application default is a safe test target.
2. Select the API project and apply EF migrations with `Update-Database` in Visual Studio Package Manager Console. The consolidated initial migration is `20261128134136_InitialCreate`; also apply `20261129172919_AddUserSecurityStamp` before deploying current JWT validation.
3. Execute `01-seed-data.sql` against that database (5 scoped roles, 23 categories, 104 skills).
4. Optionally execute `02-demo-data.sql` for isolated demonstrations (12 fictional companies, 40 jobs, 40 job-category and 80 job-skill relationships).

For an existing database, back up and validate schema compatibility before registering the consolidated initial migration. Never edit migration history without schema validation. Historical migrations remain in `docs/database/LegacyMigrations`; `schema_create.sql` is historical and must not be executed alongside the new initial migration. No automatic seeding/provisioning occurs.

## Explicit CLI provisioning

Provisioning is disabled by default and exits before web-host startup: exit 0 on success, 1 on failure. It neither migrates nor seeds. Run from the repository root only after schema/seed prerequisites exist. Demo provisioning requires exactly one **Active** `Nawa Digital` with email `demo-company-1@example.invalid`, System/User and Company/Owner, HR, Recruiter roles. Admin provisioning requires System/Admin, independently of demo company data. IDs are resolved dynamically.

Connection precedence is base appsettings → User Secrets → environment. The CLI does **not** load environment-specific appsettings or launch profiles; User Secrets load regardless of `ASPNETCORE_ENVIRONMENT`. All opt-ins, provisioning passwords and administrator email come **only** from User Secrets/environment, never appsettings or CLI arguments.

| User Secrets key | Environment variable |
| --- | --- |
| `Provisioning:Demo:Enabled` | `Provisioning__Demo__Enabled` |
| `Provisioning:Demo:SeekerPassword` | `Provisioning__Demo__SeekerPassword` |
| `Provisioning:Demo:OwnerPassword` | `Provisioning__Demo__OwnerPassword` |
| `Provisioning:Demo:HrPassword` | `Provisioning__Demo__HrPassword` |
| `Provisioning:Demo:RecruiterPassword` | `Provisioning__Demo__RecruiterPassword` |
| `Provisioning:Admin:Enabled` | `Provisioning__Admin__Enabled` |
| `Provisioning:Admin:Email` | `Provisioning__Admin__Email` |
| `Provisioning:Admin:Password` | `Provisioning__Admin__Password` |

Set the selected command's Enabled flag to `true`. Supply every selected password even on repeats: at least 12 characters, uppercase, lowercase, digit and an AuthService-supported special character. Use distinct random passwords via a secure local editor, secret manager or masked prompt; never put plaintext in command arguments/history, logs, tickets or source. The project already has a User Secrets ID; `dotnet user-secrets init` is unnecessary. User Secrets are plaintext local configuration, not a production vault.

### Demo accounts

| Email | System role | Nawa Digital company role |
| --- | --- | --- |
| `demo-seeker@example.invalid` | User | None |
| `demo-owner@example.invalid` | User | Owner |
| `demo-hr@example.invalid` | User | HR |
| `demo-recruiter@example.invalid` | User | Recruiter |

Securely set demo configuration, then confirm the **exact effective SQL server and database** (replace the server placeholder):

```powershell
dotnet run --project PlatformJobsApi --no-launch-profile -- provision-demo --confirm-server '<server\instance>' --confirm-database Dawwir_Test
```

### Private administrator

Set the separate Admin opt-in/email/password. Email addresses under `example.invalid` are rejected. This account receives only System/Admin and no company memberships. Never publish its credentials with demo credentials.

```powershell
dotnet run --project PlatformJobsApi --no-launch-profile -- provision-admin --confirm-server '<server\instance>' --confirm-database Dawwir_Test
```

## Safety, conflicts and lost passwords

- Server/database confirmation must exactly match the effective connection string; the CLI also checks `DB_NAME()`. `platformJobs` (case-insensitive) and attached database files are forbidden. These checks cannot detect a production alias: independently verify the endpoint and use a least-privilege identity. Verification is permitted on **Dawwir_Test only**.
- Prerequisites/conflicts are checked before inserts in a serializable transaction. Only missing accounts are inserted, active, with minimal default profiles and unique synthetic 11-digit national numbers starting `999`. Passwords use `PasswordHasher<User>`.
- Existing accounts must be active, have exactly the expected system-role rows (no extra/revoked rows), exact company memberships/roles, and pass `VerifyHashedPassword` against the configured password. Both success statuses, including rehash-needed, are accepted **without changing the hash**. Any mismatch rejects the entire batch without writes; no existing account is elevated, reactivated, updated or reset.
- A changed configured password cannot reset an account. Use the existing password-reset process for an account with a deliverable mailbox, then configure that same password securely. Do not assume email recovery is deliverable to synthetic example.invalid addresses. For disposable Dawwir_Test accounts only, an operator may explicitly approve deletion/recreation after reviewing dependencies and confirming no retained data is needed. Never bypass password checks, overwrite hashes, or delete shared/production accounts to fix a mismatch. Provisioning is not a cleanup tool.
- Concurrent runs may fail safely on locks/uniqueness; inspect and rerun rather than forcing. Failure diagnostics suppress database details. Disable/remove opt-in and clear process secrets after use.
- Demo accounts have real permissions: keep them in isolated synthetic deployments until the demo/destructive-action protections in [SECURITY.md](../../SECURITY.md) are verified. HR/Recruiter provisioning does not implement their unfinished workflows.

## Verification commands

Normal builds use `dotnet build`. If the running API/IDE locks output, use:

```powershell
dotnet build PlatformJobsApi/PlatformJobsApi.csproj -p:UseAppHost=false -o <isolated-output-directory>
```

The retained security harness, its `DW52_TEST_CONNECTION` configuration and explicit confirmation command are documented in [SECURITY.md](../../SECURITY.md#verification-practice). It writes only synthetic test fixtures and must never fall back to the application's default connection. Old provisioning fixtures may have lost passwords; do not assume documented historical test accounts remain usable. No database operation is authorized by a documentation cleanup.
