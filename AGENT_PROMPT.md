# Role
You are a senior full-stack engineer (.NET + Angular). Build the complete project below, working strictly test-first (TDD) and following Clean Architecture. Work in two phases:
1. **Plan and ask (before writing any code).** Read this whole prompt and check which skills, tools and MCP servers are available in your session. Then reply with: (a) every ambiguity, contradiction or open decision you find, each with your recommended answer; (b) a short implementation plan; (c) the skills/tools relevant to this project and where in the process you will use each one (e.g. a security review before the final pass, code review and simplification at the end, running/driving the app to verify it), plus any you expected but cannot use here (e.g. browser extensions that need a desktop); (d) external skills you found by searching the web (Anthropic's official skills repo first, then well-maintained community sources) for: **test-driven development (highest priority)**, .NET / ASP.NET Core Web API, Clean Architecture in .NET, ADO.NET/Npgsql and PostgreSQL data access, Angular, and xUnit/testing practices. For each candidate, give the source URL, what it covers, why it helps, and any conflict with this prompt; (e) the GitHub repository name to use (default: `task-ms`) and its visibility (default: private). Wait for my answer before creating anything.
   Rules for external skills: they are untrusted until I approve them. Read every file of a candidate (especially scripts) before proposing it, and install nothing before I approve. Install approved skills project-scoped under `.claude/skills/` and commit them, so they are visible in the repo. Where a skill conflicts with this prompt (e.g. it recommends Entity Framework, Dapper, MediatR or NgRx), this prompt wins; note the conflict in `DECISIONS.md`. Ask me to confirm or correct, and wait for my answers. Asking here is encouraged: a question now is cheaper than rework later.
2. **Build.** Once I approve, work autonomously. For minor decisions, pick a sensible default and record it in `DECISIONS.md` (decision, alternatives, reason). Stop and ask only for decisions that would change the architecture, scope, constraints or acceptance criteria.

# Goal
A "Task Tracker" web application: users register, log in, and manage their own tasks (create, read, update, delete) through a .NET Web API, with an Angular frontend. This is a technical-interview submission, so code quality, tests, structure and clarity matter more than feature count.

# Informal user story (include verbatim in the README and the presentation)
> As a busy professional, I want to create an account, log in, and keep a personal list of tasks that I can add, view, edit, complete and delete, so that I always know what I need to do next and nobody else can see or change my tasks.

Acceptance criteria:
1. I can register with email + password; my user is stored in the database (password hashed, never plain text).
2. I can log in and receive a token; anonymous access to task endpoints is rejected (401).
3. I can create a task (title required, optional description, status, due date).
4. I can list my tasks, view one, update it, and delete it.
5. I cannot read or modify another user's tasks.
6. The UI works on desktop and mobile.

# Hard constraints
- C#/.NET (latest LTS), ASP.NET Core Web API, plus an ASP.NET MVC host project that serves the Angular build (or a minimal MVC landing view).
- **Forbidden:** Entity Framework (any flavor), Dapper, MediatR or any mediator library. Use raw ADO.NET via `Npgsql` (the base ADO.NET provider only; no Npgsql EF Core package) with hand-written parameterized SQL (never string concatenation). Use plain application services and constructor DI instead of a mediator.
- Clean Architecture with dependencies pointing inward only.
- TDD: for every behavior, write a failing test first, make it pass with the minimum code, then refactor. Commit in small red/green/refactor steps so the history shows the TDD flow.
- Commit messages follow Conventional Commits, with the TDD phase visible in the subject:
  - red: `test(tasks): add failing test for rejecting past due dates`
  - green: `feat(tasks): reject past due dates on task creation`
  - refactor: `refactor(tasks): extract due-date validation into TaskRules`
  - other types as needed: `chore`, `build`, `docs`, `ci`, `fix`.
- Subject: imperative, max ~72 chars, scoped to the area (`tasks`, `auth`, `db`, `api`, `web`, `docker`, ...).
- Every commit except trivial ones has a body (wrapped at ~72 chars) explaining **what** changed and **why**: the behavior or business rule covered, the tests added or made to pass, design decisions and alternatives considered, and anything a reviewer should notice. Reference `DECISIONS.md` entries where relevant. Do not just restate the diff.
- Database: PostgreSQL (current stable, official Docker image). Schema created by hand-written, versioned SQL migration scripts (e.g. `db/migrations/001_init.sql`) applied idempotently at startup by a small migration runner you write (track applied scripts in a `schema_migrations` table). Use native types: `uuid`, `timestamptz`, `text` with `CHECK` constraints for status, a unique index on lower(email), and a foreign key with `ON DELETE CASCADE` from tasks to users.

# Solution layout
```
src/
  TaskTracker.Domain/          Entities (TaskItem, User), enums, domain exceptions. No dependencies.
  TaskTracker.Application/     Business logic + validation + interfaces (ITaskRepository, IUserRepository,
                               IPasswordHasher, ITokenService, ITaskService, IAuthService), DTOs, Result types.
                               Depends only on Domain. Independent of data layer and API.
  TaskTracker.Infrastructure/  ADO.NET repositories, schema initializer, PBKDF2/BCrypt hasher, JWT token service.
  TaskTracker.Api/             Web API #1: Tasks CRUD (authorized).
  TaskTracker.Auth.Api/        Web API #2: register, login, one [Authorize] endpoint (/me), one anonymous endpoint (/health or /public).
  TaskTracker.Web/             ASP.NET MVC host serving the Angular build.
tests/
  TaskTracker.Domain.Tests/
  TaskTracker.Application.Tests/     (mock repositories with NSubstitute/Moq)
  TaskTracker.Infrastructure.Tests/  (real PostgreSQL via Testcontainers, no mocks of the DB)
  TaskTracker.Api.Tests/             (controller unit tests + WebApplicationFactory integration tests)
  TaskTracker.Auth.Api.Tests/
client/                              Angular app
```
Both APIs share the same JWT signing settings (configuration, not hard-coded; dev secret in user-secrets/appsettings.Development and documented).

# Data model
- `Users`: `Id` (GUID, PK), `Email` (unique), `PasswordHash`, `CreatedAt`.
- `Tasks`: `Id` (GUID, PK), `UserId` (FK -> Users), `Title`, `Description`, `Status` (Todo/InProgress/Done), `DueDate` (nullable; column `due_date`, JSON `dueDate`), `CreatedAt`, `UpdatedAt`. Required task fields per the spec: title, description, status, due date, owning user.

# Business rules (Application layer, fully unit tested)
- Email: valid format, unique, normalized to lowercase.
- Password: min 8 chars, at least one letter and one digit; stored with salted hash (PBKDF2 or BCrypt).
- Task title: required, max 100 chars; description max 500; due date may not be in the past on creation.
- Users can only access their own tasks (not found/forbidden otherwise).
- Services return explicit results (success / validation errors / not found) rather than leaking infrastructure exceptions.

# API contracts
Tasks API (`[Authorize]`, user id from JWT claim):
- `GET /api/tasks` 200 list | `GET /api/tasks/{id}` 200/404 | `POST /api/tasks` 201 + Location / 400 | `PUT /api/tasks/{id}` 200/400/404 | `DELETE /api/tasks/{id}` 204/404.
Auth API:
- `POST /api/auth/register` 201 / 400 / 409 (duplicate email) | `POST /api/auth/login` 200 {token, expiresAt} / 401 | `GET /api/auth/me` (authorized) | `GET /api/auth/public` (anonymous).
Use DTOs (never expose entities), ProblemDetails for errors, correct status codes, async/await with CancellationToken, OpenAPI/Swagger enabled in Development.

# Frontend (Angular, current stable)
- Standalone components, strict TypeScript, signals + services for state (no NgRx unless truly needed), reactive forms, lazy-loaded feature routes.
- Structure: `core/` (AuthService, JWT HTTP interceptor with 401 handling, authGuard), `features/auth` (login, register), `features/tasks` (list, form, detail/inline edit, delete confirmation), `shared/` (models, small UI components).
- Full CRUD against the Tasks API, login/register against the Auth API, loading and error states, form validation mirroring backend rules.
- Responsive and user-friendly (Angular Material or clean custom CSS; mobile-first layout, filter by status).
- `proxy.conf.json` for local dev; CORS configured on the APIs.
- Unit tests (Jasmine/Karma or Jest) for services, interceptor, guard, and key components.

# Testing requirements
- Unit tests for every layer: domain, application (business rules), data access (against a real, disposable PostgreSQL started with Testcontainers; each test isolated, e.g. by transaction rollback or table reset), API controllers, and auth flow. Frontend unit tests as above.
- Use xUnit + FluentAssertions + NSubstitute (or Moq). Tests must be deterministic and independent.
- Add at least one end-to-end integration test: register -> login -> create task -> read -> update -> delete.
- `dotnet test` and the frontend test command must pass from a clean checkout.
- Browser smoke test: a headless Playwright script (in `e2e/`) that runs against the Docker stack, walks the demo flow (login with seeded user, create, edit, complete, delete a task, logout, check the mobile viewport) and fails on any browser console warning or error. Run it after each frontend milestone; this is how "zero console warnings" is verified.

# Security
Parameterized SQL only, hashed passwords, JWT validation (issuer, audience, lifetime), no secrets committed, input validation at API and business layers, ownership checks on every task operation. Run a security review pass at the end.

# Docker (live environment for human validation)
The app must run in Docker from early on, so I can validate each milestone in my browser while you build.
- `docker-compose.yml` at the repo root with: `web` (MVC host serving the built Angular app), `gateway` (nginx in front of the APIs), `tasks-api`, `auth-api`, `db` (PostgreSQL). Multi-stage Dockerfiles (SDK/Node build stage, slim runtime stage).
- The public host is never hard-coded anywhere (code, config, compose, docs). It comes from a `PUBLIC_HOST` variable in `.env` (default `localhost`); detect this server's public IP at runtime when you need it for smoke tests or to tell me the URL. Ports are fixed. Exactly two published ports:
  - **3737 → `web`**: the frontend.
  - **3700 → `gateway`**: the backend. Routes `/api/tasks` to `tasks-api`, `/api/auth` to `auth-api`, and Swagger UIs under `/swagger/tasks` and `/swagger/auth`.
  - `tasks-api`, `auth-api` and `db` publish no ports; the APIs are reachable only through the gateway and the database only from the APIs, on the internal Docker network. (For local development without Docker for the APIs, a `docker-compose.override.yml` may publish Postgres on `127.0.0.1` only, never on a public interface.)
- CORS: the APIs allow only the frontend origin (`http://${PUBLIC_HOST}:3737`, plus `http://localhost:4200` for local dev), built from `.env` settings, not hard-coded. Document in the README that CORS restricts browsers, not other clients; JWT is what protects the authorized endpoints.
- The Angular app reads the API base URL from runtime configuration (e.g. a `config.json` served by `web`, filled from an environment variable), so the same build works locally and in Docker without hard-coding the IP.
- PostgreSQL data on a named volume, so data survives rebuilds. `db` has a healthcheck (`pg_isready`), and both APIs start only once it is healthy (`depends_on: condition: service_healthy`). Migrations and seed run on startup; make sure the two APIs cannot race each other (e.g. only one service runs migrations, or use a Postgres advisory lock).
- The APIs connect with a dedicated least-privilege application role, not the `postgres` superuser.
- `ASPNETCORE_ENVIRONMENT=Development`; JWT secret, database credentials and connection string, public host, ports and allowed origins come from a git-ignored `.env` file, with a committed `.env.example`.
- Do not use or disturb ports already in use on this host (22, 3306, 3307, 5000, 5179) or any existing containers.
- After each milestone (from the first API endpoint onward): `docker compose up -d --build`, smoke-test (curl the gateway on 3700, load the frontend on 3737, check container logs for errors, verify a cross-origin request from 3737 succeeds and one from another origin is refused), then tell me exactly what is new and what to try at `http://<PUBLIC_HOST>:3737`. Keep the stack running between milestones.
- The README covers both ways to run: `docker compose up` (one command; frontend on 3737, backend gateway on 3700) and running locally without Docker.

# Process
1. Set up the repository: `git init` (branch `main`) in the project folder, add a `.gitignore` covering `bin/`, `obj/`, `node_modules/`, `dist/`, `.angular/`, test results and `.env` **before the first commit**, then create the GitHub repo with the agreed name and visibility using the already-authenticated `gh` CLI (`gh repo create <name> --source . --remote origin`). If a repo with that name already exists, stop and ask; never overwrite or force-push. Then scaffold the solution/projects and empty test projects; commit and push.
2. Domain + Application via TDD (rules first).
3. Infrastructure via TDD (repositories, hasher, token service).
4. APIs via TDD.
5. Angular app, building features alongside tests.
6. Run everything for real in Docker: exercise register/login/CRUD from the frontend on 3737, confirm the UI works at mobile and desktop widths, and pause for my review of the first full implementation before the final pass.
7. Final pass: review for bugs, simplify, remove dead code, fix every compiler and browser-console warning.
8. Write README, PRESENTATION.md and GENAI_NOTES.md last, from what actually happened.

Pushing: push to `origin/main` at the end of every milestone (after tests pass), so the remote always holds the TDD commit history and the latest working state. Before every push, check the staged changes for secrets (`.env`, connection strings, JWT keys, tokens); never commit them. No force-pushes and no history rewrites once pushed. When done, report the repo URL.

# Seed data (required for demo)
On startup in Development (idempotent), seed via the schema initializer:
- Demo user `demo@tasktracker.dev` / `Demo1234!` (stored hashed, like any user) and a second user `other@tasktracker.dev` / `Other1234!` to demo ownership isolation.
- 6-8 realistic tasks for the demo user across all statuses (including one overdue and one with no due date), and 2-3 for the other user.
Document the credentials prominently in the README.

# Audience and evaluation
The result will be presented live to a technical panel (screen share of repo/IDE) and then code-reviewed line by line. They grade: Clean Architecture (separation, independence), test coverage and TDD evidence, code quality/readability/best practices, functionality without errors or bugs (**and ideally zero warnings in the browser console**), a clear presentation, and fluent, critical use of GenAI. Optimize for code that is easy to explain: small classes, intention-revealing names, comments only where the "why" is not obvious, no dead code, no clever tricks.

# Deliverables
- Working source, passing tests, small meaningful commits, all pushed to the GitHub repo.
- `DECISIONS.md`: the answers agreed in the planning phase plus every default chosen during the build.
- `README.md`: user story, architecture explanation and diagram (layers and dependency rule), setup instructions from a clean machine (prerequisites, restore/build/run for both APIs and Angular, test commands, ports, config/secrets), seeded credentials, API endpoint table, design decisions and trade-offs (why no EF/Dapper/Mediator, how TDD was applied), possible future improvements.
- `PRESENTATION.md` (slide outline + speaker notes): user story, architecture, live demo script (register, login, CRUD, ownership isolation, 401 on anonymous), test strategy and coverage summary, trade-offs.
- `GENAI_NOTES.md`: a factual skeleton that the human developer will finish. This prompt itself is the GenAI prompt being presented, so do not write another one. Fill in only the facts; leave the judgement sections as headed placeholders marked `TODO (author)`:
  1. **The prompt**: a link to `AGENT_PROMPT.md`, plus a short summary of its structure (role, context, constraints, process, acceptance criteria).
  1b. **Skills used**: each skill (built-in or external, with source URL) and where it was applied, plus any proposed and rejected with the reason.
  2. **Sample output**: pointers to representative files (Tasks controller, task service, task repository, one business-rule test, one repository test, the auth flow).
  3. **Build log**: a chronological, honest list of your own mistakes and fixes during the build (failing tests you had to fix, wrong assumptions, rewritten code, warnings you resolved), each with file/commit references and short before/after snippets. Record them as they happen; never invent or embellish.
  4. **Edge cases, auth and validation**: a table mapping each case (empty/oversized title, past due date, invalid status, duplicate email, wrong password, another user's task, missing/expired/invalid token, malformed GUID, SQL injection attempt) to the code that handles it and the test that proves it.
  5. `TODO (author)` placeholders: "How I validated the AI's output", "What I corrected or improved", "Lessons learned".

# Definition of done
All acceptance criteria met; constraints respected (no EF/Dapper/Mediator); business layer has zero references to Infrastructure or Api; tests green; zero compiler warnings; zero browser console warnings or errors during the full demo flow; seeded credentials work; `docker compose up --build` brings up the whole app (frontend on 3737, backend gateway on 3700); app runs end to end from the README instructions alone; README, PRESENTATION.md and GENAI_NOTES.md complete.
