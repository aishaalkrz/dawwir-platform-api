# Dawwir — Database Setup

## Requirements

- .NET 10 SDK
- SQL Server
- Entity Framework Core 10.0.12
- SQL Server Management Studio (SSMS)

## Fresh Database Installation

1. Configure `ConnectionStrings:DefaultConnection` using User Secrets or environment variables.
2. Apply EF Core migrations using `Update-Database` in the Visual Studio Package Manager Console.
3. Execute `01-seed-data.sql` against the newly created database.
4. Optionally execute `02-demo-data.sql` to populate demonstration data.

## Seed Data

- 5 system and company roles
- 23 job categories
- 104 skills

## Demo Data

- 12 fictional companies
- 40 fictional job postings
- 40 job-category relationships
- 80 job-skill relationships

Demo data is optional and intended for demonstration and testing purposes.

## Migration Strategy

The project uses a consolidated EF Core initial migration:

`20261128134136_InitialCreate`

Previous migrations are preserved for historical reference in `docs/database/LegacyMigrations`.

The legacy `schema_create.sql` file is retained for historical reference and should not be executed alongside the new initial migration.

## Existing Databases

Back up the database and verify schema compatibility before registering the initial migration against an existing database.

Never manually modify migration history without validating the database schema.

## Security

Do not commit database credentials, JWT secrets, email passwords, personal user data, or database backups to the repository.

Demo user accounts are managed separately.
## Explicit account provisioning (DW-3)

Provisioning is disabled by default. It is a CLI-only operation: it exits with code
0 on success or 1 on failure, before building or starting the web host. It does
not run migrations or seed roles/companies. Apply the schema and seed scripts
first; demo accounts require the existing fictional `Nawa Digital` company with
email `demo-company-1@example.invalid` and exact `Active` status, and
System/User plus Company/Owner, HR and Recruiter roles. Administrator provisioning
requires System/Admin and does not depend on demo company data.

Run commands from the repository root. Configure
`ConnectionStrings:DefaultConnection` in User Secrets or the environment. The CLI
loads base appsettings for the connection, then User Secrets, then environment
variables (highest precedence); it does not load environment-specific appsettings
or launch profiles. User Secrets are loaded regardless of ASPNETCORE_ENVIRONMENT.
Passwords, emails and opt-in flags below are read **only** from User Secrets or
environment variables, never from appsettings or command-line arguments.

| User Secrets key | Environment variable |
| --- | --- |
| Provisioning:Demo:Enabled | Provisioning__Demo__Enabled |
| Provisioning:Demo:SeekerPassword | Provisioning__Demo__SeekerPassword |
| Provisioning:Demo:OwnerPassword | Provisioning__Demo__OwnerPassword |
| Provisioning:Demo:HrPassword | Provisioning__Demo__HrPassword |
| Provisioning:Demo:RecruiterPassword | Provisioning__Demo__RecruiterPassword |
| Provisioning:Admin:Enabled | Provisioning__Admin__Enabled |
| Provisioning:Admin:Email | Provisioning__Admin__Email |
| Provisioning:Admin:Password | Provisioning__Admin__Password |

Each command requires its own Enabled flag set to `true`. Supply all passwords
for the selected command, even on repeated runs. Passwords must contain at least
12 characters, uppercase, lowercase, a digit and an AuthService-supported special
character. Use distinct randomly generated passwords. Enter secrets via a secure
local editor (`dotnet user-secrets init` is unnecessary: the project already has
an ID), a secret manager, or a masked prompt; never paste plaintext into shell
history, source files, tickets, logs or this README. User Secrets are local
plaintext configuration, not an encrypted production vault.

### Public demo accounts

| Email | System role | Company role at Nawa Digital |
| --- | --- | --- |
| demo-seeker@example.invalid | User | None |
| demo-owner@example.invalid | User | Owner |
| demo-hr@example.invalid | User | HR |
| demo-recruiter@example.invalid | User | Recruiter |

Set the demo keys, including Enabled=true, then explicitly confirm the exact
server and database from the effective connection string:

```powershell
dotnet run --project PlatformJobsApi --no-launch-profile -- provision-demo --confirm-server 'AISHA_K\SQLEXPRESS' --confirm-database Dawwir_Test
```

### Private system administrator

Configure a private email and a separate password under Provisioning:Admin, and
set its separate Enabled flag. Addresses under `example.invalid` are rejected
for administrators. Keep these credentials private; never publish them with demo
credentials. The account receives only System/Admin and no company memberships.

```powershell
dotnet run --project PlatformJobsApi --no-launch-profile -- provision-admin --confirm-server 'AISHA_K\SQLEXPRESS' --confirm-database Dawwir_Test
```

### Safety and repeated execution

The server/database arguments must exactly match the effective connection string.
The CLI also checks DB_NAME() after connecting. `platformJobs` (case insensitive)
and attached database files are forbidden. These checks cannot distinguish a
production server aliased under a different name: verify the endpoint and use a
least-privilege database identity. For DW-3 verification use **Dawwir_Test only**.

Roles and company IDs are resolved dynamically. New accounts receive active
status, a minimal profile matching UserRepository defaults, and unique synthetic
11-digit national numbers prefixed with 999 (not real identity data). Passwords
use the existing `PasswordHasher<User>` format.

All prerequisites and account conflicts are validated before INSERTs, inside a
serializable transaction. Only missing accounts are inserted; existing accounts
are never updated, elevated, reactivated or password-reset. Existing accounts must
be active with exactly the expected role rows (including no revoked/extra rows)
and exactly the expected company membership, otherwise the entire command fails.
Existing accounts must also pass `PasswordHasher<User>.VerifyHashedPassword` with
the configured password; a mismatch rejects the entire batch without writes.
Both Success and SuccessRehashNeeded are accepted without changing the hash.
A changed configuration password cannot reset an account. Use the established
password-reset process if needed. Failure diagnostics suppress database exception
details to avoid exposing row values. Concurrent provisioning may fail safely on
a lock/uniqueness conflict; inspect the result and rerun rather than forcing it.

Disable/remove the relevant Enabled flag and remove process environment secrets
after use. Demo users have real application permissions and should be limited to
an isolated demo/test deployment. Provisioning is not an account cleanup command.

### Initial DW-3 verification (2026-11-28, before follow-up password checks)

Verified only against `Dawwir_Test` on the local SQL Express instance. An isolated
project build passed with 0 errors and 44 pre-existing warnings. The default
output was locked by the running API/Visual Studio, so verification used:

```powershell
dotnet build PlatformJobsApi/PlatformJobsApi.csproj -p:UseAppHost=false -o <isolated-output-directory>
```

An external temporary harness invoked the compiled CLI with random in-memory
passwords and checked: disabled opt-in, wrong database confirmation, four demo
accounts plus one private test administrator, repeat execution with changed
password inputs, original-password login through AuthService, wrong-password
rejection, exact roles/company IDs, five profiles, five unique national numbers,
and preservation of all pre-existing rows and unrelated tables. The test database
initially had no users. Repeat execution preserved every table's row contents.
Negative checks rejected extra system roles, incorrect company roles and an
attempt to elevate an existing User; a late conflict also prevented insertion of
an earlier missing account. Temporary changes to newly created test accounts
were restored exactly. No production database was modified.

Five test accounts remain in Dawwir_Test. Their generated passwords were not
retained. Use the established password-reset process, then configure the same
password securely before rerunning. For disposable test accounts only, an operator
may instead explicitly delete and recreate the affected accounts in Dawwir_Test
after reviewing dependent records and confirming that no data must be retained.
Do not disable password verification, overwrite hashes, or delete accounts in a
shared/production database to work around a mismatch.
The CLI intentionally cannot reset them. No HTTP endpoint/browser, concurrent
provisioning stress test, or injected database write-failure test was performed.

### DW-3 follow-up verification

The isolated `dotnet build` passed with 0 errors and the same 44 warnings.
Targeted CLI checks against Dawwir_Test passed for wrong fictional company email,
inactive company status, lost/mismatched demo passwords, matching existing admin
passwords, mismatched admin passwords, SuccessRehashNeeded without hash updates,
and rejection of extra system roles. Row snapshots confirmed no writes by rejected
commands and no changes during successful repeat runs. A disposable private admin
fixture was removed, temporary company changes were restored, and all pre-existing
database rows matched their original contents. platformJobs was not modified.
