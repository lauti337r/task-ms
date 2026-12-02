# Decisions

This file records the decisions made while building TaskTracker. Each entry
gives the decision and the reason for it.

- **D1–D25** were proposed in phase 1 and approved by the author, with the
  overrides noted.
- **D26 onward** are minor decisions taken during the build.

Commit bodies cite the entries they rely on, for example "See DECISIONS.md D7".

## Approved in phase 1

| # | Decision | Why |
|---|---|---|
| D1 | **.NET 10** (LTS), latest patch: SDK 10.0.404 / runtime 10.0.15 (released 2026-11-10). `global.json` pins the SDK with `rollForward: latestFeature`. NuGet packages stay on the 10.x line even though 11.x exists. Docker uses the floating `10.0` tags. | .NET 11 is STS. The author asked for the latest 10.x. |
| D2 | **AwesomeAssertions** instead of FluentAssertions. | FluentAssertions v8+ needs a commercial licence. AwesomeAssertions is its Apache-2.0 fork with the same API. |
| D3 | **NSubstitute** and **xUnit v3**. | Clean syntax, and no SponsorLink history. |
| D4 | **Vitest** for Angular unit tests. | Angular 22's CLI default. Karma is deprecated. |
| D5 | **Signal Forms** (`@angular/forms/signals`) instead of reactive forms. | Author's override. Stable in Angular 22, and what the official Angular skill recommends. |
| D6 | Title is required. Description and due date are optional (nullable columns). Status defaults to `Todo`. | Resolves the contradiction between the data model's "Required" and AC3. |
| D7 | Due date is stored as `date` and handled as `DateOnly`. "Past" means earlier than today **in the server's time zone** (`TZ` in `.env`, default UTC), read through an injected `TimeProvider`. | Author's override. The browser may be in a different zone, so the client check is only a convenience and the server decides. |
| D8 | The no-past-due-date rule applies on creation. On update, a past date is rejected only if it changed. | Keeps overdue tasks editable, including the seeded overdue one. |
| D9 | Another user's task returns **404**, not 403. | Does not reveal that the task exists. |
| D10 | Status is the string `"Todo"`, `"InProgress"` or `"Done"` in both JSON and the database (`CHECK`). Unknown values return 400. | Readable payloads and a readable database. |
| D11 | The status filter runs client-side (signal plus `computed`). | Lists are per-user and small. Keeps the API to the specified contract. |
| D12 | The migration runner takes `pg_advisory_lock` and both APIs run it at startup. Seeding runs only in Development, under the same lock. | Start order doesn't matter and there's no race. |
| D13 | Two database roles, created by `db/init/01-roles.sh` on first volume creation. `tasktracker_migrator` owns the database and schema and is used only by the startup runner. `tasktracker_app` has DML only and is used for every request. | Least privilege. A SQL injection bug could not drop or alter tables. |
| D14 | JWT is HS256 with the key from `.env`. Issuer, audience, lifetime and signing key are validated. Lifetime is 60 minutes, there are no refresh tokens, and the client stores the token in `localStorage`. | Simple and explainable. The XSS trade-off is documented in the README. |
| D15 | Register returns 201 `{id, email, createdAt}` with `Location: /api/auth/me`. The UI then logs in automatically. | Login stays the only place that issues tokens. |
| D16 | Passwords are hashed with PBKDF2-HMAC-SHA256 from the BCL (`Rfc2898DeriveBytes.Pbkdf2`): 600,000 iterations, 16-byte salt, 32-byte hash, fixed-time comparison. No Identity package. | OWASP 2023+ guidance, with no extra dependency. |
| D17 | Validation is hand-written rules plus a small `Result<T>` type. No FluentValidation. | Easy to read and explain. Explicit outcomes. |
| D18 | Controllers, not minimal APIs. OpenAPI comes from `Microsoft.AspNetCore.OpenApi`, and Swagger UI from `Swashbuckle.AspNetCore.SwaggerUI` (10.x) at `/swagger/tasks` and `/swagger/auth`, Development only. | The prompt asks for controller unit tests. |
| D19 | The web host serves `/config.json` from env (`ApiBaseUrl`). Angular calls `http://${PUBLIC_HOST}:3700` cross-origin. | Runtime configuration, one image for every host. |
| D20 | `TaskTracker.Web.Tests` was added. The end-to-end integration test lives in `TaskTracker.Api.Tests` and boots both APIs against one Testcontainers database. | Covers the web host too. |
| D21 | No CI workflow for now. | Author's override. |
| D22 | Custom CSS, mobile-first, no component library. | No dependency, and full control over warnings. |
| D23 | Browser console errors caused by expected 4xx responses (for example a wrong password) are acceptable. The Playwright script ignores exactly those and fails on everything else. | Author's override. |
| D24 | `AGENT_PROMPT.md` is in the repo. Commits are authored as the repo owner with Claude `Co-Authored-By` trailers. | Transparent use of GenAI. |
| D25 | `.env.example` defaults `PUBLIC_HOST` to `localhost`. The live `.env` uses the host's address. | The public host is never hard-coded. |
| D26 | The repository is **public**. | Author's choice. Makes the secret checks before each push mandatory. |

## Skills

Installed under `.claude/skills/`, with sources in `.claude/skills/README.md`.

- **test-driven-development** (obra/superpowers).
  - No conflicts.
  - Its pointer to `superpowers:writing-skills` is ignored because that skill isn't installed.
- **angular-developer** (angular/skills).
  - It assumes Vitest and Signal Forms, both of which now match D4 and D5.
  - It links to six reference files that are missing upstream. Harmless.
  - Its suffix-less file names (`auth.ts`, not `auth.service.ts`) are adopted.
- **frontend-design** (anthropics/skills). No conflicts.
- **Rejected:**
  - .NET skills that assume EF Core, Dapper or MediatR (codewithmukesh, Jeffallan, Milan Jovanović, mindrally). Forbidden by the prompt.
  - mattpocock `tdd`. It drops refactoring from the loop and asks for confirmation before each test.
  - addyosmani TDD. Redundant with superpowers.
  - aaronontheweb `testcontainers`. Its examples use Dapper and EF. Its fixture pattern was used without installing it.
  - anthropics `webapp-testing`. Python Playwright; the prompt uses Node Playwright.

## Build-time decisions

| # | Decision | Why |
|---|---|---|
| D27 | The repo-local git `user.email` is the owner's GitHub noreply address, not their personal one. | The repo is public and commit metadata can't be rewritten after a push. This keeps a personal address out of public history while commits still link to the GitHub account. |
| D28 | Tests run on **Microsoft Testing Platform**, with `"test": {"runner": ...}` in `global.json`. Coverage comes from `Microsoft.Testing.Extensions.CodeCoverage`, not coverlet. | With the .NET 10 SDK, `dotnet test` no longer runs xUnit v3 through the VSTest bridge. |
| D29 | Each **red** commit adds the failing tests plus the smallest compiling stub, a member that throws `NotImplementedException`. | Every commit in history builds, and each red test fails for the right reason (missing behaviour) rather than on a compile error. |
| D30 | The web plumbing shared by both APIs lives in `TaskTracker.Infrastructure/Hosting`: Result→ProblemDetails mapping, the claim helper, JWT, CORS, OpenAPI and Swagger setup. | It's the same code for both APIs, and Infrastructure is already the outer ring that references ASP.NET Core. |
| D31 | The client is built with **Node 24 LTS** (`node:24-alpine` in Docker). | Angular 22 requires Node ≥ 22.22.3, and the host had 22.22.0. Node 24.23 was installed locally under `~/.local` after a SHA-256 check, leaving the system Node alone. |
