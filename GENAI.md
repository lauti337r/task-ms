# GenAI notes

> Sections 1–4 are facts recorded by the AI agent during the build.
> Sections 5 and 6 are written by the human author.

## 1. The prompt

The full prompt is [AGENT_PROMPT.md](AGENT_PROMPT.md). It has these parts
(role, context, constraints, process and acceptance criteria):

1. Role
2. Phase 1: plan and questions
3. External skills
4. Goal, user story and acceptance criteria
5. Hard constraints
6. Solution layout
7. Data model, business rules and API contract
8. Frontend
9. Testing, security and Docker
10. Process
11. Seed data, deliverables and definition of done

## 1b. Skills used

Third-party skills were proposed in the planning phase. Each was read in
full before the author approved it, and they are pinned in
[`.claude/skills/README.md`](.claude/skills/README.md).

| Skill | Source | Where it was applied |
|---|---|---|
| `test-driven-development` | https://github.com/obra/superpowers/tree/main/skills/test-driven-development | Every behaviour: red commit (failing test plus stub), green commit, refactor. Also review fixes (`4e234d7` → `1baa3e4`, `4b876e1` → `00dc909`). |
| `angular-developer` | https://github.com/angular/skills/tree/main/angular-developer | The Angular 22 client: zoneless, signals and `linkedSignal`, Signal Forms, functional guards and interceptor, suffix-less file names, `ng build` after each change. |
| `frontend-design` | https://github.com/anthropics/skills/tree/main/skills/frontend-design | The visual plan (cool palette, IBM Plex Sans, date gutter as the one bold element, "Next up" hero), and screenshot critique at desktop and mobile sizes (composer panel, `29fef9c`). |

Built-in Claude Code skills used:

- `/code-review` at high effort. It found 10 issues; the fixes start at
  `4e234d7`.
- `/simplify`, with four parallel reviewers. Its fixes are `4b876e1` to
  `adc265a`.
- `/security-review` couldn't run because the repo has no `origin/HEAD`.
  A manual review was done instead (see entry 15).

**Proposed and rejected, with the reason:**

- .NET skills that assume EF Core, Dapper or MediatR (codewithmukesh,
  Jeffallan, Milan Jovanović, mindrally): the prompt forbids all three.
- mattpocock `tdd`: it drops refactoring from the loop and asks for
  confirmation before each test.
- addyosmani TDD: redundant with superpowers.
- aaronontheweb `testcontainers`: its examples use Dapper and EF. Its
  fixture idea was used without installing it.
- anthropics `webapp-testing`: it uses Python Playwright, and the prompt
  uses Node.

## 2. Sample output

| What | File |
|---|---|
| Tasks controller | [`src/TaskTracker.Api/Controllers/TasksController.cs`](src/TaskTracker.Api/Controllers/TasksController.cs) |
| Task service | [`src/TaskTracker.Application/Tasks/TaskService.cs`](src/TaskTracker.Application/Tasks/TaskService.cs) |
| Task repository (raw ADO.NET) | [`src/TaskTracker.Infrastructure/Persistence/TaskRepository.cs`](src/TaskTracker.Infrastructure/Persistence/TaskRepository.cs) |
| Business-rule test | [`tests/TaskTracker.Domain.Tests/TaskRulesTests.cs`](tests/TaskTracker.Domain.Tests/TaskRulesTests.cs) |
| Repository test (real PostgreSQL) | [`tests/TaskTracker.Infrastructure.Tests/Persistence/TaskRepositoryTests.cs`](tests/TaskTracker.Infrastructure.Tests/Persistence/TaskRepositoryTests.cs) |
| Auth flow (server) | [`AuthService.cs`](src/TaskTracker.Application/Auth/AuthService.cs) → [`Pbkdf2PasswordHasher.cs`](src/TaskTracker.Infrastructure/Security/Pbkdf2PasswordHasher.cs) / [`JwtTokenService.cs`](src/TaskTracker.Infrastructure/Security/JwtTokenService.cs) → [`AuthController.cs`](src/TaskTracker.Auth.Api/Controllers/AuthController.cs) |
| Auth flow (client) | [`auth-store.ts`](client/src/app/core/auth-store.ts), [`auth-interceptor.ts`](client/src/app/core/auth-interceptor.ts), [`auth-guard.ts`](client/src/app/core/auth-guard.ts) |

## 3. Build log (agent mistakes and fixes, chronological)

Each entry records something the agent got wrong, how it was noticed, and
the fix, with the commit reference. Nothing here is invented.

1. **Wrong test runner for .NET 10 + xUnit v3** (`6fba6b6` → `be65524`).
   I scaffolded the test projects with `Microsoft.NET.Test.Sdk`,
   `xunit.runner.visualstudio` and `coverlet.collector`, which is the
   classic VSTest setup. The first `dotnet test` failed:
   `Testing with VSTest target is no longer supported by
   Microsoft.Testing.Platform on .NET 10 SDK`. Fix: opt into MTP in
   `global.json` and swap coverlet for
   `Microsoft.Testing.Extensions.CodeCoverage` (D28).
   ```diff
   - <PackageReference Include="Microsoft.NET.Test.Sdk" />
   - <PackageReference Include="xunit.runner.visualstudio" />
   - <PackageReference Include="coverlet.collector" />
   + <PackageReference Include="Microsoft.Testing.Extensions.CodeCoverage" />
   + // global.json
   + "test": { "runner": "Microsoft.Testing.Platform" }
   ```
2. **`TestSupport` treated as a test project** (fixed before the first
   scaffold commit). The `IsTestProject` condition in
   `tests/Directory.Build.props` was evaluated before the csproj set it,
   so the helper library was built as an exe (`CS5001`). Fixed by
   conditioning on `$(MSBuildProjectName)`.
3. **`[Produces("application/json")]` overrode ProblemDetails**
   (`63ff786` → `a3a00f1`). The integration test
   `CreateTask_WithoutTitle_Returns400ProblemWithTitleError` caught that
   400 responses went out as `application/json` instead of
   `application/problem+json`. I removed the attribute.
4. **Test client couldn't read string enums** (`2f40d62` → `a3a00f1`).
   The integration tests deserialised `TaskResponse` with default JSON
   options, which expect numeric enums. I added
   `TestSupport/TestJson.Options`, the web defaults plus
   `JsonStringEnumConverter`, mirroring the API.
5. **Kerberos probe errors in the containers** (fixed in the `fix(db)`
   commit after `cb7b318`). The first `docker compose up` logged
   `Error: libgssapi_krb5.so.2: cannot open shared object file` from
   both APIs. Npgsql tries GSS encryption by default. I added a failing
   DI test, then set `GssEncryptionMode = Disable` on both connection
   strings.
6. **My first DataProtection fix did nothing.** I added
   `UseEphemeralDataProtectionProvider()` to silence the "keys not
   persisted" warnings, and the unit test passed. Checking the
   container logs showed both warnings were still there: the
   DataProtection hosted service still initialises the file key ring.
   A follow-up commit adds a category log filter at `Error` and says
   why in a comment. Lesson: verify log fixes in the real container,
   not only in tests.
7. **Angular CLI refused Node 22.22.0.** Angular 22 needs Node
   ≥ 22.22.3. I installed Node 24 LTS locally after a SHA-256 check
   and used `node:24-alpine` in Docker (D31).
8. **Login sent an untrimmed email.** The spec expected the trimmed
   email in the request body, but my first implementation only trimmed
   the stored copy. The spec caught it and the implementation changed.
9. **The select helper fired only `change`.** Signal Forms listens for
   `input` on `<select>`, so the "creates a trimmed task" spec saw
   status `Todo`. The test helper now fires `input` then `change`,
   like a browser.
10. **A static `config.json` would have shadowed the runtime one.** I
    first put the dev `config.json` in `public/`, which ships in the
    production build, so the web host's static files would have served
    `{"apiBaseUrl": ""}` before `ConfigController`. I moved it to a
    development-only asset (`src/dev/`).
11. **Ambiguous Playwright locator.** `getByRole('button', { name: title })`
    also matched the Edit and Delete buttons, whose accessible names
    include the title. Fixed with `exact: true`. The failed runs left
    two demo tasks, which I deleted through the API.
12. **The code review found four real bugs in my frontend and API code.**
    I fixed each with a red commit and then a fix (`4e234d7` → `1baa3e4`,
    `b720f1b` → `d7e63df`).
    - **Another user's tasks stayed on screen.** `TaskStore` is an
      app-wide singleton, so after a logout and a login as another user,
      the first user's tasks stayed visible until the new load finished.
      `load()` now clears the list first.
    - **The checkbox stayed ticked when saving failed.**
    - **An undefined status caused a 500.** `"status": "InProgress, Done"`
      binds to `(TaskItemStatus)3` and then hits the database CHECK.
      `TaskRules.CheckStatus` now uses `Enum.IsDefined`.
    - **Some server errors produced no message at all.** Errors for
      fields the form doesn't show (for example `$.dueDate`) were
      dropped. `otherErrors()` now shows them.

    It also flagged smaller issues:
    - Login timing revealed which emails exist.
    - Raising PBKDF2's iteration count would have locked everyone out.
    - The header kept showing the email of an expired session.
    - The register form used an ASCII-only letter check.
    - The list order drifted from the server's after create or edit.
13. **My login-timing fix created a new timing leak.** The first fix put
    a lazily built dummy hash in `AuthService`. The simplify review
    pointed out that `AuthService` is scoped, so every unknown-email
    login ran `Hash()` and then `Verify()`: twice the work of a wrong
    password. The leak was still there, just reversed. Fixed by moving
    the dummy work into the singleton hasher (`4b876e1` → `00dc909`):
    ```diff
    - private readonly Lazy<string> _dummyHash = new(() => hasher.Hash(Guid.NewGuid().ToString()));
    - var passwordOk = hasher.Verify(request.Password, user?.PasswordHash ?? _dummyHash.Value);
    + var passwordOk = hasher.Verify(request.Password, user?.PasswordHash); // null → dummy work in the hasher
    ```
14. **A "simplification" broke checkbox feedback.** Following a review
    suggestion, I made the checkbox server-driven by calling
    `preventDefault()` on click (`6734e9c`). The unit specs still passed.
    The Playwright run failed: `Clicking the checkbox did not change its
    state`. The box no longer responded until the server answered. I
    reverted to "tick at once, untick on failure" (`d6d53cb`). The failed
    runs left three "Playwright …" tasks in the demo account; I deleted
    them, and the suite now cleans up in `afterAll` (`5c4ff23`).
15. **The `/security-review` skill couldn't run.** It diffs against
    `origin/HEAD`, which isn't set here. I did the review by hand:
    - grepped for SQL built with interpolation or concatenation (none
      outside the constant column lists);
    - checked for committed secrets and hard-coded hosts;
    - checked the published ports;
    - stopped the db container to check that a 500 doesn't leak a stack
      trace (it doesn't).

    The one real gap was that nothing slowed down password guessing. That
    became the nginx rate limit (`fb39825`).
16. **The rate limit broke back-to-back e2e runs.** A burst of 5 was
    smaller than one e2e run (6 logins) plus my own curl checks, so the
    next run got 429 on login. The burst is now 10 (`d6d53cb`).
17. **Parallel Docker builds raced on the NuGet cache.** The new BuildKit
    cache mounts failed with `Could not find file
    '/root/.nuget/packages/…'` because compose builds both APIs at once.
    Fixed with `sharing=locked` (`adc265a`).
18. **My index test expected text that Postgres doesn't print.** The test
    for migration 002 looked for `due_date NULLS LAST` in `pg_indexes`.
    Postgres omits it because it is the default for ascending B-tree
    columns, so I corrected the test's expectation (`7fe971b`).
19. **The architecture tests failed only under `--coverage`.**
    Instrumentation adds a `netstandard` reference to the Domain and
    Application assemblies. Both allowlists now accept it (`3dddf4f`).
20. **`ng serve` proxied to the Docker gateway.** `proxy.conf.json` sent
    `/api` to `localhost:3700`, which doesn't exist when running without
    Docker. I found this by actually following the README's no-Docker
    steps. It now proxies to 5101 and 5102 (`5c4ff23`).
21. **I wrote wrong test counts in PRESENTATION.md.** My first draft
    guessed the per-layer counts (31/58/43). Running each test project
    gave 29/55/48, and I corrected them before committing. The README
    said 191 tests; the real number was 190.

### After the user test report

A tester used the live demo and reported ten bugs. The fixes are listed
in the README ("Changes after user testing"). These are the agent's own
mistakes and near misses while making them:

22. **A spec passed for the wrong reason.** The test that "the edit form
    keeps what you typed when a newer copy arrives" passed before any
    fix. I didn't trust an unexpected pass and printed the form's model:
    it had been reset to the new copy, and only the input element still
    showed the old text. The spec now checks the body that gets sent and
    failed as it should (`2abb3e2` red, `738f136` green).
23. **The version check would have conflicted on every second save.**
    .NET timestamps carry 100 ns ticks and PostgreSQL stores
    microseconds, so the `updatedAt` in a response never equalled the
    stored one. A unit test written with the B2 red caught it before any
    code shipped; timestamps are now rounded to microseconds, and an API
    test sends each response's `updatedAt` back to prove the round trip
    (`647b463`).
24. **The B2 fix alone left a gap.** After a 409 the edit form still held
    the old status, so saving again would undo the other tab's change. I
    moved the status selector forward in the plan: forms no longer edit
    status, and an edit sends the task's current one.
25. **I wrote an untested branch during a green step.** Clearing the
    draft after a non-401 failure went in with the B1 wiring, without a
    test. I took it out, committed green without it, then added it back
    through its own red/green (`f05d6a9` → `74702a0`).
26. **My rate-limit response was never readable in a browser.** Entry 15
    added the 429 and I checked it only with curl. Extending the e2e
    suite showed the login form saying "Could not reach the server": the
    429 is answered by nginx itself and had no CORS header. nginx now adds
    it for the allowed origins (`b4e2b7e`). Lesson: check a
    browser-facing change in a browser.
27. **The rate limit broke the e2e suite again.** The new scenarios added
    logins. One API login per worker is now shared by the scenarios that
    don't test the login form, and form logins run on desktop only: 5
    logins per run. Two runs inside a minute can still hit the limit, so
    the README says to wait a minute.

## 4. Edge cases, auth and validation

| Case | Handled in | Proven by |
|---|---|---|
| Empty or whitespace title | `TaskRules.CheckTitle`; `[Required]` on the request; the form checks the trimmed value (B6) | `TaskRulesTests.CheckTitle_WhenMissing_ReturnsError`, `TasksApiTests.CreateTask_WithoutTitle_Returns400ProblemWithTitleError`, `task-form.spec.ts` ("treats a title of only spaces as missing") |
| Oversized title or description | `TaskRules.CheckTitle`/`CheckDescription` (100/500 after trimming); `[MaxLength]`; the form shows a counter and never truncates (B8) | `TaskRulesTests.CheckTitle_OverMaxLength_ReturnsError`, `CheckDescription_OverMaxLength_ReturnsError`, `TasksApiTests.CreateTask_WithOversizedTitle_Returns400` |
| Due date in the past | `TaskRules.CheckDueDate`, with today from `TimeProvider` in the server's zone; on update only if the date changed | `TaskServiceTests.UpdateAsync_ChangingDueDateToThePast_ReturnsInvalid`, `CreateAsync_DueToday_UsesServerTimeZoneNotUtc`, `UpdateAsync_KeepingAnOverdueDueDate_IsAllowed`, `TasksApiTests.CreateTask_WithPastDueDate_Returns400` |
| Invalid status | `JsonStringEnumConverter(allowIntegerValues: false)`; `TaskRules.CheckStatus`; DB `CHECK` | `TasksApiTests.CreateTask_WithUnknownStatus_Returns400` ("Bogus", 1, "InProgress, Done"), `TaskRulesTests.CheckStatus_AllowsOnlyTheThreeStatuses`, `SchemaMigratorTests.Schema_RejectsUnknownStatus` |
| Duplicate email (any case) | Unique index on `lower(email)`; `UserRepository.AddAsync` uses `ON CONFLICT DO NOTHING` → 409 | `AuthApiTests.Register_SameEmailDifferentCase_Returns409`, `AuthServiceTests.RegisterAsync_WhenEmailAlreadyTaken_ReturnsConflict` |
| Wrong password or unknown email | `AuthService.LoginAsync` gives the same 401 and does the same PBKDF2 work for both | `AuthApiTests.Login_WithWrongPassword_Returns401Problem`, `AuthServiceTests.LoginAsync_WithUnknownEmail_ReturnsUnauthorized`, `LoginAsync_WithUnknownEmail_StillRunsAPasswordCheck`, `Pbkdf2PasswordHasherTests.Verify_WithoutAStoredHash_ReturnsFalse` |
| Another user's task | Every repository query has `WHERE … AND user_id = @user_id` → 404 | `TasksApiTests.AnotherUser_CannotSeeChangeOrDeleteMyTask`, `TaskRepositoryTests.GetAsync_ForAnotherUsersTask_ReturnsNull`, `UpdateAsync_ForAnotherUsersTask_ReturnsFalseAndChangesNothing`, `DeleteAsync_ForAnotherUsersTask_ReturnsFalseAndKeepsIt` |
| Missing token | `[Authorize]` on `TasksController` and `/me` | `TasksApiTests.ListTasks_WithoutToken_Returns401`, `AuthApiTests.Me_WithoutToken_Returns401` |
| Invalid token (garbage, wrong key, issuer or audience) | `JwtOptions.CreateValidationParameters`, shared by both APIs, HS256 only | `TasksApiTests.ListTasks_WithGarbageToken_Returns401`, `JwtTokenServiceTests.Validation_RejectsTokenSignedWithAnotherKey`, `Validation_RejectsTokenFromAnotherIssuer`, `Validation_RejectsTokenForAnotherAudience` |
| Expired token | `ValidateLifetime` with 30 s skew; the client's interceptor logs out on 401 | `JwtTokenServiceTests.Validation_RejectsExpiredToken`, `auth-interceptor.spec.ts`, `auth-guard.spec.ts` (clears the expired session) |
| Malformed GUID | `{id:guid}` route constraint → 404 | `TasksApiTests.TaskEndpoints_WithMalformedId_Return404` (GET, PUT, DELETE) |
| SQL injection attempt | Parameterised SQL only; the app DB role can't run DDL | `UserRepositoryTests.GetByEmailAsync_WithSqlInjectionAttempt_TreatsItAsData`, `DatabaseRolesTests` (app role denied CREATE, DROP, ALTER, TRUNCATE) |
| Brute-force login | nginx `limit_req` on login and register → 429 ProblemDetails, with CORS for the allowed origins | Checked manually: curl (401 ×11, then 429 with `Access-Control-Allow-Origin` for the app origin and none for another) and a browser login while limited ("Too many attempts…"); not covered by an automated test |
| Weak password (`"        1a"`) | `UserRules.CheckPassword` counts only non-space characters (B10); the sign-up form mirrors it | `UserRulesTests.CheckPassword_WhenPolicyNotMet_ReturnsError`, `register.spec.ts` |
| Stale update from a second tab | Optional `updatedAt` on PUT → 409; `UPDATE … AND updated_at = @expected_updated_at` | `TaskServiceTests.UpdateAsync_WithStaleUpdatedAt_ReturnsConflictAndSavesNothing`, `UpdateAsync_WhenChangedBetweenReadAndWrite_ReturnsConflict`, `TaskRepositoryTests.UpdateAsync_WhenTaskChangedSinceItWasRead_ReturnsFalseAndKeepsTheOtherChange`, `TasksApiTests.UpdateTask_FromAStaleCopy_Returns409AndKeepsTheOtherChange`, e2e "two tabs" |
| Task deleted in another tab | 404 on save drops it from the list with a page notice; DELETE 404 counts as done (B5) | `task-store.spec.ts` |

## 5. How I validated the AI's output

Instead of writing everything from scratch by hand, I used an AI-assisted
workflow where I stayed in control of the architecture, reviews, and testing:

1. **Reviewing the plan:** Before running any code generation, I read through
   the whole prompt to make sure nothing from the requirements was missed and
   the plan made sense.
2. **Building and reviewing:** I ran the prompt with a developer agent to
   build out the app. As it committed changes, I reviewed the code to make
   sure things were clean and working as expected.
3. **User-perspective testing:** Once the app was up, I used a separate agent
   to test it from the point of view of a regular end-user. It caught a few
   bugs and edge cases, which I then had the developer agent fix.

## 6. What I corrected or improved

1. **Drafting the initial spec:** I started by passing the requirements
   document to an agent to generate a structured prompt/spec for the project.
2. **Adding technical guidelines:** I updated the prompt to pull in best
   practices and skills for the specific stack (.NET, Angular, SQL, and TDD)
   so the generated code wouldn't just be generic boilerplate.
3. **Adjusting the setup:** I stepped in to specify the exact SQL database
   engine to use, how the single repo should be structured, and the
   configuration needed for a live deployment.
