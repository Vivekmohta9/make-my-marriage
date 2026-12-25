# Make My Marriage — System Design Document

| Document control | Value |
| --- | --- |
| Version | 1.0 |
| Date | 24 December 2026 |
| Status | Architecture baseline; implementation and validation pending |
| Product baseline | [Wedding Planner PRD v3.0](https://chatgpt.com/library?file_id=libfile_fde3_f-46af76bcb4688191a0071bb09ef69407_52f3b55b75f881919bcccdc1da0ac421&account_id=personal) |
| Deployment target | Personal, non-commercial test project |
| Infrastructure budget | ₹0/month target, within free-tier limits |

> This document defines the system architecture, technology choices, infrastructure, quality practices and engineering approach. Detailed collection schemas, indexes and data relationships belong in a separate Database Design Document (DDD). Detailed endpoints, payloads, status/error contracts and OpenAPI specifications belong in a separate API Design Document (ADD).

## 1. Purpose and scope

Make My Marriage provides one private wedding-management workspace for the owner and a shareable digital invitation for guests. Start with a modular, reliable application that is easy to develop and maintain rather than a complex distributed system.

| Module | PRD reference | Responsibility |
| --- | --- | --- |
| Authentication and wedding setup | FR-01 | Owner access, recovery, onboarding, wedding settings |
| Dashboard | FR-02 | Derived planning, attendance and budget summaries |
| Events | FR-03 | Ceremony schedule, status, linked activities |
| Organizers | FR-04 | Contacts, responsibilities and assignment |
| Tasks | FR-05 | Due dates, priorities, assignment and completion |
| Guests | FR-06 | Household/person directory and event-level manual RSVP |
| Vendors | FR-07 | Vendor details, booking status and linked expenses |
| Expenses | FR-08A–C | Budget, estimates, commitments, manual payments/refunds |
| Invitations | FR-09 | Edit, preview, publish/unpublish, share, cover image |
| Cross-cutting quality | NFR-01–06 | Security, performance, usability, reliability, privacy, support |

MVP assumptions: one provisioned owner, one wedding, anonymous guests with an invitation link, organizer contacts without independent login, INR, English UI with Unicode content, Asia/Kolkata default time zone, responsive web only. The representative launch dataset is 1,000 guest records, 20 events, 500 tasks and 500 expenses, with 10 concurrent visitors; these are test targets rather than application-level hard limits.

Deferred: multi-user collaboration, multiple weddings, online RSVP, reminders, galleries/document storage, actual online payments, external integrations, AI, native/mobile apps and offline sync.

## 2. Approved architecture decisions and technology stack

| Area | Selection |
| --- | --- |
| Backend | .NET 10 LTS, ASP.NET Core Web API, C# |
| Frontend | Angular 22, TypeScript, Angular Material, SCSS |
| State management | Angular Signals and RxJS |
| Primary database | MongoDB Atlas M0 |
| Data access | Official MongoDB .NET Driver |
| Architecture | Modular Monolith + pragmatic Clean Architecture |
| Authentication | Email/password and Google OpenID Connect, one owner account |
| Session | ASP.NET Core secure HttpOnly cookie |
| Communication | Versioned REST over HTTPS, JSON, OpenAPI documentation |
| Image storage | MongoDB for one optional invitation cover; Cloudinary later |
| Source control | GitHub monorepo |
| Frontend hosting | Vercel Hobby |
| Backend hosting | Render Free, Docker |
| CI/CD | GitHub Actions and gated platform deployments |
| Testing | xUnit, Angular unit tests, integration tests, Playwright |
| Initial budget | Free tiers; no automatically enabled paid resources |

Use the latest supported compatible patches when initializing the project. Angular 22 requires compatible Node.js and TypeScript versions; select a supported Node major (e.g. 24.x at or above the Angular compatibility minimum), pin SDK/package versions and verify the host and MongoDB driver compatibility in CI. See references at the end.

**Rationale:** avoid microservices, Kubernetes, extra databases, Redis, messaging, complex role frameworks, full CQRS and event sourcing. Introduce them only when demonstrable requirements justify the cost. MongoDB is approved; its flexible model still needs explicit validation, consistency and integrity safeguards.

## 3. High-level design (HLD)

```mermaid
flowchart TB
    OWNER[Wedding owner]
    GUEST[Guest with invitation link]
    OWNER --> WEB[Vercel: Angular SPA]
    GUEST --> WEB
    WEB -->|Same-origin HTTPS API proxy| API[Render: ASP.NET Core Web API]
    OWNER <-->|Google sign-in| IDP[Google identity provider]
    API <-->|OIDC authorization-code flow| IDP
    API --> APP[Application feature services]
    APP --> DOMAIN[Domain rules]
    APP --> INFRA[Infrastructure adapters]
    INFRA -->|TLS database connection| DB[(MongoDB Atlas M0)]
    OPS[Local owner recovery and backup tools] -->|Restricted access| DB
```

Angular provides a private admin layout and a public guest layout. The .NET application owns authentication, authorization, business operations, data access and media delivery. Only server-side components can read MongoDB. The public invitation has a dedicated exposure policy; it is not an unrestricted read of wedding records.

The backend is one application/container. There is no separate deployment for each module.

## 4. Backend architecture and repository structure

### Clean Architecture

| Layer | Responsibility |
| --- | --- |
| Presentation/API | HTTP controllers, request validation, authentication, authorization, error handling |
| Application | Feature use cases, orchestration, DTOs, transaction boundaries |
| Domain | Entities, value objects, business invariants, state transitions |
| Infrastructure | MongoDB repositories, identity storage, image storage and external adapters |

Code dependencies point inward: Domain is independent; Application depends on Domain; Infrastructure implements Application interfaces; API composes the system. Controllers do not access MongoDB directly. Feature-specific repositories and query services support use cases; avoid unnecessary generic abstractions.

```text
MakeMyMarriage/
  backend/
    MakeMyMarriage.slnx
    src/
      MakeMyMarriage.Api/
      MakeMyMarriage.Application/
      MakeMyMarriage.Domain/
      MakeMyMarriage.Infrastructure/
    tests/
      MakeMyMarriage.Domain.Tests/
      MakeMyMarriage.Application.Tests/
      MakeMyMarriage.IntegrationTests/
    Dockerfile
  frontend/
    src/app/
      core/
      shared/
      layouts/
      features/
    vercel.json
  tests/e2e/
  docs/
    PRD.md
    SDD.md
    Database_Design.md       # future document
    API_Design.md            # future document
  .github/workflows/
  compose.yml
  .env.example
  README.md
```

Use dependency injection, asynchronous IO, cancellation tokens, typed configuration, a shared MongoClient per backend process, and feature-local services. Keep DTOs separate from persistence entities. Provide centralized exception handling and an injectable clock for date-dependent tests.

## 5. Frontend architecture

Use Angular standalone components with feature-based lazy routing. Shared components support forms, lists, dialogs, status indicators, loading/error/empty states and currency display. Core services provide authentication state, HTTP handling, guards and configuration. Angular Signals and RxJS are sufficient for the MVP; NgRx is deferred.

The admin layout includes dashboard, events, organizers, tasks, guests, vendors, expenses, invitation and settings. Authentication/setup have dedicated layouts; the guest invitation loads without access to private services.

Implement reactive forms, mobile-first responsive layouts, keyboard accessibility, server-side paginated/filterable lists (25/50 rows), unsaved-edit warnings and explicit confirmation for destructive or public-facing changes. Preserve in-progress input on recoverable failures, handle backend cold starts gracefully, and never silently overwrite stale changes. Route guards improve navigation; authorization is always enforced by the backend.

## 6. Data architecture and consistency

MongoDB Atlas is the single authoritative store. Use independently managed domain records, with bounded embedded details where they are read and updated together. Scope every private record and query to its owning wedding. Enforce relationships and uniqueness with application validation and suitable database constraints; do not assume relational foreign-key enforcement.

- Store money as integer paise, use exact arithmetic, and derive summary values from authoritative expense/payment data.
- Keep date-only wedding deadlines in the wedding's local calendar and audit timestamps in UTC.
- Use atomic writes and transactions for related changes, optimistic version checks for stale edits, and idempotency for payment and retry-prone create operations. Serialize conflicting wedding mutations when necessary to preserve referential integrity; verify transaction support on the selected Atlas tier.
- Keep guest attendance per ceremony distinct from guest directory totals. Prevent duplicate event membership, invalid seat counts and duplicated payments/refunds.
- Retain history on archiving, cancellation and payment voiding. Do not automatically delete related tasks, guests or financial records.
- Recompute dashboard metrics with consistent reads rather than maintaining separate copies of totals. Preserve audit records for important actions.
- Use versioned, backward-compatible schema migrations and verify indexes against representative queries.

The Database Design Document will define all collections, field types, embedded/reference choices, relationships, indexes, validation constraints, transaction boundaries, migration strategy and sample documents.

## 7. API communication architecture

The Angular frontend communicates with ASP.NET Core through a versioned REST interface. Vercel forwards same-origin API traffic to Render; the API host is still independently protected and validated. Private calls require authentication and wedding ownership checks. Public invitation calls use only scoped, explicitly permitted information.

Use JSON, separate request/response models, standard HTTP semantics, structured Problem Details, server-side filters/pagination, request correlation IDs, and concurrency/idempotency controls. OpenAPI documentation is available in development and restricted from the public production surface. Cookie-protected mutations require antiforgery checks; no private or revocable invitation data is shared through CDN caching.

The API Design Document will specify routes, HTTP methods, DTOs, response codes, authorization requirements, filters, error models, file transfer and examples. No endpoint catalogue or contracts are defined in this SDD.

## 8. Authentication, authorization and security

### Authentication

Both methods resolve to **one pre-provisioned owner**, not two accounts. Public registration is disabled.

```mermaid
flowchart TD
    A[Owner login] --> B{Login method}
    B -->|Email and password| C[ASP.NET Core Identity validation]
    B -->|Google| D[Google OIDC code flow with PKCE]
    C --> E{Matches active authorized owner?}
    D --> E
    E -->|Yes| F[Secure session cookie]
    E -->|No| G[Access denied]
    F --> H[Private planner]
```

- Use ASP.NET Core Identity's established password hashing, lockout, password validation and security-stamp mechanisms with a tested MongoDB Identity store; do not implement password cryptography.
- Provision the owner through a restricted local maintenance command with an interactive secret prompt, never a default password or public registration endpoint. Email/password is the explicit interpretation of email sign-in.
- Link Google to that existing owner only from a recently authenticated owner session with reauthentication; validate provider issuer, audience, state, nonce, verified email and immutable provider subject. Do not auto-provision or merge accounts solely on matching email.
- Use secure HttpOnly session cookies (appropriate SameSite policy), antiforgery tokens for mutations including login/logout, short session lifetime, rate limits and lockout. Revoke sessions on password changes or disabled account; validate the security stamp against the owner record.
- Use the Google OAuth console's authorized callback URL on the canonical Vercel test origin; handle proxy host/scheme safely, validate redirects and never trust arbitrary forwarded headers. Confirm cookie, Google callback and CSRF behavior on actual hosts before feature development.
- Password recovery in the test environment uses a documented restricted owner-operated local reset command (fresh password, session invalidation and audit). Google account recovery remains with Google. No SMTP provider or automated reset email is introduced yet.
- Render Free can lose local data-protection keys on restart: occasional re-login is accepted for test. For real use, provide durable, protected key storage and verified recovery before release.

### Authorization and security

| Concern | Control |
| --- | --- |
| Unauthorized access | Backend owner and wedding-scope checks on every private operation |
| Secret management | Store database credentials, Google secrets and sensitive settings only in secured server-side environment variables |
| Database network | TLS, least privilege, allowlist Render outbound ranges and approved local/admin IPs; no unrestricted database access |
| Browser security | HTTPS, secure cookies, CSRF protection, safe HTML rendering, CSP, restrictive CORS if required |
| Abuse prevention | Rate limits, validation, upload limits and generic sign-in/public-link errors |
| Private data | No guest PII, expenses, internal notes or secrets in public invitation responses or logs |
| CSV exports | Owner-only, filtered correctly, protect against spreadsheet formula injection |
| Privacy lifecycle | Owner export and deletion process, sensible retention and sanitized audit logs |

## 9. Image storage and invitation design

For MVP, use MongoDB binary media storage behind an application interface (IImageStorageService). This allows Cloudinary or dedicated object storage to replace it when galleries, receipts or larger media are required. MongoDB documents support bounded files below the 16 MiB BSON limit; keep each asset separate from business records.

```mermaid
flowchart LR
    UP[Owner uploads cover] --> VAL[API authorization and image validation]
    VAL --> PROC[Decode, resize, strip metadata]
    PROC --> STORAGE[MongoDB media adapter]
    STORAGE --> VIEW[Controlled invitation image delivery]
```

- Allow one optional current cover per wedding; accepted JPEG, PNG, WebP, maximum 5 MiB input. Check actual file content, pixel dimensions and decoding; reject corrupt, oversized or disallowed files. Re-encode to reduce size and remove EXIF metadata, delete replaced assets safely, and avoid serving originals or storing files on Render's ephemeral disk.
- Support a bundled sample cover if none is uploaded. Owner can preview before publishing.
- Generate unguessable, revocable invitation links using cryptographic randomness; protect token storage and redact tokens from logs. Authorize the cover against the current published invitation or the owner's private preview.
- Resolve permitted selected non-cancelled events from current data; unpublish when the last eligible event is unavailable. Require confirmation before edits change public content. Disable shared caching for revocable links and their cover files; use noindex and a restrictive referrer policy.
- Unpublishing/rotation blocks subsequent requests using the old link. It cannot recall screenshots, already downloaded content or copies made by recipients.

## 10. Hosting, deployment and delivery pipeline

```mermaid
flowchart TD
    REPO[Private GitHub monorepo] --> CI[GitHub Actions: build and test]
    CI -->|Approved main commit| FRONT[Vercel Hobby: static Angular build]
    CI -->|Approved main commit| BACK[Render Free: Dockerized .NET API]
    FRONT -->|External rewrite; same-origin API| BACK
    BACK -->|TLS| ATLAS[(MongoDB Atlas M0)]
```

Vercel hosts the compiled Angular SPA over HTTPS. Configure API rewrites before SPA route fallback. Render builds the backend Dockerfile and binds ASP.NET Core to the host-provided port; use a non-root runtime where supported and health checks. Choose geographically compatible backend/database regions available on free plans. Verify Vercel-to-Render routing, auth, upload limits and cold-start behavior.

| Resource | Test plan | Constraint |
| --- | --- | --- |
| Vercel | Hobby | Personal/non-commercial use; quotas |
| Render | Free web service | Sleeps after 15 min idle, approximately 1 min wake-up; 750 shared instance hours/month; ephemeral local disk |
| Atlas | M0 Free | 512 MB data + indexes; limits vary by current offering; manual backups |
| Image storage | Atlas M0 | Counts toward database space; no gallery |
| GitHub | Free plan | Actions/build quotas |
| Domain and HTTPS | Provider subdomain and TLS | No purchased domain needed initially |

Target ₹0/month while within current quotas. Do not add paid services or enable automatic upgrades. Check usage/limits before deployment and monitor them thereafter. Free services may change or suspend traffic; do not advertise a production SLA.

### Environments and CI/CD

- **Local:** Angular dev server with same-origin API development proxy, .NET API and Docker Compose MongoDB replica set for transaction tests. Use local secrets outside Git.
- **CI:** isolated databases and synthetic test data; build/lint/unit/integration checks and end-to-end smoke tests.
- **Hosted test:** separate credentials, synthetic data, deployed frontend/backend/Atlas. Attach CI pass to protected main branch or trigger deployment manually after passing checks; no unchecked automatic deployment from feature branches. Document exact provider configuration in the implementation runbook.
- **Production (future):** separate environment, production secrets, reliable always-on API/backup/storage, durable session keys, recovery and privacy gate.

CI verifies dependency lockfiles, .NET restore/build/test, Angular install/build/test and Docker build. Deploy compatible backend changes before dependent frontend changes; use additive changes, tagged revisions and a tested rollback process. Keep secret values in host/CI secret stores only.

## 11. Quality, observability and resilience

| PRD quality | Architecture target and validation |
| --- | --- |
| Security (NFR-01) | Owner-only private data, verified sign-in/recovery, authorization and abuse tests |
| Performance (NFR-02) | Indexed reads, pagination, lean payloads, lazy Angular chunks; measure mobile load against PRD 3 s target with 10 concurrent visitors, report warm and cold results separately |
| Usability (NFR-03) | Accessible labels/focus, responsive at 360 px, desktop and mobile browser tests |
| Reliability (NFR-04) | Consistent writes and retry safety, persistence after restart, tested backups; real-use target 24 h maximum data loss and recovery within 4 h |
| Privacy (NFR-05) | Minimal public response, owner-only exports, no credentials/PII in logs, deletion process |
| Supportability (NFR-06) | Structured logs, correlation IDs, health/readiness checks, safe rollback and runbook |

Use ILogger structured console output and provider logs, with timestamp, request/correlation ID, operation, duration and sanitized outcome. Avoid logging request bodies, credentials, invitation tokens, guest contacts or payment references. Provide separate liveness and database readiness checks without leaking configuration. Use central error mapping, safe user-facing messages and actionable internal diagnostics.

No cache or external monitoring service initially. Review host logs, cold starts, storage and build quotas. Use consistent query snapshots where needed, bounded read/write resources and backoff only for safe operations. For an ambiguous payment request retry with the same operation ID; do not submit a fresh payment.

### Backup and recovery

During test, use encrypted manual MongoDB database dumps, stored outside the cloud services; pause mutations for a consistent cross-record backup. Test restoring into an isolated database, verify owner access, images, event totals and financial reconciliation; recover credentials/configuration through secured procedures, not from Git. Retain backups deliberately and delete them according to the owner's retention needs. Record backup and restore timestamps. For real wedding use, adopt automated daily backups and prove the PRD recovery targets before launch. Free-tier cold starts, occasional sign-in reset and manual recovery are accepted test limitations, not production acceptance criteria.

## 12. Testing and release acceptance

| Test layer | Focus |
| --- | --- |
| Unit | State transitions, exact money calculations, attendance/guest counts, dates and domain validation |
| Integration | Real MongoDB replica set, indexes/constraints, transactions, concurrent edits, idempotency and Identity store |
| Frontend | Reactive forms, guards, error/empty states, filters, mobile responsiveness |
| End-to-end | Both login methods, setup, event/task/organizer flow, guests/RSVP, vendor/expense ledger, publish/rotate/unpublish, CSV |
| Security | Owner-only access, CSRF, invalid Google identity/linking, password reset/revocation, disallowed file, revoked public link and privacy |
| Operational | Actual hosted API routing/cookies, cold start, restart persistence, backup restore and rollback |
| Performance | PRD representative data and concurrent visitors, warm versus cold response times |

Trace acceptance directly to PRD v3.0 T01–T06. A test release must pass functional/security criteria and explicitly record any accepted hosting-related quality exceptions. A real wedding launch requires all P0 acceptance gates, verified privacy and reliable backup/recovery/performance; it is not automatically approved by a successful demo.

## 13. Implementation roadmap and future growth

| Stage | Deliverable and exit |
| --- | --- |
| 0. Technical spike | Confirm free-host compatibility, .NET/Angular build, MongoDB transactions, both sign-in methods, proxy/CSRF/cookies, image validation and backup restore |
| 1. Foundation | Separate database/API designs; project skeleton, authentication, owner provisioning, wedding setup |
| 2. Planning | Event, organizer and task features plus linked detail screens |
| 3. Guest management | Guest directory, manual attendance, export |
| 4. Finance | Vendor and expense/payment/refund workflow, reconciliation |
| 5. Experience | Dashboard, invitation, cover, publish and privacy checks |
| 6. Hosted MVP | Test, deploy, document known free-tier exceptions, user acceptance |

Keep module boundaries and wedding ownership context intact for future multi-owner/multi-wedding support. When usage justifies it, replace media adapter with Cloudinary/object storage, upgrade Atlas and always-on API hosting, add shared key storage, monitoring, automated backups and only then consider caching or separately deployed services. No feature creep in P0.

## 14. Risks and remaining validation

| Risk | Mitigation / decision |
| --- | --- |
| Identity store and Google linking require care | Use established framework services; test one-owner link, lockout, recovery and session revocation before other features |
| Vercel proxy + Render cold start may affect login or uploads | Test actual deployment path, callback URI, timeouts and 5 MiB upload; provide clear retry UX |
| Free-tier hosting cannot guarantee real-wedding service levels | Synthetic test data, monitor quotas, explicit production upgrade gate |
| M0 data limits and manual recovery | Bound image usage, monitor storage, encrypted backups, restoration drill |
| MongoDB references lack relational FK enforcement | Explicit domain validation, transactions, concurrency checks and detailed DDD |
| Guest list or payment information exposure | Separate approved public projection and owner-only private APIs |
| Scope expansion | PRD-based milestones; move P1/P2 into backlog |

Approved choices are recorded in section 2. Owner's actual identity, provider accounts, application URL, regions, package patch versions, credentials, restored backup and performance results remain configuration/implementation tasks. No infrastructure has been provisioned by this document.

## 15. Companion documents

1. **Database Design Document:** collection schemas, relationship diagrams, embedding/reference strategy, indexes, validation, transactions, migrations and example records.
2. **API Design Document:** REST endpoint catalogue, DTOs, request/response examples, authorization policy, versioning, error responses, pagination, idempotency and OpenAPI contract.
3. **UI/UX Design and Backlog:** wireframes, design system and implementation stories (separate).

This SDD is the architectural baseline; the companion designs must align to PRD v3.0 and the decisions recorded here.

## References

Official documentation reviewed during architecture planning; verify current limits, stable versions and account availability at implementation.

- [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy)
- [Angular versions and compatibility](https://angular.dev/reference/versions)
- [MongoDB .NET driver compatibility](https://www.mongodb.com/docs/drivers/compatibility/)
- [MongoDB transactions in .NET/C#](https://www.mongodb.com/docs/drivers/csharp/current/crud/transactions/)
- [MongoDB BSON document limits](https://www.mongodb.com/docs/manual/core/document/)
- [Atlas Free cluster limitations](https://www.mongodb.com/docs/atlas/reference/free-shared-limitations/)
- [Atlas backup and restore](https://www.mongodb.com/docs/atlas/backup-restore-cluster/)
- [ASP.NET Core Identity custom storage providers](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-custom-storage-providers)
- [ASP.NET Core OpenID Connect authentication](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-oidc-web-authentication)
- [Google OpenID Connect](https://developers.google.com/identity/openid-connect/openid-connect)
- [ASP.NET Core antiforgery](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery)
- [ASP.NET Core data protection key management](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/default-settings)
- [Vercel Hobby](https://vercel.com/docs/plans/hobby)
- [Vercel external rewrites](https://vercel.com/docs/routing/rewrites)
- [Render Free deployment](https://render.com/docs/free)
- [Render outbound IP addresses](https://render.com/docs/outbound-ip-addresses)
- [Cloudinary future media storage](https://cloudinary.com/pricing)
