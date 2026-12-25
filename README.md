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

Prerequisites for the backend foundation are Git and the .NET 10 SDK version selected by `global.json`. Frontend work will also require a Node.js version compatible with Angular 22, its selected package manager, and a supported browser. Docker and MongoDB are not configured; MongoDB replica-set access will be needed for later database integration tests.

### MongoDB configuration

The API reads `MongoDB:ConnectionString` and `MongoDB:DatabaseName`. The checked-in `appsettings.json` contains an empty connection string and the non-sensitive database name `make_my_marriage`. Configuration can be overridden with `MongoDB__ConnectionString` and `MongoDB__DatabaseName` environment variables. The API project already contains a `UserSecretsId`; do not run `dotnet user-secrets init` again. Store a local connection string outside Git:

```powershell
dotnet user-secrets set "MongoDB:ConnectionString" "<your-local-or-Atlas-connection-string>" --project backend/src/MakeMyMarriage.Api/MakeMyMarriage.Api.csproj
```

MongoDB configuration is required before the API can start. The checked-in empty connection string must be overridden through User Secrets or `MongoDB__ConnectionString`; the API fails startup when required configuration is missing or invalid. Do not put credentials in `appsettings.json`, Angular configuration, source files or shared command history. Validation parses configuration only and does not establish a live database connection. Live MongoDB connectivity has not been verified.

### Backend validation

Run these commands from the repository root:

```powershell
dotnet restore backend/MakeMyMarriage.slnx
dotnet build backend/MakeMyMarriage.slnx --no-restore
dotnet test backend/MakeMyMarriage.slnx --no-build
```

The current test suite includes MongoDB configuration and dependency-injection checks and does not require a MongoDB server. Docker-based local replica-set setup and MongoDB Atlas configuration remain pending. Angular and Playwright commands remain pending until their projects are scaffolded.

## 9. Deployment strategy

Deployment is planned and is not currently operational. The target test architecture is an Angular SPA on Vercel Hobby, an ASP.NET Core API on Render Free, and MongoDB Atlas M0. GitHub Actions is planned for gated build and test workflows and controlled platform deployments. Provider configuration and deployment workflows have not been set up.

## 10. Current project status

Repository preparation and all seven backend projects are complete. The backend now has its MongoDB configuration and dependency-injection foundation, with automated configuration tests. Application features, live MongoDB setup/connectivity, frontend scaffolding, CI and deployment remain pending.
