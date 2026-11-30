# DW-5.3 — Application and company authorization

Scope: SEC-04, SEC-09 and SEC-10 on `DW-5-security-hardening`.
DW-5.2 file/profile protections are preserved. No frontend, package, schema,
seed or authentication endpoint changes were made.

## Application details — SEC-04

`GET /api/orders/{orderId}` uses the authenticated user ID and current database
records. An active applicant can read their own application. An active company
manager must have current `CompanyUsers` membership in the application's actual
company, with a Company-scoped Owner, HR or Recruiter role. This is the existing
`CompanyManagerOnly` role set; no new HR/Recruiter workflow or permission is added.
JWT role claims alone cannot grant application-detail access.

Missing and unauthorized application IDs both return 404. Anonymous calls return
401. The existing `OrderDetailDto` response shape is retained. Its nullable `note`
field is always null for the applicant, including an applicant who later becomes
a company member. Authorized non-applicant company managers retain the note.
Resume references and the separate DW-5.2 resource-authorized downloads are unchanged.

## Owner role assignment — SEC-09

Member creation now applies the same Owner-only assignment rule as modification.
Both operations verify actor membership from the database, require a Company-scoped
target role and reject non-Owners assigning Owner. This includes modification
requests that redundantly submit an existing Owner role. Target memberships remain
scoped to the route company. Existing Owner additions/promotions and last-Owner
checks are retained. Existing permissions for other roles have not been expanded.

## Hiring — SEC-10, finalized release behavior

Hiring is an application-status workflow, separate from company membership.
The company hiring route checks current manager membership, application company,
and hired-job company before mutations. Authorized requests update Hired status,
hired-job/date and the optional note, and retain the existing applicant notification.
They do not create memberships, assign roles or alter existing memberships.
There is no Employee role dependency or COMPANY_EMPLOYEE_ROLE_REQUIRED failure.

Application changes and notification persistence retain a transaction. A normal
request owns and commits its transaction. Inside a caller-owned transaction, the
method participates without committing it; the caller owns commit/rollback. This
supports fully rolled-back integration fixtures.

Release decision: employee management is deferred to a future development phase.
Hiring alone grants no company access. Existing explicit Owner team management
retains SEC-09 protections. No new roles, seed/data changes, migrations or frontend
changes are required. The separate administrator status implementation is unchanged.
Legacy memberships created by the former fallback are not repaired or removed.
Other audit findings, including unrelated claim-only policies, remain out of scope.

## Verification

The existing `tests/ProfileFileSecurity` harness now also runs
`ApplicationCompanySecurityChecks`. It requires an explicit `Dawwir_Test` connection
and server/database confirmation. All synthetic database fixtures, including
membership revocation/restoration, run in one outer transaction that is rolled
back. Files are confined to an isolated temporary root and retained. No production
data or original uploaded files are accessed or deleted.

Supply `DW52_TEST_CONNECTION` securely, then run from the backend repository:

```powershell
dotnet build PlatformJobsApi/PlatformJobsApi.csproj -p:UseAppHost=false -o <isolated-api-output>
dotnet build tests/ProfileFileSecurity/ProfileFileSecurity.csproj -p:UseAppHost=false -o <isolated-test-output>
dotnet <isolated-test-output>/ProfileFileSecurity.dll --confirm-server 'AISHA_K\SQLEXPRESS' --confirm-database Dawwir_Test
git diff --check
```

Passed checks:

- Applicant access with private company note removed; same behavior after the
  applicant obtains company membership.
- Anonymous, unrelated applicant, foreign Owner and revoked membership denied.
- Current Owner access, including company notes, and DW-5.2 resume protections.
- HR Owner creation, self-promotion and redundant Owner assignment rejected.
- System-scoped roles rejected through member creation and modification.
- Cross-company member modification rejected; rejected requests leave roles intact.
- Last-Owner demotion rejected; legitimate Owner additions and Owner assignments
  through creation/modification succeed.
- Authorized hiring succeeds without Employee, persists status/job/date/note and
  applicant notification, and changes no membership, role or user-role rows.
- Existing members retain their explicitly assigned memberships/roles when hired.
- Unauthorized applicants cannot perform hiring; rejected requests change nothing.
- Stale-claim and cross-company hiring denied without partial changes.
- Existing DW-5.2 upload, privacy, application submission and download tests pass.
- Backend build and Git diff checks pass. Clean backend compilation retains the
  44 pre-existing warnings; incremental builds may report none.

Limitations: browser interaction, live SignalR subscriber delivery and injected
post-write failures were not tested. The real notification service and notification
persistence were exercised. Transaction ownership/rollback behavior was reviewed
in code. All synthetic database fixtures rolled back; existing data and uploaded
files were preserved.

## Changed files

- `PlatformJobsApi/Controllers/OrderController.cs`
- `PlatformJobsApi/Repositories/OrderRepository.cs`
- `PlatformJobsApi/Repositories/Interfaces/IOrderRepository.cs`
- `PlatformJobsApi/Services/OrderService.cs`
- `PlatformJobsApi/Services/Interfaces/IOrderService.cs`
- `PlatformJobsApi/Services/CompanyService.cs`
- `tests/ProfileFileSecurity/Program.cs`
- `tests/ProfileFileSecurity/ApplicationCompanySecurityChecks.cs`
- this document
