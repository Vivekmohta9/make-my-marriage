# Make My Marriage

## 1. Project overview

Make My Marriage is planned as a responsive wedding-planning web application. It will provide one private workspace for a couple to organize a single wedding and one shareable public digital invitation for guests.

## 2. MVP features

The following features are planned for the MVP; they are not implemented yet:

- Wedding setup and owner authentication
- Dashboard
- Events and ceremonies
- Tasks
- Guest management and manually recorded event attendance
- Organizer contacts
- Vendors
- Expenses, payments and budget management
- Digital wedding invitation

## 3. Technology stack

- .NET 10 LTS and ASP.NET Core Web API
- Angular 22 and TypeScript
- Angular Material and SCSS
- MongoDB
- xUnit and Playwright, with Angular unit and backend integration tests
- GitHub Actions for planned CI/CD

## 4. Architecture

The approved design is a modular monolith using pragmatic Clean Architecture. The repository is organized as a monorepo so the backend, frontend, tests, documentation and future workflows can evolve together.

The backend layers are:

- **Api** — HTTP endpoints, authentication, authorization, request handling and application composition.
- **Application** — use cases, orchestration, DTOs and application interfaces.
- **Domain** — business entities, invariants and state transitions.
- **Infrastructure** — MongoDB repositories, identity storage and external adapters.

Dependencies point inward: Domain is independent, Application depends on Domain, Infrastructure implements Application interfaces, and Api composes the application. MongoDB is accessed by the backend only.

## 5. Repository structure

```text
make-my-marriage/
├── .github/
│   └── workflows/                         # Empty; future CI/CD workflows
├── backend/
│   ├── src/
│   │   ├── MakeMyMarriage.Api/            # Empty; backend project pending
│   │   ├── MakeMyMarriage.Application/    # Empty; backend project pending
│   │   ├── MakeMyMarriage.Domain/         # Empty; backend project pending
│   │   └── MakeMyMarriage.Infrastructure/ # Empty; backend project pending
│   └── tests/
│       ├── MakeMyMarriage.Domain.Tests/        # Empty
│       ├── MakeMyMarriage.Application.Tests/   # Empty
│       └── MakeMyMarriage.IntegrationTests/    # Empty
├── docs/
│   ├── Make_My_Marriage_API_Design.md
│   ├── Make_My_Marriage_Database_Design.md
│   ├── Make_My_Marriage_SDD.md
│   └── Wedding_Planner_MVP_PRD.md
├── frontend/                               # Empty; Angular app pending
├── ui-ux/
│   └── stitch_make_my_marriage_dashboard/
│       └── stitch_make_my_marriage_dashboard/
│           ├── make_my_marriage_design_system.md
│           └── [Stitch screen export folders and supplied assets]
├── .editorconfig
├── .gitattributes
├── .gitignore
├── AGENTS.md
└── README.md
```

## 6. Project documentation

- [Product Requirements Document](docs/Wedding_Planner_MVP_PRD.md)
- [System Design Document](docs/Make_My_Marriage_SDD.md)
- [Database Design Document](docs/Make_My_Marriage_Database_Design.md)
- [API Design Document](docs/Make_My_Marriage_API_Design.md)
- [Agent and contributor guidance](AGENTS.md)
- [Stitch design system](ui-ux/stitch_make_my_marriage_dashboard/stitch_make_my_marriage_dashboard/make_my_marriage_design_system.md)

## 7. UI/UX design

The planned application follows the Modern Lavender design system and uses responsive layouts. The private desktop workspace uses hybrid navigation with a top header and a collapsible left sidebar; narrow layouts use mobile navigation. Light, Dark and System theme preferences are planned. Google Stitch exports are visual references; their prototype interactions do not independently define product requirements.

## 8. Development environment

Prerequisites for backend development are Git, the .NET 10 SDK selected by `global.json`, and Docker Desktop running Linux containers through WSL2. Frontend work also requires a Node.js version compatible with Angular 22, its selected package manager, and a supported browser.

### Local MongoDB replica set

The root `compose.yaml` starts a pinned MongoDB 8.0 single-node replica set for local development. It binds only to `127.0.0.1:27018`, uses replica set `rs0`, and persists data in the project-scoped `make-my-marriage_mongodb_data` volume. The health check initializes the replica set once when needed and reports healthy only after its member becomes PRIMARY.

Named-volume persistence was verified across an actual `docker compose restart mongodb`: a synthetic document was read back unchanged using a new .NET MongoClient after the service returned healthy and `rs0` was PRIMARY. The uniquely named temporary database was then dropped; no named volume was deleted.

### Backend API foundation

The API exposes `GET /api/v1/health/live` and `GET /api/v1/health/ready`. Liveness does not query MongoDB. Readiness performs a bounded, read-only ping and checks that the server is a writable replica-set primary. It returns only `{"status":"healthy"}` or `{"status":"unavailable"}` and uses HTTP 503 when MongoDB is unavailable or not ready.

API errors use RFC Problem Details with a stable `code` and a `traceId`; request responses also return the matching `X-Request-Id`. Model validation uses a consistent `errors` dictionary. Unexpected errors return a generic 500 response. Request logs record method, endpoint template, status, duration and trace ID; they do not log request bodies, query strings, credentials or exception messages.

MongoDB serialization conventions are scoped to Infrastructure persistence document types: ObjectId IDs retain BSON ObjectId representation, element names are camelCase, enums are strings, and DateTime values use UTC BSON dates. The transaction executor uses snapshot reads and majority-acknowledged writes and propagates cancellation.

### Explicit MongoDB migrations

Migrations do not run during API startup. After confirming the effective `MongoDB:ConnectionString` and `MongoDB:DatabaseName` target, run the explicit command from the repository root:

```powershell
dotnet run --project backend/src/MakeMyMarriage.Api/MakeMyMarriage.Api.csproj -- --migrate
```

This command currently bootstraps only the validated `schemaMigrations` and `schemaMigrationLocks` metadata collections; no business migrations are registered yet. Migration IDs use a unique, nonzero six-digit zero-padded ordinal followed by a lowercase name (for example, `000001_create_events`), and each migration provides a stable SHA-256 checksum. Runs acquire a MongoDB lease, apply migrations in ordinal order, and record each checksum only after its idempotent, cancellation-aware operations complete. A 60-second lock lease renews every 15 seconds using MongoDB server time; loss or failure to renew cancels the run. Failed migrations remain unrecorded and may be retried after partial work is made safe by idempotent migration operations. Do not point this command at a development or hosted database without explicit authorization.

```powershell
docker compose config
docker compose up -d
docker compose ps
```

Wait for the `mongodb` service to show `healthy`. To inspect its startup and replica-set initialization:

```powershell
docker compose logs mongodb
docker compose exec mongodb mongosh --quiet --file /usr/local/bin/replica-set-healthcheck.js
```

The API runs on the Windows host. Its local connection string uses the published loopback port and `directConnection=true` to avoid following the replica set’s Docker-internal `mongodb:27017` address:

```text
mongodb://127.0.0.1:27018/?replicaSet=rs0&directConnection=true
```

The approved development database name is `makemymarriage_dev`. The API requires a connection string before startup. Its project already contains a `UserSecretsId`; do not run `dotnet user-secrets init` again. Set the local value with:

```powershell
dotnet user-secrets set "MongoDB:ConnectionString" "mongodb://127.0.0.1:27018/?replicaSet=rs0&directConnection=true" --project backend/src/MakeMyMarriage.Api/MakeMyMarriage.Api.csproj
```

The local container has authentication disabled and synthetic development data only. Any process on this computer can access the database through the loopback port. Do not use this configuration for production or shared environments. Do not store real credentials in `appsettings.json`, Angular configuration, source files, or shared command history.

To stop MongoDB while preserving its named-volume data, use `docker compose stop` or `docker compose down`. **`docker compose down -v` deletes the persistent database volume and its data.**

For a port conflict, inspect the listener with `Get-NetTCPConnection -State Listen -LocalPort 27018` and check published ports with `docker ps`; do not stop another project’s container to make room. If a client reports replica-set discovery errors, confirm the local URI includes `directConnection=true`. Atlas uses a credentialed `mongodb+srv://` URI and must not use `directConnection=true`; configure Atlas separately through secured environment or User Secrets values. This Compose setup does not configure Atlas.

### Backend validation

Run the default tests from the repository root; they do not require Docker or external services. Opt-in live MongoDB tests are reported as skipped unless explicitly enabled:

```powershell
dotnet restore backend/MakeMyMarriage.slnx
dotnet build backend/MakeMyMarriage.slnx --no-restore
dotnet test backend/MakeMyMarriage.slnx --no-build
```

After starting the local replica set, live tests can be enabled with dedicated test-only environment variables. They reject non-local endpoints and use a unique `makemymarriage_live_test_` database per test; they never read the API’s normal connection string or target the application database.

```powershell
$env:MMM_LIVE_MONGODB_ENABLED = "true"
$env:MMM_LIVE_MONGODB_CONNECTION_STRING = "mongodb://127.0.0.1:27018/?replicaSet=rs0&directConnection=true"
dotnet test backend/MakeMyMarriage.slnx --no-build --filter "FullyQualifiedName~LiveMongoDbIntegrationTests"
Remove-Item Env:MMM_LIVE_MONGODB_ENABLED, Env:MMM_LIVE_MONGODB_CONNECTION_STRING
```

Docker-based local testing and MongoDB Atlas are separate environments. Live tests restrict connections to the local loopback endpoint and use uniquely named disposable databases. Angular and Playwright commands remain pending until their projects are scaffolded.

## 9. Deployment strategy

Deployment is planned and is not currently operational. The target test architecture is an Angular SPA on Vercel Hobby, an ASP.NET Core API on Render Free, and MongoDB Atlas M0. GitHub Actions is planned for gated build and test workflows and controlled platform deployments. Provider configuration and deployment workflows have not been set up.

## 10. Current project status

Repository preparation, all seven backend projects, local MongoDB setup, and the backend API technical foundation are complete. No business API endpoints, authentication, business persistence schema or migrations are implemented. MongoDB Atlas setup, frontend scaffolding, CI and deployment remain pending.
