# TaskTracker

A personal task list: register, log in, and manage your own tasks. It has
two ASP.NET Core Web APIs written in raw ADO.NET, PostgreSQL, an Angular 22
frontend served by an ASP.NET MVC host, and an nginx gateway. The whole
thing was built test-first.

> As a busy professional, I want to create an account, log in, and keep a personal list of tasks that I can add, view, edit, complete and delete, so that I always know what I need to do next and nobody else can see or change my tasks.

## Demo accounts

| Email | Password | Seeded with |
|---|---|---|
| **`demo@tasktracker.dev`** | **`Demo1234!`** | 7 tasks across every status, including one overdue and two with no due date |
| **`other@tasktracker.dev`** | **`Other1234!`** | 3 tasks, to show that users can't see each other's tasks |

Seeding runs on startup in Development. It is idempotent: an account that
already exists is left alone.

## Quick start (Docker)

You need Docker with Compose v2. Nothing else.

```bash
cp .env.example .env      # then replace every "change-me" value (see below)
docker compose up -d --build
```

| URL | What |
|---|---|
| `http://localhost:3737` | The app (`web`) |
| `http://localhost:3700` | Backend gateway (`gateway`) |
| `http://localhost:3700/swagger/tasks` | Tasks API Swagger UI |
| `http://localhost:3700/swagger/auth` | Auth API Swagger UI |

On a server, set `PUBLIC_HOST` in `.env` to the server's address. It is the
only place the host appears: CORS, the frontend's runtime config and the
CSP are all built from it.

Only ports **3737** and **3700** are published. `tasks-api`, `auth-api`
and `db` are reachable only on the internal Docker network.

### `.env`

`.env` is git-ignored. [`.env.example`](.env.example) is committed and
documents every key.

| Key | Purpose |
|---|---|
| `PUBLIC_HOST` | Host the browser uses (`localhost` by default) |
| `TZ` | Server time zone. "A due date in the past" means earlier than today here (D7) |
| `ASPNETCORE_ENVIRONMENT` | `Development`: turns on seeding and Swagger |
| `POSTGRES_PASSWORD` | Superuser password. Used only by the db container's init script |
| `MIGRATOR_DB_PASSWORD` | `tasktracker_migrator`: owns the schema and runs migrations |
| `APP_DB_PASSWORD` | `tasktracker_app`: DML only, used by every request |
| `JWT_SIGNING_KEY` | HS256 key, at least 32 bytes (`openssl rand -hex 32`) |

The database roles are created the first time the volume is initialised.
If you change these passwords later, run `docker compose down -v` (which
deletes the data) so the roles are recreated.

## Running locally without Docker

**Prerequisites:**

- .NET SDK 10.0.404 or later 10.0.x (pinned in `global.json`)
- Node.js 24 LTS (Angular 22 needs ≥ 22.22.3)
- PostgreSQL

The simplest way to get Postgres is the compose `db` service, published on
the loopback interface only:

```bash
docker compose -f docker-compose.yml -f compose.db-port.yml up -d db   # 127.0.0.1:55432
```

If you'd rather use your own Postgres, create the database and run
[`db/init/01-roles.sh`](db/init/01-roles.sh) once with `POSTGRES_USER`,
`POSTGRES_DB`, `MIGRATOR_DB_PASSWORD` and `APP_DB_PASSWORD` set.

Then, from the repository root:

```bash
dotnet restore && dotnet build          # 0 warnings: TreatWarningsAsErrors is on

set -a; . ./.env; set +a                # reuse the secrets from .env
export ConnectionStrings__TaskTracker="Host=localhost;Port=55432;Database=tasktracker;Username=tasktracker_app;Password=$APP_DB_PASSWORD"
export ConnectionStrings__TaskTrackerMigrations="Host=localhost;Port=55432;Database=tasktracker;Username=tasktracker_migrator;Password=$MIGRATOR_DB_PASSWORD"
export Jwt__SigningKey="$JWT_SIGNING_KEY"

dotnet run --project src/TaskTracker.Api --launch-profile http        # http://localhost:5101
dotnet run --project src/TaskTracker.Auth.Api --launch-profile http   # http://localhost:5102 (second terminal, same exports)

cd client && npm ci && npx ng serve                                   # http://localhost:4200
```

`ng serve` proxies `/api/tasks` to 5101 and `/api/auth` to 5102
([`client/proxy.conf.json`](client/proxy.conf.json)). The browser then
sees a single origin, so CORS doesn't come into it. Either API applies
pending migrations on startup.

## Tests

| Command | What runs |
|---|---|
| `dotnet test` | 190 tests: domain rules, application services (NSubstitute), repositories and migrations against real PostgreSQL (Testcontainers, so Docker must be running), controllers, both APIs in-process (`WebApplicationFactory`), a register→CRUD→delete end-to-end test, and the web host |
| `dotnet test --coverage --coverage-output-format cobertura` | Same, with coverage. Reports go to `TestResults/` |
| `cd client && npx ng test --watch=false` | 88 Angular specs (Vitest) |
| `cd client && npx ng test --watch=false --coverage` | Same, with coverage |
| `cd e2e && npm ci && npx playwright install chromium && npx playwright test` | Headless browser journey against the running stack, desktop and mobile. Fails on any console warning or error |

The e2e suite targets `http://$PUBLIC_HOST:3737` (read from `.env`), or
`BASE_URL` if set. It deletes the tasks it created when it finishes.

**Coverage at the end of the build:**

- Backend: 726 of 727 lines (99.9%) across Domain, Application,
  Infrastructure, both APIs and Web.
- Client: 97.9% of lines.
- Every assembly is at 100% except Infrastructure, which has one
  uncovered line.

## Architecture

```mermaid
flowchart LR
    subgraph Outer["Outer ring: frameworks and I/O"]
        Api["TaskTracker.Api<br/>(tasks controllers)"]
        Auth["TaskTracker.Auth.Api<br/>(auth controllers)"]
        Infra["TaskTracker.Infrastructure<br/>ADO.NET repositories, migrations,<br/>PBKDF2, JWT, shared hosting"]
        Web["TaskTracker.Web<br/>MVC host for Angular"]
    end
    App["TaskTracker.Application<br/>services, ports, DTOs, Result"]
    Domain["TaskTracker.Domain<br/>TaskItem, User, rules"]

    Api --> Infra
    Auth --> Infra
    Api --> App
    Auth --> App
    Infra --> App
    App --> Domain
```

**The dependency rule:** every arrow points inward.

- **Domain** references nothing.
- **Application** references only Domain. It defines the ports
  (`ITaskRepository`, `IUserRepository`, `IPasswordHasher`,
  `ITokenService`) and the use cases (`TaskService`, `AuthService`).
- **Infrastructure** implements those ports with Npgsql, the BCL's PBKDF2
  and `JsonWebTokenHandler`.
- **The APIs** are thin controllers. Each one maps a `Result` to an HTTP
  response.
- **Web** knows nothing about tasks. It serves the Angular build,
  `/config.json` and the security headers.

Two architecture tests, one each in `TaskTracker.Domain.Tests` and
`TaskTracker.Application.Tests`, fail the build if Domain or Application
ever reference anything outward.

```text
Browser ──► web :3737     Angular build + /config.json {apiBaseUrl}
   │
   └──────► gateway :3700 (nginx)
              ├─ /api/tasks, /swagger/tasks ──► tasks-api ─┐
              └─ /api/auth,  /swagger/auth  ──► auth-api  ─┴─► db (PostgreSQL, named volume)
```

- **Two APIs, one database.** Each API runs the migration runner at
  startup under a Postgres advisory lock, so start order doesn't matter
  and they can't race (D12).
- **Schema changes** are hand-written SQL files in
  [`db/migrations`](db/migrations), applied once each and recorded in
  `schema_migrations`.
- **Two database roles** (D13). `tasktracker_migrator` owns the schema.
  `tasktracker_app` can only read and write rows. A SQL-injection bug
  therefore couldn't drop or alter tables, and a test proves it.
- **The Angular client** reads the API base URL at runtime from
  `/config.json`, so one image works on any host.

### Repository layout

```text
src/        Domain · Application · Infrastructure · Api · Auth.Api · Web
tests/      one test project per src project, plus TestSupport (Testcontainers fixture, settings)
client/     Angular 22 app (zoneless, signals, Signal Forms, Vitest)
e2e/        Playwright journey against the running stack
db/         migrations/ (applied by the app) and init/ (role creation script)
gateway/    nginx config template (routing, rate limit) and Dockerfile
```

## API

All responses are JSON. Errors are RFC 9457 ProblemDetails
(`application/problem+json`), and validation failures list errors per
field (`errors.title`, `errors.dueDate`, …).

| Method | Path | Auth | Success | Errors |
|---|---|---|---|---|
| POST | `/api/auth/register` | – | 201 `{id, email, createdAt}`, `Location: /api/auth/me` | 400 invalid email/password, 409 email taken, 429 rate-limited |
| POST | `/api/auth/login` | – | 200 `{token, expiresAt}` | 401 wrong email or password (same answer for both), 429 |
| GET | `/api/auth/me` | Bearer | 200 `{id, email, createdAt}` | 401 |
| GET | `/api/auth/public` | – | 200 | – |
| GET | `/api/tasks` | Bearer | 200 `[task]`, soonest due first, undated last | 401 |
| GET | `/api/tasks/{id}` | Bearer | 200 `task` | 401, 404 (missing, not yours, or not a GUID) |
| POST | `/api/tasks` | Bearer | 201 `task` + `Location` | 400, 401 |
| PUT | `/api/tasks/{id}` | Bearer | 200 `task` | 400, 401, 404 |
| DELETE | `/api/tasks/{id}` | Bearer | 204 | 401, 404 |
| GET | `/health` | – | 200 (each API, internal) | – |

**Task body:**

```json
{
  "title": "string, required, ≤ 100 chars after trimming",
  "description": "string or null, ≤ 500",
  "status": "Todo | InProgress | Done",
  "dueDate": "yyyy-MM-dd or null"
}
```

- On create, `status` defaults to `Todo`. On update it is required.
- A due date may not be in the past on create. On update, a past date is
  rejected only if it changed, so an overdue task stays editable (D8).
- Another user's task returns 404, not 403, so the response doesn't reveal
  that the task exists (D9).

## Security notes

- **Passwords:** PBKDF2-HMAC-SHA256 with 600,000 iterations, a random
  salt and a fixed-time comparison. Logging in with an unknown email
  costs the same as a wrong password, so response time doesn't reveal
  which emails are registered.
- **JWT:** HS256, with issuer, audience, lifetime and signing key all
  validated (30 s clock skew). Both APIs share one validation method.
- **CORS** allows only `http://${PUBLIC_HOST}:3737` and
  `http://localhost:4200`, taken from configuration. **CORS restricts what
  browsers may do. It does not stop curl, scripts or other servers.** The
  authorised endpoints are protected by the JWT, not by CORS.
- **SQL** is hand-written and always parameterised. A repository test
  sends a SQL-injection string and checks it is treated as data.
- **The gateway rate-limits** login and register: 10 requests per minute
  per IP, burst 10, then 429.
- **The web host sends** a strict CSP (`script-src 'self'`; `connect-src`
  limited to the API origin), `nosniff`, `no-referrer` and `DENY` framing.
- **No secrets in git.** Every secret comes from `.env`, and compose
  refuses to start if one is missing.
- **Known trade-offs:**
  - The token lives in `localStorage` so a reload keeps you signed in.
    Injected script could read it; the CSP is the mitigation (D14).
  - The demo is served over plain HTTP because the host has no domain or
    TLS certificate. In production, TLS would terminate at the gateway.

## Design decisions and trade-offs

The full list, including the defaults chosen during the build, is in
[`DECISIONS.md`](DECISIONS.md). The main ones:

**Why raw ADO.NET instead of EF Core, Dapper or a mediator?**

- The prompt forbids all three.
- The result is easy to defend: every query is visible SQL in one
  repository class, with explicit parameters and explicit mapping.
- The cost is boilerplate (readers and parameter binding), which is small
  with two tables.
- Repository tests run against a real PostgreSQL (Testcontainers), so the
  SQL itself is tested. Mocks would test nothing here.
- Plain application services injected through the constructor do what a
  mediator would, with one less layer to explain.

**How TDD was applied:**

- Every behaviour started as a failing test committed on its own, with a
  `test(...)` subject and a body saying what fails and why. The
  implementation followed as `feat(...)` or `fix(...)`, then
  `refactor(...)` where useful.
- Each red commit includes the smallest compiling stub (a member that
  throws `NotImplementedException`), so every commit builds and each red
  test fails on missing behaviour, not on a compile error (D29).
- The history has 32 `test` commits and 19 `feat` commits. For example,
  `820d207` → `870984a` covers the task field rules, and `7c57a5d` →
  `dccad62` covers the task service.
- Review findings were fixed the same way: a red commit, then the fix.

**Other choices:**

- **Validation:** hand-written rules plus a small `Result<T>` instead of
  FluentValidation (D17).
- **Swagger:** controllers with OpenAPI, Swagger UI in Development only
  (D18).
- **Status filter:** client-side, because per-user lists are small (D11).
- **Styling:** custom CSS with no component library, so there are no
  third-party console warnings (D22).
- **Client data:** the list changes only after the server confirms.

**Process and tooling:**

- **Skills:** three reviewed third-party agent skills guided the work.
  See [`.claude/skills/README.md`](.claude/skills/README.md) and
  [`GENAI_NOTES.md`](GENAI_NOTES.md).
- **GenAI:** the whole build was done with an AI coding agent driven by
  [`AGENT_PROMPT.md`](AGENT_PROMPT.md). The agent's own mistakes are
  logged in [`GENAI_NOTES.md`](GENAI_NOTES.md).

## Known limitations and future improvements

- **Day rollover:** if the tasks page stays open past midnight, the
  overdue and "today" markers update only on the next reload or
  navigation.
- **Sessions:** no refresh tokens. The session ends after 60 minutes and
  the app sends you to the login page.
- **Not built:**
  - pagination or server-side filtering (fine for personal lists);
  - TLS;
  - CI (deliberately left out for now, D21);
  - account deletion and password reset.
- **Testing:** Infrastructure has one uncovered line, and the
  Testcontainers-based role tests start their own container per test.
- **Possible next steps:**
  - httpOnly cookie sessions instead of `localStorage`;
  - an `IHostedService` health signal for migrations;
  - shared test-host base classes, to reduce duplication between the two
    API test projects.
