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
