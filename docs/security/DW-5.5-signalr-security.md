# DW-5.5 — SignalR security (SEC-08)

Implemented on `DW-5-security-hardening`. Scope is subscription authorization and
protected notification delivery over existing connections. No new real-time
features, HR/Recruiter permissions, schema migrations, dependencies or frontend
changes were introduced. DW-5.2–DW-5.4 protections remain in place.

## Implementation

- The notifications hub remains `[Authorize]` and uses DW-5.4 JWT/account validation
  at connection establishment. Anonymous negotiation and WebSocket connections
  are rejected.
- `ProtectedNotificationSender.OpenAsync` independently checks current account
  existence, active status, security stamp and token expiration. Initial company
  subscriptions come from current database memberships, not token company-ID claims.
- `JoinCompany` validates the current account/session and a current Company-scoped
  Owner membership for that exact company. Owner is the existing company notification
  recipient role; job seekers, unrelated Owners and HR/Recruiter do not acquire
  company notification access. `LeaveCompany` only removes the calling connection's
  subscription.
- Personal subscriptions are derived solely from the validated user ID. There is
  no client-callable personal-group join or arbitrary group-name method.
- `NotificationConnections` stores only local connection metadata (connection ID,
  user ID, stamp, expiry, subscription IDs and an abort callback); it does not store
  raw JWTs or notification payloads. Disconnects remove the entry.
- Both existing senders, `NotificationService` and `RealtimeNotifier`, now route
  every existing event through `ProtectedNotificationSender`. Event names and payload
  shapes are preserved. No protected sender directly broadcasts to a SignalR group.
- Before each delivery to each candidate connection, the guard queries the database
  again for active account/current stamp and, for a company message, current Owner
  membership. Expiration is checked before and after those reads. No cached JWT
  permission or initial group membership can bypass this check.
- A failed check or unverifiable database state excludes and aborts the connection
  before sending its payload. Other eligible connections continue receiving their
  messages. Notification persistence and REST ownership/read-state operations remain.
- The hub mapping enables `CloseOnAuthenticationExpiration`; existing connections
  close at token expiration, in addition to the explicit per-delivery expiry checks.
  No HTTP JWT clock-skew allowance extends notification delivery beyond `exp`.

## Revocation behavior and compatibility

Account deactivation/deletion and stamp rotation (password change/reset or other
DW-5.4 revocation) prevent further personal and company payloads on old connections.
Removed company membership prevents further company payloads, even if the transport
still holds an old Owner claim or transport group membership.

This deliberately uses a delivery-time gate instead of periodic database polling:
an idle connection may remain open after account/membership changes until the next
protected send attempts authorization. It cannot receive a new protected payload
without passing that check; failing recipients are then aborted. Token expiration
also has an independent transport close timer. A fresh valid connection can resume
permitted delivery. Revoking access to one subscribed company may conservatively
close the entire connection; reconnect rebuilds its remaining allowed subscriptions.

The public hub path and `JoinCompany`/`LeaveCompany` names are unchanged. Valid
Owners receive the existing company notifications; seekers receive their own
application notifications. Rejected subscriptions return generic HubException
messages without database details. Notification REST endpoints are unchanged.

## Verification

Used only explicitly confirmed **Dawwir_Test** and synthetic fixtures inside the
existing rollback-only test transaction. All fixture writes were rolled back.
Existing data/files and platformJobs were not modified. Temporary synthetic file
artifacts from regression tests were retained. Password/reset/JWT values were
generated in memory and never printed; email and request/payload logging were
disabled in the harness.

Live tests use framework `ClientWebSocket` and the SignalR JSON protocol against
an isolated loopback host; no SignalR client package was added. Passed:

- Anonymous negotiation and WebSocket connection rejection.
- Current Owner subscription and legitimate company notification delivery.
- Cross-company, foreign Owner, job seeker and HR company subscription rejection.
- Rejection of attempted personal-group subscription for another account.
- Personal notification delivery only to the owning account.
- Both existing notification senders use guarded delivery.
- Notification REST listing and owner mark-read still work; another account cannot
  read the owner's notification.
- Removal of company membership blocks the next company payload on the already-open
  connection and closes it.
- Real account deactivation blocks the next personal payload on the existing connection.
- Real password reset rotates the session stamp and blocks the next personal payload
  on the existing connection.
- Token expiration closes an already-open connection; subsequent delivery is excluded.
- Injected account/membership read failures exclude payloads and close live connections.
- A fresh valid connection receives notifications after the test revocations/failures.
- Complete DW-5.2, DW-5.3 and DW-5.4 regression suites pass.
- Backend build succeeds with 0 errors and the same 44 pre-existing warnings;
  incremental builds may report none. Git diff checks pass.

Supply `DW52_TEST_CONNECTION` securely, then run from the backend repository:

```powershell
dotnet build PlatformJobsApi/PlatformJobsApi.csproj -p:UseAppHost=false -o <isolated-api-output>
dotnet build tests/ProfileFileSecurity/ProfileFileSecurity.csproj -p:UseAppHost=false -o <isolated-test-output>
dotnet <isolated-test-output>/ProfileFileSecurity.dll --confirm-server 'AISHA_K\SQLEXPRESS' --confirm-database Dawwir_Test
git diff --check
```

## Remaining risks and limits

- A payload already authorized/in flight during a concurrent revocation cannot be
  recalled. Every subsequent delivery rechecks current state; there is no polling
  grace window for later payloads.
- The connection registry is process-local, matching the existing in-memory SignalR
  setup. Multi-instance/backplane deployment needs a separately reviewed routing and
  authorization design; no scale-out infrastructure was introduced or tested.
- Per-recipient database checks add query load. Database failure denies protected
  delivery rather than falling back to stale permissions; REST-persisted notifications
  remain available once the account is authorized and the database is healthy.
- All future protected notification send paths must use the guard. Raw
  `IHubContext.Clients.Group` broadcasts would bypass delivery-time authorization.
- Browser access-token query handling is unchanged; deployment logs must redact
  `access_token`. Tests use an Authorization header instead.
- Browser UI, long polling/SSE transport behavior and multi-instance load were not
  exercised. Live WebSocket behavior, including expiration closure, was tested.

## Changed files

- `PlatformJobsApi/Hubs/NotificationsHub.cs`
- `PlatformJobsApi/Program.cs`
- `PlatformJobsApi/Services/NotificationService.cs`
- `PlatformJobsApi/Services/RealtimeNotifier.cs`
- `PlatformJobsApi/Services/Realtime/NotificationConnections.cs`
- `PlatformJobsApi/Services/Realtime/ProtectedNotificationSender.cs`
- `tests/ProfileFileSecurity/Program.cs`
- `tests/ProfileFileSecurity/SignalRSecurityChecks.cs`
- this document
