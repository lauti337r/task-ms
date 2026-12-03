# TaskTracker: presentation outline

About 20 minutes: 8 slides, then the live demo, then questions. Each slide
has speaker notes underneath. Commands assume the stack is running
(`docker compose up -d --build`) and `HOST` is the value of `PUBLIC_HOST`.

---

## 1. The user story

> As a busy professional, I want to create an account, log in, and keep a personal list of tasks that I can add, view, edit, complete and delete, so that I always know what I need to do next and nobody else can see or change my tasks.

- Register and log in, with passwords hashed.
- CRUD on my own tasks: title required; description, status and due date
  optional.
- Other users' tasks are invisible. Anonymous requests get 401.
- Works on desktop and mobile.

**Notes:**

- Read out the story. Point at the last clause, "what I need to do next":
  it drove the "Next up" hero, which shows the open task due soonest.
- The privacy clause drove the ownership design: every query is scoped by
  user id, and another user's task returns 404.

---

## 2. Architecture

- Clean Architecture in six projects. Domain and Application have no
  outward references, and two architecture tests enforce it.
- Two Web APIs (tasks, auth), one PostgreSQL database, an nginx gateway
  on 3700, and an MVC host serving Angular on 3737.
- Raw ADO.NET (Npgsql) with hand-written, parameterised SQL. No EF, no
  Dapper, no mediator.

**Notes:**

- Show the mermaid diagram in the README.
- Open `src/TaskTracker.Application/Tasks/TaskService.cs`. It uses only
  ports and domain rules, so it is plain C# that can be unit-tested.
- Open `TaskRepository.cs` next to it. The SQL is visible: owner scoping
  is `WHERE id = @id AND user_id = @user_id`, and the list is
  `ORDER BY due_date NULLS LAST`.
- Mention the shared hosting code in `Infrastructure/Hosting`
  (`ResultControllerBase` maps `Result` to ProblemDetails). That's why the
  controllers are about five lines per action.

---

## 3. Data and infrastructure

- Versioned SQL migrations (`db/migrations/001_init.sql`, `002_…`),
  recorded in `schema_migrations` and run under a Postgres advisory lock
  by whichever API starts first.
- Least privilege: the `tasktracker_migrator` role owns the schema, and
  `tasktracker_app` can only read and write rows.
- Configuration comes only from `.env`. Exactly two published ports.
  Runtime `/config.json`, so one image works on any host.

**Notes:**

- Show `docker compose ps`: only 3737 and 3700 are published.
- Run `DatabaseRolesTests`: the app role gets "permission denied" on
  CREATE, DROP, ALTER and TRUNCATE. If SQL injection ever slipped
  through, it still couldn't drop a table.
- Show the auth-api log line "Database migrations applied: 1
  002_tasks_list_index" and tasks-api "applied: 0". That is the advisory
  lock in action.

---

## 4. Live demo

Follow the script below. It's the core of the talk.

---

## 5. Test strategy

| Layer | How | Count |
|---|---|---|
| Domain | Pure unit tests of the field rules | 48 |
| Application | Services with NSubstitute fakes and `FakeTimeProvider` (time-zone edge cases, stale updates) | 33 |
| Infrastructure | Repositories, migrator, roles and seeder against **real PostgreSQL** (Testcontainers); hasher; JWT | 56 |
| APIs | Controller unit tests, plus in-process HTTP tests (`WebApplicationFactory`) against Testcontainers, plus an end-to-end test across both APIs | 50 |
| Web host | Config endpoint, security headers, caching | 13 |
| Angular | Vitest specs for stores, guards, interceptor and components | 143 |
| Browser | Playwright journeys (desktop and mobile; expired session and two tabs on desktop), fail on any console warning | 5 |

- Coverage: backend 99.9% of lines (738/739), client 98.9%.

**Notes:**

- The counts come from the last run. Re-run `dotnet test` live if there
  is time; it takes about a minute.
- **TDD evidence:** run `git log --oneline | grep -E "^.{8}(test|feat|fix)"`.
  Each `test(...)` commit is followed by its `feat(...)` or `fix(...)`.
  The red commit bodies say what fails. Each red commit carries a
  compiling stub, so every commit in the history builds.
- Point out that the code-review fixes followed the same red→green steps.
  Example: the "InProgress, Done" status that used to cause a 500.

---

## 6. Security

- PBKDF2-SHA256 with 600k iterations. Unknown email and wrong password
  get the same answer and cost the same time.
- JWT: issuer, audience, lifetime and key are validated. CORS is an
  allowlist from configuration. The gateway rate-limits login.
- Strict CSP on the web host. ProblemDetails responses never include
  stack traces.

**Notes:**

- Say it plainly: **CORS restricts browsers only. The JWT is what protects
  the API.** Demo it with curl and no token (401) next to curl with a
  token from a "forbidden" origin (200).
- Be upfront about the trade-offs: the token is in `localStorage`, and
  the demo runs on plain HTTP because the host has no domain or TLS.

---

## 7. Trade-offs and what I'd do next

- **Raw ADO.NET:** more boilerplate, but every query is visible and tested
  against a real database.
- **Client-side filter:** kept to the specified contract. Fine for
  personal lists.
- **Optimistic concurrency:** a PUT carries the `updatedAt` it last saw;
  a stale one gets 409 instead of silently undoing another tab.
- **Next steps:** httpOnly cookie sessions, refresh tokens, TLS at the
  gateway, CI, pagination, password reset.

**Notes:**

- Mention the known limitations listed in the README: the overdue marker
  doesn't roll over at midnight without a reload, and "today" is judged in
  one server time zone. Be honest about them.
- Mention the user test: a tester reported ten bugs against the live
  demo, and each fix started as a failing test (README, "Changes after
  user testing").

---

## 8. How GenAI was used

- One structured prompt ([`AGENT_PROMPT.md`](AGENT_PROMPT.md)) drove an
  AI coding agent through planning, TDD, Docker and review.
- Three third-party skills were reviewed line by line before use; others
  were rejected with reasons.
- [`GENAI_NOTES.md`](GENAI_NOTES.md) has an honest build log of the
  agent's own mistakes and how each was caught.

**Notes:**

- *TODO (author):* your own view of where the AI helped, where you had to
  correct it, and how you validated its output.
- **Good examples to tell:**
  - The first fix for login timing made it worse (a per-request dummy
    hash). A second review caught it.
  - A UI refactor broke checkbox feedback, and the Playwright run caught
    it.

---

# Live demo script

Open two windows: a browser at `http://HOST:3737` and a terminal.

1. **Anonymous gets 401.** In the terminal:
   ```bash
   curl -i http://HOST:3700/api/tasks
   ```
   → `401`. Then:
   ```bash
   curl http://HOST:3700/api/auth/public
   ```
   → `200`. Only the endpoints marked anonymous are open.

2. **Register.** In the browser, click "Create an account" and register
   `panel@example.com` with password `Panel1234!`.
   - First try `short`: the form shows the same password rules the API
     enforces.
   - Then try registering `demo@tasktracker.dev`: the API answers 409 and
     the form shows "Email is already registered."
   - After a successful registration you land on an empty list ("No tasks
     yet").

3. **CRUD.**
   - **Create:** New task → "Prepare demo", today's date → Add task. It
     appears in the list and in the "Next up" hero ("Due today").
   - **Validation:** try a date in the past. You get "Pick today or a later
     date." (the server rule is enforced as well).
   - **Read:** click the title to expand the description.
   - **Update:** Edit → change the title → Save changes.
   - **Complete:** pick Done in the task's status selector. The title is
     struck through. Pick In progress to show it goes straight back.
     Filter by Done to show the counts; the URL becomes `?status=Done`.
   - **Delete:** Delete → "Delete this task?" → Delete.

4. **Log out, then log in as the demo user** (`demo@tasktracker.dev` /
   `Demo1234!`).
   - Seven seeded tasks.
   - "Renew passport" is overdue: red gutter, "Overdue" label, and it is
     the "Next up" hero.
   - Undated tasks are listed last.

5. **Ownership isolation.** In the terminal:
   ```bash
   DEMO=$(curl -s -X POST http://HOST:3700/api/auth/login -H 'Content-Type: application/json' \
     -d '{"email":"demo@tasktracker.dev","password":"Demo1234!"}' | jq -r .token)
   ID=$(curl -s http://HOST:3700/api/tasks -H "Authorization: Bearer $DEMO" | jq -r '.[0].id')
   OTHER=$(curl -s -X POST http://HOST:3700/api/auth/login -H 'Content-Type: application/json' \
     -d '{"email":"other@tasktracker.dev","password":"Other1234!"}' | jq -r .token)
   curl -i http://HOST:3700/api/tasks/$ID -H "Authorization: Bearer $OTHER"                      # 404
   curl -i -X DELETE http://HOST:3700/api/tasks/$ID -H "Authorization: Bearer $OTHER"            # 404
   ```
   - It returns 404, not 403, so it doesn't even confirm the task exists.
   - Log in as `other@` in the browser: three different tasks.

6. **Two tabs (optional).** Open the list in a second tab. Mark a task
   Done in the first, then rename it in the second without reloading:
   "This task was changed somewhere else." appears with the latest copy,
   and saving again keeps Done.

7. **Mobile.** Open browser dev tools and switch to a phone size. The
   date gutter, actions and forms reflow, and nothing scrolls sideways.

8. **Swagger (optional).** Open `http://HOST:3700/swagger/tasks`, click
   Authorize, paste `$DEMO`, and try GET `/api/tasks`.

9. **Clean console.** Keep the browser console open during the whole
   demo: no warnings or errors. The wrong-password 401 and the two-tab 409
   lines are expected 4xx (D23).
