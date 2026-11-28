\# DW-4 — Functional Testing Report



\*\*Project:\*\* Dawwir Platform  

\*\*Date:\*\* 2026-11-28  

\*\*Testing method:\*\* Manual functional testing  

\*\*Environment:\*\* Local Angular frontend, ASP.NET Core 10 API, SQL Server — Dawwir\_Test



\## Test Summary



| Module | Passed | Failed | Not Implemented | Not Confirmed |

|---|---:|---:|---:|---:|

| Backend Authentication | 9 | 0 | 0 | 0 |

| Public Pages | 8 | 0 | 0 | 1 |

| Job Seeker | 13 | 0 | 0 | 0 |

| Company Owner | 15 | 0 | 0 | 0 |

| Admin Dashboard | 12 | 0 | 4 | 0 |

| Notifications | 7 | 0 | 1 | 0 |

| \*\*Total\*\* | \*\*64\*\* | \*\*0\*\* | \*\*5\*\* | \*\*1\*\* |



\## Verified Features



\- Authentication for all five account types.

\- Invalid password rejection.

\- Basic administrator endpoint authorization.

\- Public job search and filtering.

\- Job and company details.

\- Job seeker profile management.

\- Skills, languages and resume upload.

\- Saved jobs and job applications.

\- Company profile and job management.

\- Applicant management and interview scheduling.

\- Administrator statistics and charts.

\- Administrator user and company management.

\- Notification delivery, persistence and read status.



\## Development Backlog



\- Complete HR and Recruiter role permissions.

\- Admin job listing.

\- Admin job status management.

\- Admin application management.

\- Admin company review management.

\- Real-time notification delivery without page refresh.



\## Pending Verification



\- Location-based job filtering.

\- Comprehensive role and resource authorization.

\- Security and negative-path testing.



HR and Recruiter functional workflows were excluded from the test totals because their features are not fully implemented.



\## Environment and Safety



Testing was performed against the isolated Dawwir\_Test database. The original platformJobs database was not targeted for functional testing.



Demo accounts have actual application permissions and must not be publicly exposed before appropriate security controls are implemented.



\## Conclusion



All 64 executed functional checks passed. Five planned features are not implemented, and one remains unconfirmed.



No application code changes were required during this phase. Results are based on manual testing and do not constitute a comprehensive security audit.



\## Next Phase



DW-5 — Security \& Permissions.

