# DW-5.4 — JWT and account security (SEC-07)

Implemented on `DW-5-security-hardening`. No frontend contract, package upgrade,
refresh-token, MFA, HR/Recruiter feature or unrelated audit change is included.

## Schema decision and approval

Inspection of the User model and Dawwir_Test schema found `is_active`,
`deactivated_at`, `deactivate_reason` and the password hash, but no durable token
revocation marker. A single-column migration was explicitly approved:
`20261129172919_AddUserSecurityStamp` adds non-null `Users.security_stamp`
(`uniqueidentifier`, default `NEWID()`). It backfills existing users without
changing their credentials. EF also treats the stamp as a concurrency token.

The migration was applied only to **Dawwir_Test**. Production and platformJobs
were not accessed or modified. The test schema migration remains applied; all
subsequent synthetic account fixtures were rolled back.

## Authentication and invalidation

- Login issues a required `security_stamp` JWT claim, alongside the existing
  identity/role claims. No password or password-hash material appears in that claim.
  The login response DTO and signing/issuer/audience/expiry settings are unchanged.
- The DbContext rotates the stamp when tracked password-hash or activation-state
  properties are modified. Both sync and async SaveChanges paths are covered.
  Existing password reset, self-deactivation and administrator activation/deactivation
  operations therefore rotate stamps without duplicating logic in each repository.
- The stamp update is saved atomically with the account change. Optimistic
  concurrency checks prevent stale tracked security writes overwriting newer state.
- JWT cryptographic validation runs first. `OnTokenValidated` then checks a single,
  consistent subject/user ID, the required stamp, account existence, `IsActive`
  and the current persisted stamp. Deleted, disabled and administrator-suspended
  accounts cannot authenticate. Old tokens stay invalid after reactivation.
- Security state is queried without tracking/caching. Account or role read failures
  fail authentication with a generic error; there is no token-only fallback.
  Protected endpoints return 401 for an invalidated session.
- Embedded system/company role claims and derived company-ID claims are removed
  from the request principal. Active System roles are rebuilt from non-revoked
  UserRoles; Company roles only from Company-scoped CompanyUsers memberships.
  Current company-member/manager ID claims are rebuilt as well. Removed permissions
  cannot survive in an old JWT; a remaining valid session receives 403 where it
  no longer meets authorization policy.

## Reactivation and compatibility

All inactive accounts require the existing administrator activation operation.
The self-reactivation service also rejects inactive accounts if called directly;
it cannot override administrator suspension. Calling the existing self-reactivation
route while already active remains an idempotent no-op. Inactive JWTs are rejected
before that route executes. No new recovery/reactivation feature was introduced.

Administrators can legitimately reactivate accounts. Reactivation rotates the
stamp again, so pre-deactivation and pre-suspension tokens remain invalid; fresh
password login is required. This deliberately also changes the former voluntary
self-reactivation behavior, as explicitly approved with the migration proposal.

Previously issued JWTs lack the required stamp and require fresh login after
rollout. Client-side decoded roles/UI may remain stale until login is repeated;
server-side authorization always uses current database roles. A database outage
denies protected JWT access rather than granting cached permissions. Anonymous
public endpoints retain their existing anonymous behavior.

## Deployment and operational limits

Apply the approved migration to an explicitly authorized environment before
deploying the new code. All API instances must use the new validator; do not
leave old instances serving authentication during rollout. No production rollout
was performed in this task.

Normal security changes must use the application’s tracked account persistence
paths. Raw SQL, ExecuteUpdate, external administrative tools and database restores
bypass SaveChanges; any such credential/activation change must explicitly replace
`security_stamp` too. They are not new supported account-management workflows.
Role revocation is checked directly in the database and does not require stamp
rotation. There is no authorization cache; this adds three small database reads
per successfully validated JWT authentication. Authentication/requests already in progress during
a concurrent revocation are not cancelled.

New SignalR handshakes use JWT validation, but existing connection revocation,
group membership and live connection lifetime are deferred to DW-5.5. Other audit
findings remain outside this change.

## Verification

The retained `tests/ProfileFileSecurity` HTTP harness uses the production
`AccountTokenValidator`, JwtService, AuthService, administrator controller/service
and repositories. It targets only explicitly confirmed Dawwir_Test, starts an
isolated loopback host, disables email delivery and logs, and rolls back its
synthetic database fixtures. Files remain confined to a unique temporary root;
existing uploads are not read or deleted. Passwords, reset tokens and JWTs are
generated in memory and never printed.

Passed:

- Real login and authenticated requests; expired, wrong-signature and legacy JWTs rejected.
- Password changes and the real password-reset endpoint invalidate existing JWTs.
- Real deactivation immediately invalidates an existing JWT.
- Administrator reactivation works; old JWTs remain invalid and fresh login works.
- Administrator suspension prevents self-reactivation through both HTTP and service calls.
- Administrator restoration works without reviving pre-suspension JWTs.
- Revoked Admin and company claims cannot authorize requests, including an existing
  company policy-only statistics endpoint with a stale JWT.
- Deleted synthetic account JWT rejected.
- Injected account-table and role-table read failures fail closed; authentication
  recovers once reads succeed.
- DW-5.2 and DW-5.3 regression suites remain green, including status-only hiring.
- Backend build: 0 errors, 44 existing warnings. Git diff checks pass.

Supply `DW52_TEST_CONNECTION` securely and explicitly confirm the test database:

```powershell
dotnet build tests/ProfileFileSecurity/ProfileFileSecurity.csproj -p:UseAppHost=false -o <isolated-test-output>
dotnet <isolated-test-output>/ProfileFileSecurity.dll --confirm-server 'AISHA_K\SQLEXPRESS' --confirm-database Dawwir_Test
git diff --check
```

No browser, multi-instance load, live SignalR revocation or external/raw-SQL account
management tests were performed. The EF tool’s existing 10.0.11/10.0.12 version
warning was left unchanged; no tooling/package upgrade was performed.

## Changed files

- `PlatformJobsApi/Models/User.cs`
- `PlatformJobsApi/Data/PlatformJobsContext.cs`
- `PlatformJobsApi/Data/PlatformJobsContext.Security.cs`
- `PlatformJobsApi/Migrations/20261129172919_AddUserSecurityStamp.cs` and generated designer
- `PlatformJobsApi/Migrations/PlatformJobsContextModelSnapshot.cs`
- `PlatformJobsApi/Services/Auth/AccountTokenValidator.cs`
- `PlatformJobsApi/Services/Auth/JwtService.cs`
- `PlatformJobsApi/Services/Auth/Interfaces/IJwtService.cs`
- `PlatformJobsApi/Services/Auth/AuthService.cs`
- `PlatformJobsApi/Program.cs`
- `tests/ProfileFileSecurity/Program.cs`
- `tests/ProfileFileSecurity/ApplicationCompanySecurityChecks.cs`
- `tests/ProfileFileSecurity/JwtAccountSecurityChecks.cs`
- this document
