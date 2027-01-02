# Make My Marriage — Agent Guidance

## 1. Project overview

Make My Marriage is a responsive wedding-planning web app with one private workspace for a couple and one shareable public invitation. The MVP covers owner access and setup, dashboard, ceremonies, organizers, tasks, household/person guests with manually recorded per-event attendance, vendors, expenses and payment/refund records, invitation publishing, and basic CSV export.

P0 is one provisioned owner, one wedding and one public invitation. Guests are anonymous link visitors; organizers are contacts without accounts. Keep P1/P2 ideas out of P0 unless the product owner explicitly approves a scope change.

## 2. Source-of-truth documents

- `docs/Wedding_Planner_MVP_PRD.md` — product scope, user journeys, business rules and acceptance criteria.
- `docs/Make_My_Marriage_SDD.md` — system architecture, technology choices, security, quality and delivery approach.
- `docs/Make_My_Marriage_Database_Design.md` — MongoDB collections, fields, indexes, validation, transactions and lifecycle rules.
- `docs/Make_My_Marriage_API_Design.md` — REST routes, DTOs, status codes, headers, authorization and API behavior.
- `ui-ux/stitch_make_my_marriage_dashboard/stitch_make_my_marriage_dashboard/make_my_marriage_design_system.md` — visual tokens, typography, spacing and design language.
- `ui-ux/stitch_make_my_marriage_dashboard/stitch_make_my_marriage_dashboard/` — Stitch screen exports; use relevant `code.html` and `screen.png` files as visual references.

Treat these as approved development baselines. Use the PRD for product behavior, SDD for architecture, Database Design for persistence, API Design for contracts and Stitch for visual guidance. If material requirements conflict or a document does not settle a decision, pause the affected work and ask for clarification. Do not resolve ambiguity by inventing behavior.

## 3. Repository structure

- `backend/src/MakeMyMarriage.Api/`, `MakeMyMarriage.Application/`, `MakeMyMarriage.Domain/`, `MakeMyMarriage.Infrastructure/` — HTTP composition, use cases, domain rules and external adapters.
- `backend/tests/MakeMyMarriage.Domain.Tests/`, `MakeMyMarriage.Application.Tests/`, `MakeMyMarriage.IntegrationTests/` — isolated domain/application tests and integration coverage.
- `frontend/` — Angular application; `src/app/core/` holds API/theme/preferences, `features/` holds lazy feature screens, `layouts/` separates auth/setup/private/public shells, and `shared/` holds reusable presentation pieces.
- `docs/` — approved product and engineering baselines.
- `ui-ux/` — preserved Stitch exports and design references.
- `.github/workflows/` — GitHub Actions CI; deployment workflows remain future work.

Keep work in the existing boundaries. Add folders or projects only when required by approved architecture or implementation needs.

## 4. Technology stack

- Backend: .NET 10 LTS, ASP.NET Core Web API, C# and the official MongoDB .NET Driver.
- Frontend: Angular 22, TypeScript, Angular Material and SCSS; Angular Signals and RxJS.
- Database: MongoDB Atlas M0 for the planned hosted test environment; MongoDB is accessed only by the backend.
- Tests: xUnit for .NET, Vitest through Angular’s unit-test builder, integration tests against a MongoDB replica set, and Playwright for planned end-to-end tests.
- Planned hosting: Angular SPA on Vercel Hobby, ASP.NET Core API on Render Free, MongoDB Atlas, same-origin API forwarding, existing GitHub Actions CI, and future gated deployment workflows.

Pin supported SDK/runtime/package versions. Verify Angular 22’s Node.js and TypeScript compatibility, the MongoDB driver/runtime pairing, and hosting support together; do not assume a version combination without checking it in the relevant build/CI work.

Do not introduce third-party dependencies without a justified requirement. Obtain approval before adding dependencies outside the approved technology stack.

## 5. Backend engineering guidelines

- Keep a modular monolith. Dependencies point inward: Domain is independent; Application depends on Domain; Infrastructure implements Application interfaces; Api composes the app. Controllers do not access MongoDB directly.
- Apply SOLID where it improves clarity and changeability. Prefer feature-specific repositories/query services and focused interfaces; do not add a generic repository layer by default.
- Use dependency injection, typed configuration, one shared `MongoClient` per backend process, asynchronous I/O and `CancellationToken` propagation.
- Keep API DTOs separate from persistence documents. Validate request shape at the boundary and enforce business invariants and ownership on the server.
- Avoid unnecessary code duplication, hardcoded configuration values and magic values. Use meaningful names and appropriately scoped reusable components.
- Map failures centrally to safe Problem Details responses. Do not leak stack traces or database details to clients.
- Keep abstractions proportional to the MVP; avoid speculative frameworks, duplicate layers and overengineering.

## 6. Frontend engineering guidelines

- Use standalone Angular components, feature-based organization and lazy-loaded routes. Keep private admin, auth/setup and public invitation layouts appropriately separate.
- Use Angular Material and SCSS with the approved design tokens. Use Signals and RxJS for state and asynchronous flows; NgRx is not part of the approved MVP.
- Keep strict TypeScript enabled. Use typed API models and reactive forms with explicit validation, loading, empty, success and error states.
- Build reusable components for repeated patterns such as forms, lists, dialogs, status indicators and currency display. Preserve user input on recoverable failures, warn about unsaved edits and handle stale writes explicitly.
- Frontend guards improve navigation only; backend authorization remains authoritative.

## 7. UI/UX guidelines

- Use the approved Stitch screens as visual references, not as executable specifications. Do not infer new business requirements from prototype interactions or sample data.
- Follow the Modern Lavender design system: restrained lavender accents, layered light/dark surfaces, clear typography and semantic status colors. Use Inter for private app UI; reserve editorial display styling for the public invitation as specified by the design system.
- Preserve the approved hybrid navigation: a top navigation/header and a left sidebar on desktop. The sidebar can be expanded or collapsed; use the mobile menu/drawer at narrow widths.
- Support Light, Dark and System theme preferences.
- Make layouts responsive and keyboard accessible. Use visible focus, labels, readable contrast, status text that does not rely on color alone, and touch targets suitable for mobile.
- Stitch HTML uses Tailwind utilities in exported prototypes. Do not add Tailwind CSS solely to reproduce those exports; implement the approved visuals with Angular Material and SCSS.

## 8. Database guidelines

- Follow `docs/Make_My_Marriage_Database_Design.md`. Scope every private record and query to its wedding and verify owner authorization; never trust client-supplied ownership fields.
- Keep the approved collection model and embedded attendance/payment structures. Add no undocumented collection or schema change without approval. Use versioned, backward-compatible migrations; do not run destructive migrations automatically at startup.
- Implement the specified indexes, BSON validation and application-level relationship/state validation. Use stable sorting and pagination; verify indexes against actual queries.
- Store currency as integer paise with checked exact arithmetic. Use UTC server timestamps; represent calendar dates as ISO date-only values and compare them in the wedding time zone.
- Enforce optimistic version checks and idempotency for writes. Use transactions for the documented multi-record changes, with the wedding write fence and audit/receipt behavior defined by the database and API documents. Verify transaction support in the chosen MongoDB environment.
- Derive dashboard and finance summaries from source data; do not persist duplicate totals.

## 9. API guidelines

- Follow `docs/Make_My_Marriage_API_Design.md`. Use versioned REST under `/api/v1`, JSON camelCase DTOs, and the documented routes and state actions. Do not invent business endpoints or expose persistence entities.
- Return consistent status codes and Problem Details. Validate inputs and business rules server-side; scope private lookups to the authorized owner and wedding.
- Use secure cookie authentication and antiforgery protection for mutations. Require `X-Expected-Version` for existing-resource writes and the documented `Idempotency-Key` behavior for wedding-scoped writes. Confirm destructive, terminal, reopen and live-public-content changes as specified.
- Keep public invitation responses to the explicitly allowed projection. Use no-store behavior for private/revocable responses and never expose token internals.

## 10. Security guidelines

- Support email/password and Google OpenID Connect for the same pre-provisioned owner. There is no public registration. Use ASP.NET Core Identity; do not implement password cryptography.
- Enforce authentication, owner identity and wedding scope on the server for every private operation. Treat client-side guards as navigation aids only.
- Validate lengths, formats, enum values, file content and business state at trusted boundaries. Apply secure cookies, antiforgery checks, safe redirects and the documented rate limits.
- Keep credentials and sensitive configuration in secured environment/secret stores, never in source, Angular configuration or example files. Do not commit local secrets, certificates or private keys.
- Protect guest contact details, invitation tokens and financial/payment information. Do not log credentials, tokens, raw request bodies, guest contact data, search PII, image bytes or payment references. Log only sanitized operational context.

## 11. Testing guidelines

- Add domain unit tests for state transitions, money, attendance, dates and invariants; application unit tests for use cases and orchestration.
- Integration tests should exercise MongoDB indexes, validators, transactions, optimistic concurrency, idempotency and the Identity store against a replica set.
- Add Angular unit tests for forms, guards, loading/error states, filters and responsive behavior. Use Playwright for the approved owner and guest journeys and privacy boundaries.
- Run the checks relevant to a change. Never claim a build, test or validation succeeded unless it was actually executed and passed; report skipped or unavailable checks plainly.

## 12. Development workflow

- Inspect existing code and read the relevant approved documentation before changing behavior.
- Follow only the user’s explicitly approved scope. Implement incrementally and do not continue automatically into the next development phase.
- Ask for clarification when a material requirement conflicts or remains unspecified. Preserve unrelated user changes and avoid broad cleanup outside the task.
- When an approved implementation changes an API contract, database schema, business rule or architectural decision, update the relevant approved documentation as part of that authorized change.
- Do not commit, push or deploy without authorization.
- At task completion, report the implementation summary, files created or modified, acceptance criteria covered, build and test results, known limitations and pending issues, and any deviations from approved requirements.

## 13. Prohibited architectural changes

Do not introduce microservices, Kubernetes, extra databases, Redis, message brokers, full CQRS/event-sourcing frameworks, generic repositories by default, complex role frameworks, or NgRx without a separately approved need. Do not add public owner registration, organizer accounts, multi-wedding support, online guest RSVP, automated reminders/messages, real payment processing, marketplace, gallery/document vault, bulk import, AI features or other P1/P2 scope to the MVP without explicit approval.

## 14. Build and validation commands

All seven backend projects target .NET 10 in `backend/MakeMyMarriage.slnx`; the SDK baseline is pinned in the root `global.json`. The API has centralized Problem Details, request correlation/timing, and liveness/readiness at `/api/v1/health/live` and `/api/v1/health/ready`. Readiness has a bounded read-only MongoDB check. Local MongoDB uses the root Compose file and a single-node `rs0` replica set, bound to loopback port `27018`. MongoDB conventions are scoped to persistence document types. Migrations use a separate explicit `--migrate` command and a leased `schemaMigrationLocks` record; migrations never run automatically at API startup. The following commands have been executed from the repository root and succeeded:

```powershell
docker compose config
docker compose up -d
docker compose ps
dotnet restore backend/MakeMyMarriage.slnx
dotnet build backend/MakeMyMarriage.slnx --no-restore
dotnet test backend/MakeMyMarriage.slnx --no-build
```

The latest default backend run passed 46 tests and skipped 12 opt-in live MongoDB tests. The latest live run passed 12 tests, covering connectivity, primary status, CRUD, transactions, readiness, migration history and leases. Migration unit tests cover retry after partial work, checksum mismatch, duplicate ordinals, and lease-loss cancellation. Tests use uniquely named disposable databases and drop only those databases. Named-volume persistence was verified across an actual `docker compose restart mongodb`. API HTTP smoke checks have verified health endpoints and safe Problem Details behavior. Domain and Application test projects currently have no test cases.

The Angular application is scaffolded with Angular 22 and Node.js 22.22.3 as pinned by `frontend/.nvmrc`. Start its development server from `frontend/` with `npm start`. These validation commands have been executed successfully from that directory:

```powershell
npm ci
npm test
npm run build
```

The current Angular run passed 18 unit tests. Production builds replace the route module, excluding the development planning preview routes and components from the output. The GitHub Actions workflow runs backend restore/build/tests and frontend install/tests/production build; it has not yet been verified by a GitHub-hosted run. The Angular proxy uses the documented local API port, but browser-to-API connectivity has not been verified in this development environment. Playwright commands remain pending until end-to-end test scaffolding is approved and added. Report test discovery and execution accurately, and do not claim checks passed unless they were executed.
