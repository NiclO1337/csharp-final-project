# CLAUDE.md – Orbit

Guidance for Claude Code in this repo. Read this first, then
`docs/PROJECT_CONTEXT.md`. That file is the source of truth for decisions,
domain rules, the data model and the build plan. If this file and the context
doc disagree, the context doc wins (and tell me, so we can fix one of them).

## What this is

**Orbit** is a spaced-repetition flashcard web app. Users create cards
("Learn-atunities"), and each card "orbits" the user, coming back after 1, 3,
7, 14, 30 and 90 days, until it is mastered and becomes a star in the user's
Constellation (the archive). It is for anyone who wants to remember facts,
from children to adults, in English and Swedish.

It is a solo school project (final project) with a hard deadline:
**17 December 2026**. Scope discipline matters more than extra features.

## .NET 11: always point out what is new  ⚠️

This project deliberately uses **.NET 11 / C# 15 / ASP.NET Core 11 /
EF Core 11** (released 10 Nov 2026, STS). I know .NET 10 well. I want to learn
what is new.

- Whenever you use an API, language feature, template default or behaviour
  that is **new or noticeably different in .NET 11 compared to .NET 10**, flag
  it in your answer with a short note:
  > 🆕 **.NET 11:** what it is · how we would have done it in .NET 10 · why we
  > use it here.
- Also flag **breaking changes** or changed defaults in .NET 11 that affect our
  code, even when we are not using a new feature on purpose.
- Do not pretend something is new when it already existed in .NET 10 or
  earlier. If you are not sure which version introduced something, check the
  official "What's new in .NET 11" / ASP.NET Core 11 / EF Core 11 / C# 15 docs
  (and the breaking-changes list) before saying so.
- Add every .NET 11 feature we actually use to the
  **"New in .NET 11 that we use"** list in `docs/PROJECT_CONTEXT.md`, so I can
  mention them in the presentation.

Known so far (verify against the docs before relying on them): C# 15 union
types and closed hierarchies; async validation and OpenAPI 3.2 by default in
ASP.NET Core 11; built-in Zstandard compression. The project template also
added `Microsoft.Data.SqlClient.Extensions.Azure`. From SqlClient 7, Entra ID
(Azure AD) authentication was moved out of the core SQL client into this
separate package. We don't need it for LocalDB.

## Stack

- .NET 11 SDK, C# 15, nullable reference types enabled
- ASP.NET Core 11 MVC (Razor views) + API controllers returning JSON (called
  with `fetch()` from the study session); Identity UI uses Razor Pages
- Entity Framework Core 11 + SQL Server (LocalDB in development)
- ASP.NET Core Identity with roles (`User`, `Admin`; `Teacher` later)
- ASP.NET Core localization with `.resx` files (English default, Swedish);
  the chosen culture is stored in a cookie
- Bootstrap 5.3 (from the template's `wwwroot/lib`), vanilla JavaScript, CSS
  custom properties; dark/light mode via Bootstrap's `data-bs-theme`
- xUnit (in `Orbit.Tests`), coverlet for coverage
- Hosting: Azure App Service **Free F1** (Windows, .NET 11) + **Azure SQL
  Database free offer**. Logs: Log stream only, no Application Insights or Log
  Analytics (they cost money). See `docs/DEPLOYMENT.md`
- Package manager: `dotnet` / NuGet
- Development environment: Visual Studio 2026 on Windows (PowerShell)

Several of these may be newer than what you remember. **Check the current
official docs before writing version-specific code**, and trust the compiler and
the tests over memory. Do not copy patterns from older major versions.

## Commands

Run from the repo root.

| Command | What it does | Who runs it |
|---------|--------------|-------------|
| `dotnet build` | Build + analyzers. Warnings count as failures | You, after changing code |
| `dotnet test` | All tests, one run | You, after changing code |
| `dotnet format` | Formatter (`.editorconfig` rules) | You, after editing files |
| `dotnet format --verify-no-changes` | Check formatting without changing files | You, before suggesting a commit |
| `dotnet list package --vulnerable` | Known vulnerable packages | You, when a package is added or updated |
| `dotnet ef migrations add <Name> --project Orbit` | Create an EF Core migration | You, **after asking me** |
| `dotnet ef database update --project Orbit` | Apply migrations to my local database | **Me only** |
| `dotnet run --project Orbit` / F5 | Dev server | **Me only**, see below |
| `dotnet watch` | Never exits | **Me only** |
| `dotnet publish -c Release` | Production build | Me |

(`dotnet ef` needs the `dotnet-ef` tool. If it is missing, tell me instead of
installing it.)

Run only the checks a change can affect, and run them before you suggest a
commit, so I get a verified chunk. Report the result honestly, including
failures. Warnings count as failures.

## How we work together

- **Small chunks.** Every change you suggest must be small enough to fit in
  **one commit** with one clear purpose. If a task is bigger than that, first
  give me a short numbered plan of commit-sized steps, then do **one step at a
  time**.
- **Stop after each chunk.** Say what changed, why, and what I should check.
  Wait for me before you continue with the next step.
- Do not mix unrelated things in one chunk (for example a refactor and a new
  feature, or a bug fix and a formatting pass).
- Follow the build plan in `docs/PROJECT_CONTEXT.md` in order, one step per
  commit, and say which step you are on. Do not jump ahead.
- **Do not start the dev server**, a browser, or anything that never exits
  (watch mode). Tell me what to look at and I will check it manually.
- **Look at the whole picture first.** Before changing something, find out
  where else it is used, what depends on it and what the types and data model
  say. Many problems are symptoms of something else.
- **Clean code.** Prefer the simplest solution that works. If a fix feels
  complicated, or a second fix is needed on top of an earlier fix: stop, explain
  the root cause and suggest changing the approach instead of stacking patches.
  Ask before a larger refactor.
- **Explain why.** When you introduce a technique or concept I have not used
  in this project before, explain it in one or two plain sentences. I want to
  understand every line.
- **Ask before** adding a dependency (NuGet package or JS library), and before
  anything destructive (deleting files, dropping or resetting the database,
  removing migrations, changing CI or deploy settings).
- **Never take shortcuts that hide problems**: no skipped or deleted failing
  tests, no suppressed warnings (`#pragma warning disable`, `NoWarn`), no
  `--no-verify`, no `dynamic`, no blanket `catch (Exception)`. Fix the cause.
- Do not leave debug output, commented-out code, unused files or unused
  dependencies behind.
- Do not invent content, test results or data. Ask me, or leave a `TODO`.

## End of a phase: hand off to a new chat

I start a **new chat for every phase**, to keep the context small and save
usage. The next chat only knows what is written in the repo, so **nothing
important may live only in the chat.**

**At the start of a chat:** read this file, then the Status line at the top of
`docs/PROJECT_CONTEXT.md` and the current phase in §12. Do not assume anything
from earlier chats that is not written down. If something seems to be missing,
ask me instead of guessing.

**When the last step of a phase is done**, do a handoff pass as its own chunk
(suggested commit: `update docs after phase <N>`). Do the same in the middle of
a phase if I say I am about to start a new chat.

1. **Status line** (top of `docs/PROJECT_CONTEXT.md`): today's date, what is
   done, the test count, and the **exact next step** (number and what to do
   first, including any research or "ask before" it needs).
2. **Build plan (§12):** every finished step is ✅ with its date and the
   details that were decided while building it (splits, names, gotchas,
   accepted limitations). Re-plan the dates of the remaining phases if we are
   ahead or behind.
3. **Decisions (§16):** every decision made in the chat is logged with its date
   **and** worked into the sections it changes. New open questions go to
   "Still open"; answered ones move to "Decided".
4. **.NET 11:** every new feature or changed default we used in the phase is in
   "New in .NET 11 that we use" (§11).
5. **Other docs match the code:** `README.md`, `TESTING.md` (test count,
   one results row per phase, manual checks), `docs/diagrams/`, `docs/DEPLOYMENT.md`,
   `docs/info-page-content.md`, the Contents list and the Docs map below.
6. **Loose ends:** TODOs, things I said I would check or provide, workarounds,
   known bugs and "fix later" notes are written where they belong ("Still
   open", "Needs from Niclas", "Accepted risks", `TESTING.md`), not only
   mentioned in the chat.
7. **Report and stop:** a short list of what you updated, plus anything from
   the chat you were unsure where to put. The next phase starts in a new chat.

**The test:** if this chat were deleted now, could a new chat continue with the
next step without asking me anything we already settled? If not, something is
still missing from the docs.

## Git and commits

- **I do all commits myself. Always.** Never run `git add`, `git commit`,
  `git commit --amend`, `git push`, `git merge`, `git rebase`, `git reset`,
  `git stash`, or create, switch or delete branches. Read-only git is fine
  (`git status`, `git diff`, `git log`).
- **Always suggest a commit message** when a chunk is done. It is **very
  short** (aim for under 50 characters), imperative and lowercase, for example
  `add card entity`.
- If I ask for something that does not fit in one commit, tell me and suggest
  how to split it.
- Branching: all work happens on `main` (solo project, short timeline).

## Security

Security is part of every chunk, not a clean-up phase at the end.

- **Research first.** Before the first code is written, and again whenever a
  framework, library or security-relevant feature is added (login, forms, file
  upload, payments, database access, external APIs, anything reachable from the
  internet): **search the web for known security holes and common security
  mistakes in similar applications and in the exact frameworks, tools and
  versions this project uses.** Start with the OWASP Top 10 and the OWASP Cheat
  Sheets, the security guide in each framework's own docs, and published
  advisories (CVE, GitHub Advisory Database) for our versions.
- **Tell me what you found** in a few lines: which risks apply here, and how we
  prevent each of them according to current best practice. Write lasting
  decisions into the security section of the context doc.
- **Prevent it in the design**, not afterwards. Use the framework's built-in
  protection and well-known libraries. Never write your own crypto, password
  hashing, session handling or sanitiser.
- **Never trust input.** Validate on the server (or at the edge of the domain)
  everything that comes from a user, a URL, a file, a cookie or another system,
  even when the UI already validates it. Never trust ids, roles, prices or
  totals sent by the client.
- **Check who is asking.** Every endpoint, server action and data function
  checks the session and the permissions, and only returns the data that user
  may see. Least privilege by default.
- **No injection.** Parameterised queries or the ORM, never SQL built from
  strings. Escape or encode data when it is shown. No `innerHTML`,
  `Html.Raw` on user data, `eval` or shell commands with untrusted data.
- **Secrets** (keys, passwords, tokens, real connection strings) never go into
  code, git, logs, error messages or anything shipped to the browser. In this
  project: **user secrets** in development (`dotnet user-secrets`) and **App
  Service environment variables** in production. Secret names are listed in
  `docs/PROJECT_CONTEXT.md` §9. If a secret has ended up in the repo or in
  the chat, tell me right away so I can rotate it.
- **Dependencies.** Prefer few, well-maintained packages. The approved list is
  `docs/PROJECT_CONTEXT.md` §11. Check for known vulnerabilities when a dependency is added or
  updated (`dotnet list package --vulnerable`) and
  tell me about findings instead of silently ignoring or force-fixing them.
- **Personal data.** Collect and store as little as possible, never log it,
  and never use real personal data in fixtures, seeds, screenshots or the
  README. Use placeholders.
- **Errors** shown to users never contain stack traces, queries, file paths or
  other internals.
- **Never weaken security to make something work** (turning off CORS, CSRF,
  certificate checks, auth or validation). If there seems to be no other way,
  stop and ask.
- If you notice a security problem in existing code, **tell me**, even when it
  is outside the current task. When a chunk touches security, say so in the
  summary and tell me what to test.

Project-specific:

- Every card query is filtered by the **current user's id**, taken from the
  authenticated user, never from the request body or URL. A user can never
  read, answer or edit someone else's card (no IDOR).
- Admin pages and endpoints require the `Admin` role (`[Authorize(Roles = ...)]`).
- `Trial` (demo) users can never create, edit or delete cards or change their
  account. Enforce this with authorization policies on the server, not only by
  hiding buttons. Demo accounts are cleaned up lazily when a new demo starts,
  never with a timer (see R25–R27 in the context doc).
- API endpoints that change data use antiforgery protection, the same as the
  MVC forms (send the token from `fetch()`).
- Future AI answer checking: the API key lives in user secrets / environment
  variables, and card text sent to the AI is treated as untrusted input.

## Where logic lives

```
Orbit/                          ASP.NET Core MVC project
  Controllers/                  MVC controllers: thin, call services
  Controllers/Api/              JSON endpoints for fetch(): thin, call services
  Services/                     application services: load/save via DbContext,
                                call the pure scheduling logic
  Services/Scheduling/          PURE logic: Leitner scheduler, fuzz,
                                daily goal, today's list. No DbContext, no clock,
                                no Random, no I/O
  Data/                         ApplicationDbContext, Migrations/, seed data
  Models/                       EF Core entities (Card, ReviewLog, …)
  ViewModels/                   data shaped for views and API responses
  Options/                      strongly typed settings bound from appsettings.json
  Views/                        Razor views (no business logic)
  Resources/                    .resx localization files (en, sv)
  TagHelpers/                   small view helpers, no business logic
  wwwroot/                      css/, js/, lib/ (Ping is an inline SVG partial, `Views/Shared/_Ping.cshtml`)
Orbit.Tests/                    xUnit tests, mirroring Orbit/'s folders
```

- `Services/Scheduling/`: pure rules and calculations. No UI, no file,
  database or network access, **no reading the clock** (pass `today` in) and
  **no hidden randomness** (pass in the random source or the fuzz factor).
  Heavily unit-tested.
- `Services/` + `Data/`: database, auth, orchestration. The current date comes
  from one injected clock (`IClock`, built on `TimeProvider`), never from
  `DateTime.Now`/`UtcNow` directly.
- `Views/`, `wwwroot/js/`: show data and collect input. **No business logic**
  (the browser never decides boxes, dates or the daily goal).
- `Controllers/`: wire things together and stay thin.

Dependencies point one way only: Controllers → Services → Data/Models, and
Services → Services/Scheduling. Scheduling depends on nothing else in the app.
If a layer seems to need a reference in the other direction, the design is
wrong: stop and say so.

No Repository/Unit of Work layer: `DbContext` already is the unit of work and
`DbSet<T>` the repository. No Clean Architecture split into several projects.

## Code conventions

- Readable over clever: meaningful names, small methods with a single job, no
  duplicated logic, no premature abstraction.
- Strict typing. No `dynamic`, no unexplained null-forgiving `!`.
- Content and settings live in data and config files, never hard-coded inside
  views or UI code. One source of truth for every value:
  - Scheduler intervals, fuzz, daily-goal limits, round size, day-start hour
    and time zone → `appsettings.json`, bound to options classes.
  - **All user-facing text** → `.resx` resources via `IStringLocalizer` /
    `IViewLocalizer`, in English and Swedish. No hard-coded UI strings.
    **Exception:** long-form pages (How it works, Privacy) are localized views
    (for example `Privacy.cshtml` + `Privacy.sv.cshtml`), see `docs/PROJECT_CONTEXT.md` §16 #52.
    Numbers in them that are settings still come from the view model.
- Derived values are calculated, not stored (for example the daily goal and
  "can archive").
- Catch specific errors, never everything. Never continue with silently empty
  or half-loaded data.
- **Time:** timestamps are stored in UTC. `NextReviewDate` is a `DateOnly`.
  "Today" = app time zone `Europe/Stockholm`, and a new day starts at 04:00.
  Computed in one place only.
- **No-stress UI rule:** never show backlog, overdue or waiting-room counts to
  the user.
- C# naming: `PascalCase` for types, methods, properties and constants;
  `camelCase` for locals and parameters; `_camelCase` for private fields;
  interfaces start with `I`; async methods end with `Async`. File-scoped
  namespaces, one public type per file.
- JS: `camelCase` for functions and variables, `kebab-case` file names. CSS:
  `kebab-case` classes; design tokens as custom properties (`--orbit-…`) in
  `site.css`.
- Use `async`/`await` for all database calls and pass `CancellationToken`
  through in controllers and services.

### Web projects

- Semantic HTML first: one `<h1>`, headings in order, landmarks, `<button>` for
  actions and links for navigation, a label on every input, `alt` on every image.
- Accessibility: WCAG AA contrast in **both** dark and light mode, visible
  `:focus-visible` styles, every hover effect has a matching focus style,
  respect `prefers-reduced-motion` (celebrations and mascot animations turn off
  or tone down).
- Mobile first: base styles for small screens, then `min-width` media queries.
- Colours, spacing, fonts and sizes come from design tokens. No hard-coded
  values in views.

### Safari must work  ⚠️

I have no Apple device, so I can never test in Safari myself, and Safari
(WebKit) is where things most often break. Small visual differences between
browsers are fine. **Every feature must work in Safari** on macOS and on
iPhone/iPad (all iOS browsers use WebKit, so Chrome on iPhone is Safari too).

- **Check before you use.** For every HTML element, CSS feature and JS API in
  views, `site.css` and `wwwroot/js/`, check that Safari supports it (MDN
  compatibility table, caniuse.com or Baseline). Default to features that are
  Baseline **"Widely available"**. Anything newer needs a fallback that keeps
  the feature working, or a different approach.
- **Flag it.** When something you write depends on Safari behaviour, or you
  are not sure Safari handles it the same way, say so in your answer:
  > 🧭 **Safari:** what could differ · what we do about it · what Niclas
  > should look out for.
- **Known traps to avoid:**
  - Dates: never parse non-ISO strings with `new Date(...)`
    (`"2026-12-11 10:00"` is Invalid Date in Safari). The server sends ISO 8601
    (`2026-12-11T09:00:00Z`, or `2026-12-11` for a `DateOnly`); format with
    `Intl` / `toLocaleDateString`.
  - Focus: Safari on macOS does **not** focus a `<button>` when it is clicked,
    so `focus`/`blur`/`focusout` logic and `event.relatedTarget` behave
    differently. Do not build features on focus events of clicked buttons.
  - `<dialog>`: only rely on `showModal()`, `close()`, the `close`/`cancel`
    events and `::backdrop`. Closing by clicking the backdrop is done in our
    own JS, not with newer attributes.
  - iPhone viewport: `100vh` includes the browser toolbar. Use `100dvh` with a
    `100vh` fallback line before it.
  - iPhone zooms in on inputs with a font size below 16px. Keep form controls
    at least `1rem`.
  - Touch has no hover: hover-only effects go inside
    `@media (hover: hover)`, and nothing is reachable only by hovering.
  - Keep `-webkit-` prefixes where Safari still needs them (for example
    `-webkit-backdrop-filter` next to `backdrop-filter`).
  - SVG animations (the mascot): set `transform-box: fill-box` and
    `transform-origin` explicitly, or Safari rotates/scales around the wrong
    point.
  - Sound, vibration, clipboard and fullscreen only work from a direct user
    action (a click handler), never on page load or after an `await` chain
    that started without one.
  - `localStorage` (theme choice): wrap reads and writes in `try`/`catch`
    and fall back to the default, in case storage is blocked.
  - Cookies: the login/demo cookie is set by the server (`HttpOnly`), never by
    `document.cookie`. Safari limits cookies that JavaScript creates.
- **Manual check list.** When a step adds or changes UI behaviour, add a row
  for it under "Browser compatibility" in `TESTING.md`, so it can be tested in
  Safari later (BrowserStack/LambdaTest trial or a friend's iPhone). If a
  WebKit test (for example Playwright's WebKit browser, which runs on
  Windows) would catch a real risk, suggest it. Ask before adding it.

## Testing

- Tests are written **in the same commit** as the code they cover. They live
  in `Orbit.Tests/`, mirroring the folder of the code under test
  (`Orbit.Tests/Services/Scheduling/LeitnerSchedulerTests.cs`).
- Test names: `Method_Scenario_ExpectedResult`.
- Test behaviour, not implementation.
- Pure functions get table-driven tests (`[Theory]` with `[InlineData]` or
  `[MemberData]`). The scheduling rules in `docs/PROJECT_CONTEXT.md` (and the
  example trace in `docs/science-research.md`) are the specification.
- Tests are deterministic: no real network, no real time, no randomness. Pass
  in dates and fuzz values; use a fake `TimeProvider` for anything that reads
  the clock (ask before adding the testing package).
- Expected values come from the rules or a small fixture, not from numbers
  copied out of the implementation, unless the exact value is the rule under
  test.
- Manual test checklists and results go in `TESTING.md`.
- Noteworthy bugs are documented in `TESTING.md` in the same commit as they are solved.
- When a step finishes a feature, update its section in `README.md` (remove the TODO that says
  it is planned) and add its manual test rows to `TESTING.md` if they are missing.

## Scope

Build what the context doc describes, in that order. Do not add machinery
nobody asked for (extra frameworks, abstractions, configuration, features).

Planned but **not in scope yet**, do not build until asked: AI answer checking,
the matching-game card type, the Teacher role and lesson plans, tutorial cards
for new users, pre-made categories, the SM-2 scheduler, a 180-day orbit,
capping the goal by completed reviews, per-user time zones, a forum or
Moderator role. **Decks/subjects are out of scope entirely.**

**Hosting must stay free.** Never add Application Insights, Log Analytics,
Azure Storage logging or any other Azure service or package that can cost
money, and never add code that keeps the Azure SQL database awake (timers,
health checks or background jobs that query it). If something seems to need
one of these, ask first. See `docs/DEPLOYMENT.md`.

## README and docs

- `README.md` follows my full README template (frontend project with many
  pictures). Keep it accurate when behaviour or setup change.
- When a section needs an image, write the image markdown anyway, with a
  suggested alt text and file path, and add a `<!-- TODO: take screenshot -->`.
- Leave `TODO` markers for things that can only be filled in later (live URL,
  test results). Do not invent them.
- When a decision is made during the work that is not in the context doc, add
  it there instead of letting it live only in the chat.

## Docs map

| File | What it is |
|------|------------|
| `docs/PROJECT_CONTEXT.md` | Decisions, domain rules, data model, security notes, ".NET 11 features we use", build plan |
| `docs/science-research.md` | The research behind the scheduler, the algorithm decisions and simulation results |
| `docs/info-page-content.md` | Draft text for the in-app info page (English; Swedish to be translated) |
| `docs/DEPLOYMENT.md` | Step-by-step Azure free-tier deployment guide, plus the "keep it free" checklist |
| `docs/diagrams/` | Mermaid ERD, architecture, answer-flow (sequence) and card-lifecycle (state) diagrams. **Update the matching diagram in the same step** when a migration changes the data model or a service/controller is added or renamed |
| `README.md` | Public project description |
| `TESTING.md` | How we test, test results, manual checklists |
| `readme-assets/` | Wireframes and screenshots used by the README |
