# GenAI notes

> Skeleton maintained by the AI agent during the build. Sections marked
> `TODO (author)` are for the human author.

## Prompt

The full prompt is [AGENT_PROMPT.md](AGENT_PROMPT.md). It has these parts:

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

## Skills

<!-- filled in at the end -->

## Build log (agent mistakes and fixes, chronological)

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

