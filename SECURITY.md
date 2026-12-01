# Security and deployment

This document describes implemented safeguards and unresolved release requirements, not a guarantee that the application is vulnerability-free. Report suspected vulnerabilities privately to the project maintainer; do not post credentials, reset links, tokens or personal files in issues. Database operations and explicit account provisioning are documented in [scripts/database/README.md](scripts/database/README.md).

## Authentication and authorization

- Passwords use `PasswordHasher<User>`. Protected requests validate JWT signature, issuer, audience and expiry, then query the current account, active status and `security_stamp`. Missing/deleted/inactive accounts, stale stamps and unverifiable security state fail closed.
- Configure `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience` and `Jwt:ExpiresInMinutes` through deployment configuration. Signing uses HS256; current HTTP validation has a two-minute clock skew. Choose a strong production key and deliberate token lifetime; never put secrets in frontend configuration.
- Current System roles and Company-scoped memberships are rebuilt from the database, replacing stale token permissions. Company/resource IDs and JWT claims alone do not establish ownership. Administrator endpoints require current System/Admin authorization; non-Owners cannot assign Owner, company roles cannot be System-scoped, and last-Owner protections must remain.
- Password changes/resets and activation changes rotate the stamp atomically through tracked `SaveChanges`. Old tokens remain invalid after reactivation. All inactive accounts require administrator reactivation; self-reactivation cannot override suspension. Existing pre-stamp tokens require fresh login.
- Deploy migration `20261129172919_AddUserSecurityStamp` before the validator, and upgrade all instances together. Raw SQL, `ExecuteUpdate`, external administration and restores bypass stamp rotation: explicitly replace the stamp when changing credentials/activation outside tracked persistence. Already-authorized requests cannot be recalled.
- Profile mutations derive ownership from the authenticated identity. Public profiles expose an allowlist; private profile/resume access requires ownership or the existing relevant-company authorization. Application details require the applicant or current Company Owner/HR/Recruiter manager membership in that application's company. Applicants never receive private company notes. This does not implement additional HR/Recruiter workflows.
- Hiring changes application status, job/date/note and notifications transactionally; it creates no company membership or role and requires no Employee role. Historical memberships from the former hiring fallback were not automatically repaired.

## Private files and uploads

- Resumes default to `<content-root>/App_Data/resumes/{ownerId}`. Set `ProfileFiles:PrivateRoot` (`ProfileFiles__PrivateRoot`) to durable storage outside webroot, with least-privilege ACLs and protected backups. Do not expose it through a static alias/CDN. `ProfileFiles:PhotoRoot` supports isolated photo storage; public photos normally use `wwwroot/uploads/profiles/{ownerId}`. Keep approved logos/photos durable and intentionally public.
- Accept only server-issued file references. Canonical containment, ownership and reparse-point checks reject traversal, rooted paths and another user's references. Replacement does not delete old files; cleanup requires a separately reviewed ownership-aware retention process.
- Authenticated downloads use `/api/resumes/profile/{userId}`, `/api/resumes/application/{orderId}` or a server-issued `/api/resumes/{ownerId}/{fileName}` reference. The owner or current Company Owner with a relevant application may download; no blanket Admin/HR/Recruiter document access exists. Unattached uploads are owner-only. Use authenticated blob requests, not JWTs in download URLs.
- Responses use attachment disposition, `no-store`, `nosniff` and sandbox CSP. New resumes never reside in public webroot.
- Photos: PNG/JPEG/WebP, maximum 10 MiB, 16 million pixels, one frame; logos retain 5 MiB. Content must match the extension and decode/re-encode successfully; MIME headers alone are insufficient. Resumes: maximum 20 MiB, passive PDF/DOCX only. PDF parsing/rewriting rejects encryption, forms/actions/scripts/attachments/multimedia; bounded DOCX ZIP/XML validation rejects active content, macros, external relationships, DTDs and unsafe embedded parts. DOC/RTF and disguised/malformed files are rejected. Some valid documents require export to passive PDF. Multipart limits include overhead separately.
- Validators are not antivirus or a rendering sandbox. Verify matching SkiaSharp native runtime prerequisites on the deployment OS; historical execution evidence is Windows-only.

### Legacy resumes: explicit, non-destructive migration

Legacy `/uploads/resumes/...` static requests are blocked, including authenticated requests. Authorized legacy references return `409 RESUME_MIGRATION_REQUIRED`; prefer authenticated re-upload. Never restore public access as a workaround.

1. Explicitly confirm the environment, back up files/references, and inventory `UserProfiles.resume_path` and `Orders.resume_path` with owning IDs into a restricted operator manifest.
2. Treat references as untrusted. Resolve expected basenames only under the intended legacy root; reject traversal, rooted/encoded separators, reparse points, missing files and ambiguous ownership. Suspected tampering requires re-upload, not inference from a database link.
3. Verify ownership and run current content validators; copy validated output to a new private server-generated reference. Unsupported/active files require a safe replacement from the owner.
4. Update only reviewed references in a transaction conditioned on their old values; retain an audit manifest and verify owner/company access plus anonymous/cross-company denial. Roll back reference changes on failure and review orphan copies.
5. Retain originals/backups. No automatic file deletion is authorized. Disable direct legacy serving at proxies/CDNs too.

## SignalR

The hub requires authentication. Personal subscriptions derive from the validated identity; company subscriptions require current Company-scoped Owner membership. Existing HR/Recruiter permissions are not expanded. Every protected delivery must pass `ProtectedNotificationSender`, which rechecks current account/stamp/expiry and company membership before sending. Database failure denies delivery and aborts the affected connection; raw group broadcasts would bypass this safeguard and are prohibited for protected events.

Token expiry closes existing connections. Other revocations deny the next delivery; idle transports may remain open until a protected send triggers revalidation. In-flight payloads cannot be recalled. The connection registry is **process-local: deploy a single API instance** until scale-out routing/authorization has been separately designed and tested. Per-recipient checks add database load. Redact `access_token`, Authorization headers and personal payloads at proxy/APM/application logging layers; browser network visibility is not a secret-storage mechanism.

## Reset, transaction and error safeguards

Reset-token consumption uses a conditional unused/unexpired-token claim in the same transaction as password update and stamp rotation. Exactly one concurrent claim may succeed; invalid/expired/consumed/ambiguous tokens fail closed, and failed password writes roll back token consumption.

Registration validates required fields, lengths, uniqueness, company size and role prerequisites before persistence. User/profile/System role/company/membership writes are atomic. Account changes and audit records commit together; deletion retains valid nullable actor references and target identifiers. Multi-save operations use a transaction/savepoint; unsupported caller transactions fail before writing. External email is outside database transactions. Recovery issuance commits before SMTP, so delivery failure may invalidate earlier tokens without delivering the new one; no outbox/retry mechanism exists.

Password recovery uses indistinguishable responses for missing/inactive/existing accounts, with best-effort timing padding. Do not return raw exceptions, SQL/filesystem details, stack traces or sensitive model-binding values; preserve safe field-level validation. Diagnostics must exclude credentials, reset/JWT values and personal information. SMTP/database latency can still exceed timing padding.

## Rate-limit configuration

ASP.NET Core fixed-window limits reject with HTTP 429 and `Retry-After` where available; queue size is zero. Authentication policies use the effective remote IP, not blindly trusted forwarded headers. Uploads have both verified-account and IP limits.

| `SecurityRateLimits` policy | Default requests/window | Partition |
| --- | --- | --- |
| `Login` | 20 / 60 seconds | IP |
| `Registration` | 10 / 600 seconds, combined registrations | IP |
| `Recovery` | 5 / 600 seconds | IP |
| `Reset` | 10 / 600 seconds | IP |
| `Upload` | 30 / 60 seconds | authenticated account |
| `UploadIp` | 120 / 60 seconds | IP |

Set `<Policy>:PermitLimit` and `<Policy>:WindowSeconds` under `SecurityRateLimits`; environment example: `SecurityRateLimits__Login__PermitLimit`. `PartitionBuckets` defaults to 16384 (valid 256–65536); salted finite buckets bound memory but can collide. `RecoveryMinimumMilliseconds` defaults to 750 and `RecoveryJitterMilliseconds` to 150. Invalid settings fail startup; restart after changes. Counters are process-local, reset on restart and do not prevent distributed account attacks. Tune for real traffic/NAT behavior and verify through the production edge.

## Secrets, repository files and demos

Use production secret management for connection strings, JWT and SMTP credentials; User Secrets are local plaintext, not an encrypted production vault. Never commit credentials, tokens, personal uploads or database backups. Ignoring files does not remove already tracked content or historical disclosure.

Current inspection (2026-12-01): no tracked runtime uploads remain; the prior index-only removal is commit `67b5520`. Reachable history still contains 94 upload paths: 65 webroot resumes, 1 legacy resume, 7 profile images, 1 legacy avatar and 20 logos. Resumes/avatars are potentially sensitive; logo provenance is unknown. Their contents were not opened and no publication consent/synthetic provenance was established. Keep repository/archive access restricted pending owner review; untracking does not erase history, forks, caches or releases.

Current tracked `PlatformJobsApi/appsettings.json` has no nonempty JWT key or SMTP password. Targeted reachable history still contains nonempty values in those fields. Treat historical literals as compromised. The operator previously reported JWT-key replacement and SMTP-password revocation; deployed/provider revocation was not independently verified here. Do not reuse historical values. A targeted configuration review is not an exhaustive scan of every blob, remote, artifact or backup. Any upload/history remediation requires separate authorization, restricted backups and collaborator coordination; this cleanup does not rewrite history or authorize file deletion.

Demo provisioning is an explicit opt-in CLI operation, not a security boundary. Before public demo exposure: keep a separate private administrator; use only synthetic data in an isolated deployment/database/upload volume; use separate secrets and sandbox/disable outbound email; restrict destructive account/company/member/job/application actions and shared-state/storage abuse through a reviewed demo policy or isolated disposable sessions. Normal Owner protections and a reset schedule are insufficient. Provision securely, disable opt-in afterwards, and never publish administrator credentials. HR/Recruiter accounts do not certify unfinished workflows. See [database operations](scripts/database/README.md).

## Mandatory production release checklist

- [ ] Confirm the target database/least-privilege identity, backups and schema; apply `20261129172919_AddUserSecurityStamp` before new validators serve traffic. Do not mix old/new validators; expect fresh login for legacy JWTs.
- [ ] Supply production `Jwt:Key`, issuer/audience/lifetime and `Email:Username` / `Email:Password` securely; enforce SMTP TLS and verify historical credential revocation across all instances/providers/CI.
- [ ] Configure exact production CORS origins. Current code allows only development localhost; this requires a reviewed deployment change, not an assumption of existing environment configurability. CORS is not authorization.
- [ ] Enforce HTTPS, certificates and an appropriate HSTS policy. Current app has no trusted-forwarded-header configuration: approve exact proxy addresses/networks/hop limits, strip spoofed headers and verify effective scheme/IP. Otherwise IP limits may collapse users behind one proxy.
- [ ] Verify frontend production API/SignalR endpoints and current dependency/build evidence. Historical frontend remediation was deferred to DW-6; no dependency scan or frontend release certification is performed by this documentation cleanup.
- [ ] Tune/test limits and 429/Retry-After through the edge. Validate deployment load/distributed-abuse controls separately.
- [ ] Provide durable uploads/private storage, ACLs, capacity controls/backups, no public private/legacy aliases, native image runtime prerequisites, and reviewed legacy migration/re-upload.
- [ ] Restrict administrator/operator/network access; verify current-role revocation/reactivation and review legacy memberships from the old hiring fallback.
- [ ] Resolve historical upload/credential provenance and distribution risks before public repository/artifact release; enable separately reviewed secret scanning/CI safeguards.
- [ ] Keep public demos disabled until the safeguards above are verified.
- [ ] Use one API instance for SignalR, guarded senders only, and credential-redacting logs. Multi-instance/backplane deployments need separate security review.
- [ ] Run release-environment functional/negative checks and obtain owner acceptance. Old local tests are not deployment approval.

Remaining limits include same-origin XSS exposure of browser-stored JWTs, no MFA/refresh-token/HttpOnly-cookie redesign, no malware scanner, no reviewed upload retention/quotas, best-effort recovery timing, non-atomic SMTP delivery and limited distributed/process-failure testing. Employee management, additional HR/Recruiter features and unfinished admin workflows remain deferred. Removing old reports resolves none of these risks.

## Verification practice

Retained `tests/ProfileFileSecurity` covers files/authorization/JWT, live WebSocket revocation, reset concurrency, transaction failures and rate/error handling. Supply `DW52_TEST_CONNECTION` securely and explicitly target **Dawwir_Test only**, never an application default or platformJobs. The harness writes synthetic fixtures: most roll back; concurrency checks commit a temporary fixture and clean it in `finally`. Use isolated upload roots, disable real email and preserve existing files. Inspect the harness before running; do not run it against shared or production data.

```powershell
dotnet build PlatformJobsApi/PlatformJobsApi.csproj -p:UseAppHost=false -o <isolated-api-output>
dotnet build tests/ProfileFileSecurity/ProfileFileSecurity.csproj -p:UseAppHost=false -o <isolated-test-output>
dotnet <isolated-test-output>/ProfileFileSecurity.dll --confirm-server '<server\instance>' --confirm-database Dawwir_Test
```

Historical local results reported security regression groups passing, 64 manual functional checks passing (5 unimplemented, 1 unconfirmed), 66 frontend checks and 10 operator-reported browser workflows passing. They are not fresh verification or complete feature coverage. This documentation-only cleanup does not rebuild, rerun application tests or connect to databases. Release owners must establish current evidence.
