# DW-5.6 — Password reset and transaction integrity

## Changes and decisions

- Password reset claims an unused, unexpired token with a conditional SQL update inside the password transaction. Concurrent claims serialize at the database: only one can succeed. A failed password save rolls back token consumption and the DW-5.4 security-stamp rotation. Invalid, consumed, expired or ambiguous token records fail closed.
- Registration validates required fields, schema lengths, company size, uniqueness and the existing System/User and Company/Owner role prerequisites before inserting records. User, profile, system role, company and company membership writes share one transaction. Database constraints remain the final concurrency guard.
- Multi-save account operations use an owned transaction, or a savepoint when called within an existing transaction. Failure rolls back the operation and clears tracked changes. Caller transactions without savepoint support are rejected before writes.
- Administrator activation, deactivation and deletion save the account change and required audit together in one EF SaveChanges transaction. The authenticated administrator supplies the audit actor server-side. Self deactivation and deletion also include token invalidation in their transaction.
- Deletion audits retain the target user ID in Action. Self deletion uses a nullable actor reference; administrator deletion references the surviving administrator. Existing audit references retain the schema's SET NULL behavior rather than referring to a deleted user.
- Password-recovery token replacement commits before external email delivery. Recovery issuance rejects an existing caller transaction so email cannot occur inside it. No email delivery or transaction behavior was added to registration.

No migrations, dependencies, frontend contracts, authentication endpoint contracts or roles were added. DW-5.2 through DW-5.5 protections remain intact.

## Changed files

- `PlatformJobsApi/Data/PlatformJobsContext.Transactions.cs`
- `PlatformJobsApi/Services/Auth/AuthService.cs`
- `PlatformJobsApi/Services/AdminService.cs`
- `PlatformJobsApi/Repositories/UserRepository.cs`
- `PlatformJobsApi/Repositories/AdminUserRepository.cs`
- `PlatformJobsApi/Repositories/Interfaces/IUserRepository.cs`
- `PlatformJobsApi/Repositories/Interfaces/IAdminUserRepository.cs`
- `tests/ProfileFileSecurity/Program.cs`
- `tests/ProfileFileSecurity/PasswordResetTransactionChecks.cs`
- This document.

## Verification

Target: SQL Express `Dawwir_Test` only, explicitly confirmed by the harness. No access to platformJobs and no real emails. Upload regressions use isolated temporary directories; existing uploaded files are preserved.

Passed:

- Two simultaneous reset requests on independent SQL connections: exactly one succeeds; only its password is persisted; token consumption and stamp rotation commit together.
- Successful reset, invalid/expired/consumed rejection, injected password-write failure restores token/password/stamp, retry succeeds, previous JWT rejected after success.
- Successful seeker and company registration with expected profile, roles and membership.
- Invalid prerequisites and role-read failure occur before insertion. Injected UserRoles, Companies and CompanyUsers write failures roll back all earlier registration writes.
- Self deactivation/deletion and administrator activation/deactivation/deletion audit-write failure checks preserve account state and audit consistency. Successful deletion retains valid audit references.
- Recovery email stub observes no active transaction; simulated delivery failure occurs after token issuance commits. No messages are sent.
- Complete DW-5.2 profile/file, DW-5.3 application/company, DW-5.4 JWT/account and DW-5.5 live SignalR regression harness.
- Backend and targeted verification builds; Git diff whitespace checks.

The independent-connection concurrency check requires one committed synthetic account/token fixture. Its finally block deletes only that newly created fixture and verifies the original user count. All other integration fixtures run inside the harness's rolled-back transaction. Synthetic temporary upload artifacts are retained; existing data/files are not deleted.

Run the existing `tests/ProfileFileSecurity` executable with `DW52_TEST_CONNECTION` explicitly targeting Dawwir_Test, plus `--confirm-server AISHA_K\SQLEXPRESS --confirm-database Dawwir_Test`. Do not use an application default connection string. Builds use isolated output directories to avoid touching a running API instance. The full backend compilation has 44 existing warnings and zero errors.

## Remaining limitations

- SMTP delivery cannot be atomic with SQL: a delivery failure leaves the newly issued token committed and prior tokens invalidated. No outbox or email retry feature was introduced.
- Failure injection covers required SQL writes, not process termination or distributed fault stress. Direct database writers must preserve the same invariants.
- Rate limiting and error-message sanitization remain deferred to DW-5.7. No unrelated security findings were changed.
