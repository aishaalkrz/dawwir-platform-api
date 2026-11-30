# DW-5 — Final security report

Date: 2026-11-30. Repositories: `dawwir-platform-api` and `dawwir-platform`, both on `DW-5-security-hardening`.

## Closure decision and evidence boundaries

The fourteen original findings are addressed at the implementation level, with the evidence and residual risks below. DW-5 implementation work can close after review and acceptance of this report. **This is not production-release approval:** tracked upload provenance/privacy, deployment controls and the DW-6 frontend dependency work remain release gates. The application is not claimed to be vulnerability-free.

Changed files: backend `.gitignore`, frontend `.gitignore`, and backend `docs/security/DW-5-final-security-report.md`.

This closure pass changed only ignore rules and this report. It inspected source, tracked paths, local reachable configuration history and prior reports. It did not connect to either database, send email, inspect upload contents, delete/untrack/relocate files, rewrite history, change application code or repeat application test suites. No commits, pushes or merges were made.

Historical reports describe the state at their own milestone. Their older deferred items are superseded where a later report explicitly addresses them; their untested deployment/platform limits remain relevant.

## Original finding status

| Finding | Implemented resolution | Evidence / status qualification |
| --- | --- | --- |
| SEC-01 — credential/configuration exposure | Current tracked base configuration no longer contains the historical JWT/SMTP credential literals. Secrets are supplied separately. | Current configuration/history inspection below; operator confirms old JWT key replaced and old email password revoked. Live rotation/revocation was not independently tested. Historical copies remain. No standalone original audit report is tracked here. |
| SEC-02 — unsafe file paths/deletion | Server-issued identifiers, containment and ownership checks; no client-directed old-file deletion. | [DW-5.2](DW-5.2-profile-file-security.md), automated negative-path checks passed. |
| SEC-03 — profile mutation authorization | Authentication and identity-derived ownership for profile, skills, languages and uploads. | [DW-5.2](DW-5.2-profile-file-security.md). |
| SEC-04 — application resource authorization | Applicant/current-company checks, current membership validation and applicant note redaction. | [DW-5.3](DW-5.3-application-company-authorization.md). |
| SEC-05 — profile/resume privacy | Public DTO allowlist, private resume storage, authorized downloads and blocked legacy static serving. | [DW-5.2](DW-5.2-profile-file-security.md); tracked historical resumes are a separate repository-disclosure risk. |
| SEC-06 — uploads | Size/type/content checks, image re-encoding, passive PDF/DOCX validation, generated names and safe download headers. | [DW-5.2](DW-5.2-profile-file-security.md); not antivirus or a rendering sandbox. |
| SEC-07 — JWT/account state | Current active account, durable stamp and current roles checked; suspension cannot be self-reversed. | [DW-5.4](DW-5.4-jwt-account-security.md); approved migration required before deployment. |
| SEC-08 — SignalR isolation/revocation | Authenticated subscriptions, current Owner membership and per-delivery stamp/account/expiry checks. | [DW-5.5](DW-5.5-signalr-security.md); process-local registry only. |
| SEC-09 — Owner escalation | Only current Owners assign Owner; Company scope and last-Owner checks retained. | [DW-5.3](DW-5.3-application-company-authorization.md). |
| SEC-10 — unsafe hiring roles | Hiring changes application status and notifications only; no membership or role assignment, no Employee dependency. | [DW-5.3](DW-5.3-application-company-authorization.md). Existing historical memberships were not repaired. |
| SEC-11 — reset concurrency | Conditional single-use token claim, password and stamp in one transaction; failures restore token usability. | [DW-5.6](DW-5.6-password-reset-transactions.md). |
| SEC-12 — transaction integrity | Registration prerequisites first; atomic registration/account changes with valid deletion audits; email outside transactions. | [DW-5.6](DW-5.6-password-reset-transactions.md). |
| SEC-13 — rate limits | Built-in configurable IP/account policies, bounded salted partitions, 429 and Retry-After. | [DW-5.7](DW-5.7-rate-limiting-error-handling.md); production proxy/load tuning pending. |
| SEC-14 — information leakage | Uniform recovery response, timing floor/jitter, safe validation/error responses and sanitized diagnostics/model binding. | [DW-5.7](DW-5.7-rate-limiting-error-handling.md); SMTP latency can still affect timing. |

Frontend DW-5.8 additionally limits stored JWT attachment to the parsed configured API origin and path boundary, preserves anonymous auth exclusions and storage behavior, and replaces company fallback `innerHTML` with safe DOM/text rendering. Source references: frontend `libs/data-access/auth/auth.interceptor.ts` and `src/app/pages/admin-dashboard/control-panel/list-companies/list-companies.component.ts`; recorded in frontend commit `c9509d6`. Authenticated resume blob requests remain compatible.

## Verification record

| Evidence | Recorded result | Verification boundary |
| --- | --- | --- |
| Backend DW-5.2–5.7 security groups | PASS, including HTTP authorization/file tests, JWT revocation, live WebSocket isolation, reset concurrency, transactional write failures, throttling and safe errors. | Prior milestone reports and retained `tests/ProfileFileSecurity` harness; latest complete success confirmed by the operator. Only Dawwir_Test and isolated synthetic file roots were used. No rerun in this closure pass. |
| Backend builds | PASS; latest DW-5.7 report records 35 warnings, zero errors. | Existing warnings remain; no dependency scan/build repeated here. Prior NuGet scan reported zero known vulnerable packages, not a guarantee against all package risk. |
| Frontend focused security checks | 66 PASS; TypeScript and Angular template checks PASS with existing template warnings; diff checks PASS. | Observed DW-5.8 verification used synthetic storage, parsed URLs, DOM harnesses and mocked resume HTTP. It was not itself a live resume-download test. |
| Manual browser workflows | 10 PASS, as supplied by the operator for final closure. | Not re-executed here; a per-workflow checklist/log is not tracked in the inspected reports. This does not establish coverage of every browser, transport or deployment. |
| Earlier functional coverage | DW-4 records 64 executed checks passing. | [DW-4 report](../testing/DW-4-functional-testing.md); unimplemented HR/Recruiter features were excluded. |
| Closure hygiene checks | 33 ignored-path cases and 8 retained source/example cases passed in each repository; newly generated upload/private/secret/test paths are excluded from normal Git discovery; tracked index inventory retained; diff checks pass. | Read-only Git checks; `.gitignore` cannot stop `git add -f`, clean existing history, or provide filesystem/network access control. |

DW-5.6 concurrency testing used a committed synthetic fixture with finally cleanup because independent connections must see the same token. The remaining transactional integration fixtures were rolled back. The DW-5.7 host also created and cleaned only its own synthetic fixtures. No database activity occurred during closure.

## Repository hygiene and sensitive-file inventory

The pre-existing backend ignore edit for `/PlatformJobsApi/wwwroot/uploads/` was retained and extended. Rules now also cover the legacy upload root, private `App_Data`, conventional private upload roots, local secrets/environment overrides, private key containers, database backups and disposable test outputs. Frontend rules protect local environment/secret overrides, accidental upload/private roots and test artifacts. Ordinary source, seed SQL, the test harness and public UI assets stay visible to Git. Custom upload/private storage must be outside the repository or explicitly added to ignore rules before use.

**Ignore rules do not affect already tracked files. All 94 tracked backend uploads remain tracked and untouched:**

| Tracked path group | Count | Classification | Required handling |
| --- | ---: | --- | --- |
| `PlatformJobsApi/wwwroot/uploads/resumes/*.pdf` | 65 | Potentially sensitive personal documents | Owner/privacy review before any public repository, archive or release distribution. |
| `PlatformJobsApi/uploads/resumes/*.pdf` | 1 | Potentially sensitive legacy personal document | Same review; do not assume non-webroot means safe to publish through Git. |
| `PlatformJobsApi/wwwroot/uploads/profiles/*` | 7 | Potentially sensitive personal images | Confirm synthetic provenance or publication consent. |
| `PlatformJobsApi/uploads/avatars/*` | 1 | Potentially sensitive legacy personal image | Same review. |
| `PlatformJobsApi/wwwroot/uploads/logos/*` | 20 | Unknown provenance | Intended public presentation does not establish demo provenance, consent or licensing. |

No backend upload was positively identified as an approved public demo asset without opening personal documents or obtaining provenance. Classification is precautionary, not a claim that these files contain real people. The same 94 file paths appear in reachable upload history; no additional historical-only upload paths were found. Older versions of those files may still exist in history.

The frontend has no tracked runtime upload directory. Its `public/icons`, fonts and design/background assets are intentionally public UI assets, not evidence of user-upload leakage. Portrait-like `public/images/Avatar.png`, `hero-person.png`, `moht.jpeg` and `user.png` have unknown provenance/consent in the inspected material; verify their rights before release. File contents were not displayed or analyzed for identity.

Reproduce the backend tracked-upload inventory without opening files:

```powershell
git ls-files -- PlatformJobsApi/wwwroot/uploads PlatformJobsApi/uploads PlatformJobsApi/App_Data
```

### Historical credentials and safe remediation

Targeted inspection of local reachable configuration/history blobs found historical nonempty JWT signing-key and email-password literals in `PlatformJobsApi/appsettings.json`. Current tracked configuration did not trigger those checks. Seven candidate configuration/schema blobs were reviewed in memory across history; values were never printed or written into this report. No equivalent configuration-history match was found in the frontend. This is a targeted review, not an exhaustive secret scan of every blob, remote ref, fork, artifact, log or backup.

The operator confirms the old JWT key has been replaced and the old email password revoked. Treat every historical literal as compromised; do not restore or reuse it. Verify all deployed instances, CI settings, SMTP grants and old environments use only the replacement credentials, and that old JWTs cannot be accepted. That live-provider verification remains unperformed here.

Before publishing source or release archives, an authorized owner must decide whether to retain approved synthetic assets or remove sensitive/unknown uploads from tracking and distribution. With explicit approval, preserve any needed files in restricted storage, then prepare a separate reviewed index-only removal; this report does **not** authorize it. Normal untracking does not remove historical disclosure. Any later history cleanup requires separate approval, collaborator coordination and review of forks/caches/backups; no history rewrite is performed or required by this task. Keep repository/distribution access restricted until that decision is resolved. Enable repository secret scanning/pre-commit or CI checks in a separately approved follow-up; ignore rules alone are insufficient.

## Minimum conditions for public demo accounts

Inspection: [DW-3 provisioning documentation](../../scripts/database/README.md) and `PlatformJobsApi/Tools/AccountProvisioning.cs` show explicit opt-in CLI commands, exact database/server confirmation, platformJobs refusal, serializable transaction, dynamically resolved scoped roles, unique synthetic national numbers, exact active fictional company identity, password hashing and conflict/password checks without modifying existing accounts. Provisioning exits before web startup and does not seed automatically.

These are normal accounts with real permissions, **not a demo safety boundary**. Before publishing their credentials:

- Keep the separately provisioned System/Admin identity and its credentials private. Restrict administrator access to approved operators/network paths. Demo users must never receive System/Admin, including indirectly through company roles.
- Use an isolated demo deployment/database and upload volume with synthetic data only. Do not connect it to production or a database holding real applicants/resumes. Use separate secrets and least-privilege database access; disable or sandbox outbound SMTP.
- Block or otherwise isolate destructive operations and shared-state abuse before public exposure: account deletion/deactivation/password reset, company deletion/renaming, ownership/member changes, job/application mutations and upload/storage exhaustion require a reviewed demo policy. Owner/last-Owner checks are authorization controls, not shared-demo protection. Use separately reviewed restrictions or disposable isolated sessions/snapshots; a reset schedule alone does not prevent abuse between resets.
- Keep provisioning disabled by default. Supply strong distinct passwords through User Secrets/environment/secret management; never source them from tracked config, URLs, command arguments, logs or this report. Disable the opt-in and clear process secrets afterward. Never publish administrator credentials with demo credentials.
- Existing idempotent provisioning never resets a lost password. Follow the documented recovery process; deleting/recreating disposable fixtures requires explicit operator review/approval, not a production workaround.
- HR/Recruiter demo accounts may exist, but their unfinished workflows are not approved new functionality. Monitor abuse and set demo-appropriate request/storage budgets before exposing the deployment.

No demo-specific restrictions or new functionality were implemented. **Public demo credentials remain blocked until these controls are verified.**

## Production deployment checklist — not yet verified

All items below require an authorized deployment owner; none is satisfied merely by this report.

- [ ] Supply a fresh strong `Jwt:Key`, exact issuer/audience and deliberate token lifetime from production secret management; keep JWT/SMTP credentials out of Git, images, frontend bundles and logs. Supply production `Email:Username` / `Email:Password` separately and enforce TLS. Validate replacement/revocation across every instance.
- [ ] Use an explicitly confirmed isolated deployment database and least-privilege application identity. Apply approved `20261129172919_AddUserSecurityStamp` after backup/schema review and before new code serves traffic. Do not mix old/new validators. Expect fresh login for legacy tokens. External SQL/admin credential or activation changes must rotate `security_stamp` too.
- [ ] Set an exact allowlist of production frontend CORS origins (scheme, host, port), with no credentialed wildcard or reflected origin. Current `Program.cs` allows only the development localhost origin: production requires a reviewed deployment change, not an assumption that this is environment-configurable today. CORS is not authorization.
- [ ] Enforce HTTPS at the public edge and API, secure TLS certificates and HSTS policy; reject insecure access. Behind a proxy, accept forwarded scheme/IP only from explicit trusted proxy addresses/networks with suitable hop limits. Strip spoofed client headers at the edge and verify the effective client IP/scheme. Current app does not configure forwarded-header trust; without reviewed proxy integration IP limits can group all clients under the proxy. Do not simply trust X-Forwarded-For.
- [ ] Verify production `environment.apiBase` and `signalR.hubUrl` in the frontend build. The tracked environment still contains development URLs and no production file replacement is configured. Angular environment values are public; no server secrets belong there.
- [ ] Tune `SecurityRateLimits` using production traffic/NAT patterns; verify 429 and Retry-After through the edge. Current fixed windows: login 20/60 s per IP; combined registration 10/600 s per IP; recovery 5/600 s per IP; reset 10/600 s per IP; uploads 30/60 s per verified account plus 120/60 s per IP. Queue size is zero; recovery timing floor is 750 ms plus 0–150 ms jitter. Configuration keys are `<Policy>:PermitLimit`, `<Policy>:WindowSeconds`, `PartitionBuckets` (default 16384) and the recovery timing settings. Environment variables use `SecurityRateLimits__Login__PermitLimit`, etc. Invalid settings fail startup; changes require restart. Salted finite buckets can collide; counters are process-local and reset on restart. IP-only auth limits do not stop distributed account attacks. Validate edge protections/load behavior separately.
- [ ] Mount persistent upload directories with least-privilege ACLs, capacity controls and protected backups. Set `ProfileFiles__PrivateRoot` outside webroot; never expose it via static aliases/CDN. Keep photo/logo storage durable and intentionally public only where approved. Git ignores provide no storage security. Validate SkiaSharp native runtime prerequisites on the actual deployment OS; Linux execution was not verified.
- [ ] Follow the non-destructive legacy resume migration/re-upload plan in DW-5.2. Preserve originals, verify ownership and content, and update references only in a separately approved transaction. Do not restore public legacy access or bundle tracked private uploads into public artifacts.
- [ ] Restrict administrator identities and deployment/operator access; verify current Admin revocation and reactivation behavior. Do not share administrator/demo credentials. Review any historical company memberships from the old hiring fallback; they were not automatically removed.
- [ ] Keep demo accounts private until the preceding demo safeguards are met, or deploy without public demo access.
- [ ] Deploy the current SignalR connection registry as a single API instance only. A backplane, multiple instances or managed transport needs separately reviewed connection routing/current-state authorization. Do not bypass guarded delivery with raw group broadcasts. Redact `access_token`, authorization headers, reset links and personal data at the proxy/APM/logging layers; preserve persistence/REST fallback.
- [ ] Resolve known Angular/frontend dependency vulnerabilities in DW-6 before public production release, then validate the resulting build/workflows. Exact advisory inventory/severity was not supplied in the inspected reports and was not rescanned here. No Angular/Nx/npm package was upgraded in DW-5 closure.
- [ ] Perform release-environment smoke checks and record deployment-specific evidence/owner acceptance, including migration, secret rotation, trusted proxies, CORS, private files, admin access and request limits. Previously passed local tests cannot establish these properties.

## Remaining risks and deferred work

Release gates are the unresolved tracked-file/provenance decision, verified production secrets/network/storage/migration configuration, demo protection if exposed, and DW-6 dependency remediation. Multi-instance SignalR is unsupported for this release; choose single-instance deployment or separately approve scale-out security work.

Browser local/session storage still exposes JWTs to same-origin XSS; HttpOnly cookies, MFA, refresh tokens and authentication redesign were not part of DW-5. Email issuance commits before SMTP, so failed delivery can leave an issued token and invalidate prior tokens; no outbox/retry feature exists. Timing padding is best effort when SMTP/database latency exceeds the floor. Upload validators are not malware scanning. Cleanup/retention, storage quotas and comprehensive load/distributed-failure testing remain separately reviewed work. Payloads already authorized/in flight cannot be recalled during revocation.

Employee management, new HR/Recruiter permissions and unfinished administrative features remain deferred. DW-5 closure neither implements them nor certifies their authorization. All future protected notification/file/account paths must preserve the current guards and transactional stamp/audit invariants.
