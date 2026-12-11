# Testing – Orbit

[Back to README](README.md)

> 🚧 **Work in progress.** Rows are added as features are built. A result is only written after
> the thing has really been tested: until then the Result column says *Not tested yet*
> (manual checks) or *Not written yet* (planned automated tests). Results of commands Claude Code
> ran itself (tests, build, format, vulnerability check) are filled in with the date; manual,
> browser, device and audit results are filled in by Niclas. The testing plan is in
> [`docs/PROJECT_CONTEXT.md` §10](docs/PROJECT_CONTEXT.md#10-testing-plan).

## Table of contents

* [Automated testing](#automated-testing)
    * [Setup](#setup)
    * [Unit tests](#unit-tests)
    * [Integration tests](#integration-tests)
    * [Test results](#test-results)
    * [Static checks](#static-checks)
* [Manual testing](#manual-testing)
    * [Navigation and links](#navigation-and-links)
    * [Register, log in and log out](#register-log-in-and-log-out)
    * [Try the demo](#try-the-demo)
    * [Cards](#cards)
    * [Study API](#study-api)
    * [Study session](#study-session)
    * [Today's mission and bonus rounds](#todays-mission-and-bonus-rounds)
    * [Dashboard](#dashboard)
    * [Constellation](#constellation)
    * [Admin dashboard](#admin-dashboard)
    * [Language and theme](#language-and-theme)
    * [Ping (mascot)](#ping-mascot)
    * [Input validation](#input-validation)
* [Responsiveness](#responsiveness)
* [Browser compatibility](#browser-compatibility)
* [Performance](#performance)
* [Validator testing](#validator-testing)
* [Lighthouse](#lighthouse)
* [Accessibility](#accessibility)
* [Security testing](#security-testing)
* [Bugs](#bugs)


## Automated testing

### Setup

Tests are written with [xUnit](https://xunit.net/) in the `Orbit.Tests` project, which mirrors
the folders of `Orbit` (`Services/Scheduling/LeitnerSchedulerTests.cs` tests
`Services/Scheduling/LeitnerScheduler.cs`). Test names follow `Method_Scenario_Expected`.

The tests are **deterministic**: no real clock, no real randomness, no network.
- Time comes from `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`), or a fixed
  "today" is passed straight into the pure scheduling classes.
- Services that use the database run against an **in-memory SQLite database**
  (`Microsoft.EntityFrameworkCore.Sqlite`, `TestDatabase.cs`): a fresh, empty database per test,
  with the app's real model and two test users. Microsoft recommends this over EF's InMemory
  provider because SQLite is a real relational database (foreign keys, cascade deletes).
  Differences from SQL Server: text search with `Contains` is **case-sensitive** in SQLite but
  case-insensitive on SQL Server (the database collation decides), so tests search with the
  same letter case and the case-insensitive search is checked manually.
- Async test methods end in `Async` too (`Method_Scenario_ExpectedAsync`): the build enforces the
  suffix on every async method, tests included.
- The pure scheduling classes get a fixed fuzz factor (1.0 = no fuzz). Services get it from
  `IRandomSource`, which is replaced by a fake in their tests.
- Expected values come from the rules in `docs/PROJECT_CONTEXT.md` §5 and the example trace in
  `docs/science-research.md`, not from the implementation.
- Only logic is tested: calculations, conversions, caps, rounding, rules and edge cases. A value
  the code just copies through (set 5, check that 5 comes out) is not tested: such a test can't
  catch a bug and only fails when a value is changed on purpose (decided 2026-12-05).

```bash
dotnet test                                   # run all tests
dotnet test --filter "FullyQualifiedName~Scheduling"   # only the scheduling rules
```

Or **Test → Run All Tests** in Visual Studio's Test Explorer.

#### Reset today's study (manual testing, local database only)

To play today's mission again after finishing it, run this in Visual Studio's SQL Server Object
Explorer against the **local** database (never production), with your own email in the first line.
It works whether or not today's answers are still in `ReviewLogs`:

```sql
DECLARE @UserId nvarchar(450) = (SELECT Id FROM AspNetUsers WHERE Email = 'you@example.com');
DECLARE @Today date = CAST(GETDATE() AS date);                                -- run after 04:00
DECLARE @DayStartUtc datetime2 = DATEADD(hour, 3, CAST(@Today AS datetime2)); -- 04:00 Stockholm (winter) = 03:00 UTC

BEGIN TRANSACTION;

-- Cards answered today: due today again, in their current orbit. Stars made today come back out of the
-- Constellation; older stars are left alone (practice never changes LastReviewedAt)
UPDATE Cards
SET NextReviewDate = @Today, IsArchived = 0, ArchivedAt = NULL
WHERE UserId = @UserId
  AND LastReviewedAt >= @DayStartUtc
  AND (IsArchived = 0 OR ArchivedAt >= @DayStartUtc);

-- Today's answers (if any are left) and today's plan; the next visit to /Study makes a new one
DELETE l FROM ReviewLogs l
JOIN Cards c ON c.Id = l.CardId
WHERE c.UserId = @UserId AND l.AppDate = @Today;

DELETE FROM DailyPlans WHERE UserId = @UserId AND AppDate = @Today;

COMMIT;
```

- The cards stay in the orbit they reached today, so the feedback after the replay can differ
  from the first time ("Out to The Moon" instead of "Out to High Orbit"). A card that became a
  star today is due again in Jupiter, which is handy for testing the gold badge.
- In summer time (late March – late October) 04:00 Stockholm is **02:00** UTC: change the `3` to `2`.
- The new plan may introduce waiting-room cards, and its goal counts the cards added in the last
  14 days (R9), so it can differ from this morning's.

### Unit tests

Counts are the number of test cases in each file (each `[InlineData]` row counts as one).

| File | What is tested | Tests | Result |
|------|----------------|:-----:|--------|
| `AppCulturesTests.cs` | Only exactly `en` and `sv` are accepted (not `SV`, `sv-SE`, `de`, empty); the flag switches to the other language; language names in their own language | 11 | ✅ Pass (2026-12-04) |
| `SharedResourceTests.cs` | The English texts load through the app's localizer and none is empty; every English text has a non-empty Swedish translation, and Swedish has no extra keys; every key a view builds from data (interval units, an orbit name for each interval in `appsettings.json`, every card type, every kind of "next visit") exists; every validation message key on a view model exists | 4 | ✅ Pass (2026-12-07) |
| `Controllers/CultureControllerTests.cs` | X8: the flag goes back to a local page (query string kept); foreign, protocol-relative, backslash, `javascript:` and missing return URLs go to the start page instead (no error); the cookie is HttpOnly, Secure, SameSite=Lax and lasts a year; an unsupported culture gives 400 and no cookie | 14 | ✅ Pass (2026-12-04) |
| `Data/ApplicationDbContextTests.cs` | The EF model matches the data model (§6): the roles User, Admin and Trial are created by a migration; question 300 / answer 150 / option 150 characters, all required; deleting a user deletes their cards and daily plans, deleting a card deletes its options and answer history; the answer history has no user id (only reached through the card); a card without a due date (waiting room) is allowed; indexes: "due today" on cards, card and app day on the history, one daily plan per user and day (unique); `LastReviewedAt` is a concurrency token, and two contexts answering the same card at once → the second save throws (§16 #66) | 16 | ✅ Pass (2026-12-10) |
| `Models/ErrorViewModelTests.cs` | The error page shows the request id only when there is one (no other internals) | 3 | ✅ Pass (2026-12-03) |
| `Options/SiteOptionsTests.cs` | The footer's source-code link in `appsettings.json` is a valid URL; a missing or invalid one stops the app at startup | 3 | ✅ Pass (2026-12-04) |
| `Options/SeedOptionsTests.cs` | The admin seed settings: both empty (or left blank) = no seeding, both set = seeding; only one of them stops the app at startup | 6 | ✅ Pass (2026-12-04) |
| `Options/SchedulerOptionsTests.cs` | The rule values pass startup validation; a missing setting, a 0-day interval, no intervals, 100 % fuzz, round size 0, a negative merge, a missing or 0 practice round size, max goal below min goal and a re-activate orbit that doesn't exist all fail | 14 | ✅ Pass (2026-12-10) |
| `Services/AppClockTests.cs` | `UtcNow` comes from the `TimeProvider`; "today" changes to the next app day when time passes 04:00; `StartOf(day)` is 04:00 Stockholm in UTC | 3 | ✅ Pass (2026-12-10) |
| `Services/SchedulingServiceCollectionExtensionsTests.cs` | The real `appsettings.json` gives the rules' numbers: R1 intervals, re-activate to orbit 2 (R7), ±10 % fuzz from 7 days (R8), goals 10/15/50 (R9), rounds of up to 7 (R12); a missing setting stops with an error that names it | 9 | ✅ Pass (2026-12-03) |
| `Services/Scheduling/AppDayTests.cs` | A UTC time becomes the right app day in Stockholm: the day starts at 04:00, 00:30 still counts as the day before, input given in UTC, and both daylight saving changes (spring and autumn, including the hour that happens twice); a day that starts at midnight; the start instant of an app day (winter, summer, both DST days) and back again | 18 | ✅ Pass (2026-12-10) |
| `Services/Scheduling/LeitnerSchedulerTests.cs` | R1–R7: correct moves up one orbit with the right interval for every orbit; correct in the last orbit archives; wrong moves down one orbit (never below 0), relearning, due tomorrow; correct while relearning stays; wrong twice drops twice; re-activate → orbit 2, due tomorrow, then 7 days; archived card can't be answered; out-of-range orbit and invalid settings throw; the full example trace from the research matches step by step; R8 fuzz is applied after a correct answer but not to "back tomorrow" | 35 | ✅ Pass (2026-12-03) |
| `Services/Scheduling/IntervalFuzzerTests.cs` | R8: factor 0.9 / 1.0 / 1.1 on 7, 14, 30 and 90 days; 1 and 3 days untouched; rounding (27.9 → 28, exactly half a day rounds up: 8.5 → 9); a random value 0–1 becomes a factor 0.9–1.1; factors and settings outside the range are rejected | 31 | ✅ Pass (2026-12-03) |
| `Services/Scheduling/DailyGoalCalculatorTests.cs` | R9 examples (0 → 10, 3 → 10, 24 → 15, 42 → 30, 140 → 50 cards in 14 days), the step from 10 to 15 (17 → 10, 18 → 15), never above 50; bonus-round limit (goal 5 → 5, 10 → 5, 15 → 5, 20 → 10, 25 → 10, 30 → 15, 50 → 25); negative counts and invalid settings are rejected | 22 | ✅ Pass (2026-12-03) |
| `Services/Scheduling/DailyPlannerTests.cs` | R11: due ≥ goal → no new cards (the rest rolls over, R14); goal 30, due 12, waiting 40 → 18 new; only 5 waiting → 5; a fresh start fills the goal; invalid input is rejected | 9 | ✅ Pass (2026-12-03) |
| `Services/Scheduling/ReviewQueueTests.cs` | R12–R13: priority order (relearning → lowest orbit → oldest date → lowest id) and picking the first N; remaining today (goal 15, answered 10, due 3 → 3; never negative); round sizes (7 → [7], 6 → [6], 12 → [5, 7], 15 → [5, 5, 5], 8 → [5, 3]); invalid input is rejected; the position in today's mission from the answered count (15 after 3 → round 1, card 4 of 5, 2 left; 12 → 5, 7; 8 → 5, 3; a complete mission is refused) | 35 | ✅ Pass (2026-12-10) |
| `Services/Scheduling/AnswerCheckerTests.cs` | R20: case (also å/ä/ö), extra spaces, tabs and line breaks, punctuation and quotes around the answer (also typographic quotes), punctuation inside counts, å ≠ a, "a" + combining ring = "å", broken Unicode is wrong without crashing; multiple choice must match exactly; empty answer or no option is rejected, not wrong | 33 | ✅ Pass (2026-12-03) |
| `TagHelpers/NavLinkTagHelperTests.cs` | The navbar marks the right link as the current page: MVC links by controller (any action, any letter case), Identity pages by exact page; areas must match; a controller link is never current on a Razor Page | 9 | ✅ Pass (2026-12-04) |
| `ViewModels/HowItWorksViewModelTests.cs` | The numbers the info page converts or calculates: intervals in words (ending at 3 months), "the last 2 weeks", 04:00; about 5 months to a star (145 days); reviews per day for 1/2/3/5/8 cards a day, never above 50; 5 cards a day fill the largest mission. Values only copied from the settings are not tested | 8 | ✅ Pass (2026-12-05) |
| `ViewModels/LandingViewModelTests.cs` | The landing page gets the R1 intervals in words; a missing round size is an error | 2 | ✅ Pass (2026-12-05) |
| `ViewModels/PrivacyViewModelTests.cs` | The privacy page shows the real cookie lifetimes in words (14 days → 2 weeks, 365 days → 1 year); a lifetime that isn't whole days is refused instead of rounded | 2 | ✅ Pass (2026-12-05) |
| `ViewModels/NextVisitTests.cs` | The card list's "next visit": no due date → "when there is room" (waiting room); due today **or overdue** → "today" (a backlog is never shown, R14); tomorrow; later → "in N days", also across New Year | 9 | ✅ Pass (2026-12-07) |
| `ViewModels/CardListViewModelTests.cs` | Each listed card gets its next visit from today's date, and a card without a due date counts as waiting; a search of only spaces is no search; the count line shows only for the full list (not while searching, not with no cards); "1 Learn-atunity" vs "2 Learn-atunities" | 12 | ✅ Pass (2026-12-07) |
| `ViewModels/CardFormViewModelTests.cs` | The card form rules (§6): question and answer required (only spaces counts as empty) and at most 300 / 150 characters; an unknown card type is refused; multiple choice needs 1–5 filled-in wrong options (empty fields are skipped), each at most 150 characters; an option equal to the answer or a duplicate (letter case and spaces ignored) marks exactly that field; options typed before switching to a typed answer are dropped; saved text is trimmed and the options keep their order; editing a saved card shows its options in their saved order, then empty fields | 22 | ✅ Pass (2026-12-07) |
| `ViewModels/OrbitIntervalTests.cs` | Days become the words people use: 1/3 days, 1/2 weeks, 1/3 months (30-day months, months win when both fit), 1/2 years (365 days); under 1 day is rejected; singular text only for 1 | 22 | ✅ Pass (2026-12-05) |
| `Data/Seed/IdentitySeederTests.cs` | No settings → no database call; creates the admin with User + Admin; never promotes an existing account with the seed email; `CreateWithRolesAsync` deletes the new account if its roles fail | – | Not written yet (moved to step 36 with the integration tests: it needs a real `UserManager`) |
| `Services/CardServiceTests.cs` | R10: a new card goes to the waiting room (orbit 0, no due date); multiple-choice options keep their order; options that don't fit the card type are refused and nothing is saved; the list shows only the user's own active cards, newest first (mastered cards belong to the Constellation), and counts only those; search matches the question or the answer, ignores spaces around the term and treats `%` and `_` as plain text; paging (out-of-range pages move to the first/last page, no cards = one empty page); R22: editing changes the text and options but keeps the type, orbit and dates; deleting removes the card, its options and its answer history; X1: another user's card can't be read, edited or deleted (not found, nothing changes) | 22 | ✅ Pass (2026-12-06) |
| `Services/StudyServiceTests.cs` | R9/R11 daily plan: made once per app day (a second call and a new card don't change it; a new plan the next day), goal from the cards added in the last 14 app days incl. the 04:00 boundary, oldest waiting cards introduced up to the room under the goal, none when reviews fill it; **two requests at once** (an interceptor saves the other plan first) → the winning plan, nothing introduced twice. R12–R13 rounds: priority order, rounds of 5 or up to 7, a round left halfway is finished first (only its 2 remaining cards, position round 1 card 4 of 5), a new day starts at round 1 card 1, answered today counts only Today mode on own cards today, empty when the goal is reached, options in order. Answers (R2–R6, R8, R20): up, fuzzed, down, mastered (archived, no date), typed normalised vs multiple choice exact, progress after the answer, not answerable (other user, not due, waiting, mastered, missing) → not found and nothing saved, mission complete → refused, **double submit** → already answered. R15 bonus rounds: only after the mission, leftovers first then waiting cards up to the limit, loading changes nothing, a waiting card is introduced by its answer and counted, over the limit → not found. R16 practice: own stars only, size from the settings, order from the random source, no plan made, the answer is logged and nothing else changes. Day summary: mission + bonus counted (not practice), stars by the 04:00 boundary, leftovers, bonus cards on both sides of the limit | 61 | ✅ Pass (2026-12-10) |
| `Services/RandomSourceExtensionsTests.cs` | Fisher–Yates shuffle with a fixed random value: the highest value keeps the order, 0 gives a known order, every item stays exactly once and the input list isn't changed; an empty list | 6 | ✅ Pass (2026-12-09) |
| `Controllers/Api/StudyApiControllerTests.cs` | X1, X3: the study API requires login on every endpoint and the answer POST validates the antiforgery token | 2 | ✅ Pass (2026-12-09) |
| `ViewModels/AnswerRequestTests.cs` | The answer body (§6): the three modes pass; an empty or spaces-only answer, more than 300 characters, and any other mode (`Today`, `bonus`, `0`, empty) are refused (400) | 11 | ✅ Pass (2026-12-09) |
| `ViewModels/AnswerResponseTests.cs` | The answer JSON copies the server's verdict, orbit, date and progress; `newlyMastered` is written under that name; practice has no orbit, date, new star or progress | 3 | ✅ Pass (2026-12-09) |
| `ViewModels/StudyCardResponseTests.cs` | X4: a typed card's JSON has no options and **doesn't contain the answer**; a multiple-choice card has the answer mixed into its options, shuffled by the random source; the JSON has exactly id, type, orbit, question, options | 4 | ✅ Pass (2026-12-09) |
| `ViewModels/StudyRoundResponseTests.cs` | The round JSON carries the round number, the first card's place and the round size in today's mission; bonus rounds and practice have none (and practice no progress) | 3 | ✅ Pass (2026-12-10) |
| `ViewModels/StudyPageViewModelTests.cs` | The study page gets each orbit's interval in words for the feedback | 1 | ✅ Pass (2026-12-09) |
| `ViewModels/MissionCompleteViewModelTests.cs` | The Mission complete page takes round size, practice size and 04:00 from the settings; "Nothing was due" / one / many Learn-atunities; "moved out" left out when 0 (positive only); a new-star badge is at most 85 characters in English and Swedish: a question that fits is unchanged (47 characters in English), one character more is cut, at the last whole word with "…", inside the word when there is no space, never inside an emoji, no comma before the "…"; a badge text with no room is refused | 17 | ✅ Pass (2026-12-11) |
| `Services/DashboardServiceTests.cs` | Forecast capped at the goal; weekly summary Monday–Sunday; "good day to add cards" hint | – | Not written yet (step 30) |
| `Services/AdminUserServiceTests.cs` | An admin can't lock, delete or remove the Admin role from themselves | – | Not written yet (steps 33–34) |
| `Services/DemoAccountServiceTests.cs` | Demo content relative to today (due today, every orbit, stars, history this week, goal 15); cleanup after 24 h; the cap deletes the oldest demo | – | Not written yet (step 34a) |

### Integration tests

Run the real app in memory with `WebApplicationFactory` (package to be approved in step 36).

| File | Flow | Tests | Result |
|------|------|:-----:|--------|
| `Integration/AccessTests.cs` | Logged out → protected pages redirect to login | – | Not written yet (step 36) |
| | User A can't open, edit, delete or answer user B's card, through MVC or the API (404) | | |
| | A normal user can't open `/Admin` (403) | | |
| | A Trial user can study, but gets 403 on creating/editing cards and on the Manage pages | | |
| | The study API without an antiforgery token → 400 | | |
| | Five wrong passwords lock the account | | |
| | A fourth demo start within an hour from the same visitor is refused | | |

### Test results

One row per phase: the full run at the end of the phase, written in the phase handoff. The whole
suite is still run after every step (CLAUDE.md), but only the phase result is logged here.

| Date | Phase (steps) | Result |
|------|---------------|--------|
| 2026-12-03 | 1 (8–14) | 191 passed, 0 failed, 0 skipped |
| 2026-12-05 | 2 (15–20c) | 285 passed, 0 failed, 0 skipped |
| 2026-12-08 | 3 (21–24b) | 351 passed, 0 failed, 0 skipped |
| 2026-12-10 | 4 (25–29d) | 472 passed, 0 failed, 0 skipped (35 test files) |
| 2026-12-11 | S2 (S2a-1–S2b-2, 29e–29g) | 482 passed, 0 failed, 0 skipped (35 test files) |

TODO: record the final run before the presentation (step 40).

**<n> test files, <n> tests: <all PASS>** (`dotnet test`, run on <date>).

![Test Explorer in Visual Studio with all tests passing](./readme-assets/test-result.png)
<!-- TODO: take screenshot -->

### Static checks

`Directory.Build.props` turns on `TreatWarningsAsErrors` and `EnforceCodeStyleInBuild` for both
projects, so a warning or a code-style break in `.editorconfig` fails the build.

| Check | Command | What it finds | Result |
|-------|---------|---------------|--------|
| Build | `dotnet build` | Compiler and code-style warnings (all treated as errors) | 0 warnings, 0 errors (2026-12-08, end of phase 3) |
| Formatting | `dotnet format --verify-no-changes` | Files that don't follow `.editorconfig` | No changes needed (2026-12-08, end of phase 3) |
| Vulnerable packages | `dotnet list package --vulnerable --include-transitive` | Packages with known security advisories | No vulnerable packages (2026-12-06, step 21, after adding `Microsoft.EntityFrameworkCore.Sqlite`). Re-run in step 38 |


## Manual testing

Tested on the deployed site (and LocalDB during development), not only in Visual Studio.

**Test data until the demo exists (step 34a):** cards are added by hand to the local database
(Visual Studio → SQL Server Object Explorer → `(localdb)\MSSQLLocalDB` → `Orbit` → New Query),
with the test account's email looked up in `AspNetUsers`. The script is not kept in the repo:
"Try the demo" will create a realistic set of cards (every orbit, stars, history) through the
app's own code.

### Navigation and links

| Feature | Action | Expected result | Result |
|---------|--------|-----------------|--------|
| Navbar (visitor) | Click every link while logged out | Landing, How it works, Log in, Register open; current page marked | Not tested yet |
| Navbar (user / admin) | Click every link while logged in | Dashboard, Study, Cards, Constellation, How it works (+ Admin for admins); current page marked | Not tested yet |
| Account button | Logged in: a round person icon next to Log out; hover shows "Manage your account"; it opens the account page; a screen reader reads "Manage your account, link"; no email anywhere in the navbar | Not tested yet |
| Navbar width | At 768 px (tablet) the menu button shows and the links fold away; from 992 px the full navbar shows, with the flag, theme and account buttons in one row | Not tested yet |
| Logged-in landing | Open `/` while logged in | Redirected to the dashboard | Not tested yet |
| External links | Click "Source code on GitHub" in the footer (the sources on How it works are plain citations, no links) | The repository opens | Not tested yet |
| Skip link | Load any page and press Tab once; press Enter | "Skip to main content" appears top left; Enter moves focus past the navbar to the page content | Not tested yet |
| Landing page | Open `/` logged out, in both languages and themes, at 375 px and 1440 px | Heading, Create a free account + Log in, three cards, six orbits with their intervals and the gold star chip; Ping on its orbit; footer with Privacy and GitHub | Not tested yet |
| Privacy page | Open Privacy from the footer, in both languages | What we store, who can see it, how to delete it (the Personal data link works when logged in), where it's stored (Sweden Central), and the cookie list with "2 weeks" and "1 year" | Not tested yet |
| Unknown address | Type a URL that doesn't exist | Friendly 404 page with a way back | Not tested yet |
| How it works sidebar | Scroll the page; click a sidebar link | Current section highlighted; link jumps to the section | Not tested yet |
| How it works on a phone | At 375 px: open "On this page", pick a section; at the end, "Back to top" | The menu folds open; the link jumps; Back to top returns to the start of the page | Not tested yet |
| How it works numbers | Compare the page with `appsettings.json` (intervals, 10–50, rounds of 5, 04:00) in both languages | Every number matches the settings | Not tested yet |

### Register, log in and log out

| Action | Expected result | Result |
|--------|-----------------|--------|
| Register with a new placeholder email and a valid password | Logged in straight away (no email confirmation), role `User`, empty dashboard | Logged in + role `User`: PASS (2026-12-04). Empty dashboard: not built yet (step 30) |
| Register with an email that already exists | Refused with a clear message | Not tested yet |
| Start the app with `Seed:AdminEmail` + `Seed:AdminPassword` in user secrets, log in with them | Admin account exists with roles `User` and `Admin` (check `AspNetUserRoles`) | PASS |
| Register a normal account first, then start the app with that email as `Seed:AdminEmail` | The account is **not** made admin; a warning is logged | PASS |
| Set only `Seed:AdminEmail` (no password) and start the app | The app stops with "Set both Seed:AdminEmail and Seed:AdminPassword, or neither." | PASS |
| Log in with the right password | Dashboard opens | Not tested yet |
| Log in with a wrong password 5 times | Account locked for 5 minutes, message says so | Not tested yet |
| Log out | Back on the landing page; protected pages ask for login again | Not tested yet |

### Try the demo

| Action | Expected result | Result |
|--------|-----------------|--------|
| Click **Try the demo** | Logged in as a demo user; demo banner on every page; dashboard shows a mission of 15 and some history | Not tested yet |
| Close the browser, open the site again within 24 h | Back in the same demo, no new account | Not tested yet |
| Study a demo round | Works like a normal account | Not tested yet |
| Look for New / Edit / Delete card and the account pages | Not shown; opening the URLs directly gives 403 | Not tested yet |
| Log out of the demo | Confirm "Logging out ends your demo"; the demo account is deleted | Not tested yet |
| Start a demo 4 times within an hour | The 4th shows "Please try again in a while" | Not tested yet |

### Cards

| Action | Expected result | Result |
|--------|-----------------|--------|
| Create a typed-answer card ("Which planet is closest to the sun?" / "Mercury") | Saved, shown in the list in the waiting room | Not tested yet |
| Create a multiple-choice card with 3 wrong options | Saved; options shown when studying, in random order | Not tested yet |
| Search for a word in a question | Only matching cards shown | Not tested yet |
| Search for `5%` with a card containing "500" and one containing "5%" | Only the "5%" card (`%` is plain text, not a wildcard; SQL Server only, see Setup) | Not tested yet |
| Open `/Cards?search=` with more than 300 characters, and `/Cards?page=abc` | 400 Bad Request, no error page details | Not tested yet |
| Open `/Cards` logged out | Redirected to the login page | Not tested yet |
| Look at a card in the waiting room, one due today and one due later | "Waiting to launch" + "When there is room"; "Today"; "In N days" with the orbit name and the dots | Not tested yet |
| Search with other letter case ("MERCURY" for "Mercury", "ÅR" for "år") | Found: SQL Server ignores case (the automated tests run on SQLite, which doesn't) | Not tested yet |
| More than one page of cards (more than 20) | Previous / "Page 1 of 2" / Next; paging keeps the search; `?page=99` shows the last page | Not tested yet |
| The count line under the heading | "25 Learn-atunities in orbit" (mastered cards not counted); gone while searching; "1 Learn-atunity" with one card | Not tested yet |
| Card grid at 375 / 768 / 992 / 1200 px | 1 / 2 / 3 / 4 cards per row; cards in a row are equally tall and their Edit/Delete buttons line up at the bottom; long questions wrap | Not tested yet |
| Inside a card | The card type as a small label at the top ("Typed answer" / "Multiple choice"), the question, then Orbit (dots + orbit name) and Next visit under each other; also in Swedish ("Skriv svaret", "Flerval", "Omloppsbana", "Nästa besök") | Not tested yet |
| Card with a screen reader | Reads the card type, the question, "Orbit" + the orbit name (not the dots), "Next visit" | Not tested yet |
| Edit a card that is in orbit 3 | Text changes, orbit and date stay the same; card type can't be changed | Not tested yet |
| Edit a multiple-choice card | Its options are filled in, in their order; remove one and add one → saved | Not tested yet |
| Edit a typed-answer card | No option fields shown | Not tested yet |
| New card: switch between Typed answer and Multiple choice | Wrong options appear only for multiple choice; values typed there are kept when switching back and forth | Not tested yet |
| New card, multiple choice: Add option until five fields show | "Add option" disappears at five; focus moves to each new field | Not tested yet |
| Fill three options, remove the middle one | The third moves up; two fields left; focus on the field that moved up; with one field left there is no Remove button | Not tested yet |
| Type in the question | "32 / 300" counts while typing; a screen reader reads it when the field gets focus | Not tested yet |
| Type or paste up to 300 characters in the question | "You've reached the limit of 300 characters." appears (red text); a screen reader reads it once; deleting a character removes it | Not tested yet |
| Paste 350 characters into the question | Cut to 300 and the limit message shows, so the user knows the end is missing | Not tested yet |
| Save with an option error, then Remove a field | The page comes back with the filled-in fields shown; removing clears the old messages | Not tested yet |
| Card form with JavaScript off | All five option fields show, no Add/Remove buttons and no counter; saving still works | Not tested yet |
| Open `/Cards/Edit/{id}` with another user's card id, and with an id that doesn't exist | 404 for both (X1) | Not tested yet |
| Edit form: add `<input name="Type" value="TypedAnswer">` in DevTools to a multiple-choice card and empty all options | "Add at least one wrong option." (the stored type is used), no error page | Not tested yet |
| Edit form: the page source has a hidden `__RequestVerificationToken` field | Present (X3) | Not tested yet |
| Delete a card | "Delete card?" page with the question, the answer and a warning first; "Yes, delete it" → back on the list, the card is gone; Cancel keeps it | Not tested yet |
| Delete a card that has answer history (after phase 4) | Its review logs are gone too (database) | Not tested yet |
| Open `/Cards/Delete/{id}` with another user's card id, or post to it | 404 for both; the card still exists (X1) | Not tested yet |
| Post to `/Cards/Delete/{id}` without the antiforgery token (remove the hidden field in DevTools) | 400, nothing deleted (X3) | Not tested yet |
| Delete buttons with a screen reader | Read as "Delete: <question>" | Not tested yet |
| Delete with JavaScript on | A "Delete card?" dialog with the question opens on the list (no page change); focus starts on Cancel; "Yes, delete it" deletes, Cancel / Esc / × close it and focus goes back to the Delete button | Not tested yet |
| Delete with JavaScript off | The confirmation page opens instead, and works the same | Not tested yet |
| Delete dialog: a question with `<b>bold</b>` in it | Shown as plain text in the dialog (X5) | Not tested yet |
| Edit and Delete icons | Pencil and trash can (Bootstrap Icons) in the button colour, both themes | Not tested yet |
| Edit on a row, with JavaScript on | Opens the edit page, never the delete dialog (bug fixed after step 24b) | Not tested yet |

### Study API

The JSON endpoints the study page uses (step 27), tested before the page exists. GET requests can be opened
in the address bar. For POST, open `/Cards` while logged in (its delete dialog has an antiforgery token),
then run this in the browser console (DevTools → Console), changing the card id, mode and answer:

```js
const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
const response = await fetch('/api/study/answer', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
    body: JSON.stringify({ cardId: 1, mode: 'today', answer: 'Mercury' }),
});
console.log(response.status, await response.text());
```

| Action | Expected result | Result |
|--------|-----------------|--------|
| Open `/api/study/round?mode=today` | JSON: up to 5 (7) cards with `id`, `type`, `question`, `options`; `progress` with `goal`, `answeredToday`, `remaining`, `isMissionComplete` | Not tested yet |
| Look for the answers in that JSON | Typed cards have `options: []`; a multiple-choice answer only appears mixed in among its options; no `answer`, `userId`, orbit or dates (X4) | Not tested yet |
| Reload the multiple-choice round a few times | The options come in a different order | Not tested yet |
| Open `/api/study/round?mode=extra` before the mission is complete | 409 | Not tested yet |
| Open `/api/study/round?mode=practice` | Up to 10 mastered cards (empty list if there are none), `progress: null` | Not tested yet |
| Open `/api/study/round?mode=bonus`, `?mode=Today`, `?mode=0` and no mode | 400 for all | Not tested yet |
| Open `/api/study/round?mode=today` logged out | 401, not the login page (an `[ApiController]` endpoint, .NET 10+) | Not tested yet |
| POST a right answer for a card in the round | 200: `correct: true`, `correctAnswer`, `orbit` one higher, `nextReviewDate`, `progress.answeredToday` up by one; `/Cards` shows the new orbit | Not tested yet |
| POST the same request again | 404 (the card isn't due any more) | Not tested yet |
| POST with `answer: '   '` | 400 "Write an answer first."; nothing changed (R20) | Not tested yet |
| POST another user's card id | 404 (X1) | Not tested yet |
| POST without the `RequestVerificationToken` header | 400, nothing changed (X3) | Not tested yet |
| POST with extra fields (`"box": 5, "userId": "x", "correct": true`) | Ignored; the server's result is used (X4) | Not tested yet |

### Study session

| Action | Expected result | Result |
|--------|-----------------|--------|
| Start today's mission | A round of 5 cards (or up to 7 if that is all that is left) | Not tested yet |
| Click **Study** in the navbar (temporary until the dashboard, step 31) | The study page opens in today's mode with the first card; **no header** (no title, progress or Stop for now) during the round | Not tested yet |
| Answer a card in orbit 1 correctly | "Correct! Out to High Orbit. See you in 1 week." in green with a tick; one more segment filled; focus on Next card | Not tested yet |
| Answer a relearning card correctly (one answered wrong yesterday) | "Correct! It stays in … and comes back in …" (R5) | Not tested yet |
| Answer a Launch Pad card wrong | "Not quite. The answer is …. It stays on Launch Pad and visits you again tomorrow." in red with a cross | Not tested yet |
| The Check answer button | Disabled while the field is empty or only spaces; disabled again while the answer is being sent (click twice fast: one answer only) | Not tested yet |
| Answer all cards of a round | On the last card the button says "Finish round"; then "Round 1 complete!" with a Next round button (focus on the heading), and the header appears: "Today's mission · 5 of 15", one segment per mission card (5 filled) and Stop for now; Next round loads "Round 2 · card 1 of …" | Not tested yet |
| A screen reader during a round | The page still has its heading "Today's mission" (hidden on screen); no progress is read; Tab never reaches an invisible Stop for now | Not tested yet |
| A round with every answer right | "A perfect round!" with a gold star under the heading | Not tested yet |
| A round with a wrong answer | No score and no "perfect" line, just "Round N complete!" and the progress | Not tested yet |
| The round that completes the mission | Straight to the Mission complete page, no round-complete screen | Not tested yet |
| Answer 3 cards of round 1, leave the study page, come back | "Round 1 · card 4 of 5": the round is finished with its last 2 cards, then "Round 1 complete!" and round 2 (§16 #77) | Not tested yet |
| Answer 2 cards of round 2, leave, come back | "Round 2 · card 3 of 5" | Not tested yet |
| A bonus round and a practice round | "Bonus round · card 1 of 5" / "Practice · card 1 of 10" (no round number); "Bonus round complete!" / "Practice round complete!" | Not tested yet |
| Finish a bonus round | "Round N complete!" without the mission progress; Next round loads more, or the Mission complete page when nothing is left | Not tested yet |
| Finish a practice round | Ping to the right of both buttons; "Round N complete!", "Practise more stars" (loads 10 more random stars) and "Back to today's mission" (the Mission complete page) | Not tested yet |
| Round complete and the Mission complete summary at 1440 px | The text under the heading is centred under it (the paragraph box too); the round-complete heading has no focus ring, but a screen reader still reads it | Not tested yet |
| Open `/Study?mode=extra` before the mission is complete | "Finish today's mission first." | Not tested yet |
| Open `/Study?mode=practice` with no mastered cards | "You have no stars to practise yet." | Not tested yet |
| Open `/Study?mode=bonus` | 400 Bad Request | Not tested yet |
| A question with `<b>bold</b>` and an answer with `<img src=x onerror=alert(1)>` | Shown as plain text in the question and the feedback; no script runs (X5) | Not tested yet |
| Turn JavaScript off and open the study page | "Studying needs JavaScript. Your cards and everything else work without it." | Not tested yet |
| Stop the dev server, then press Check answer | "Something went wrong. Reload the page and try again." (no frozen page) | Not tested yet |
| "Stop for now" | Opens the card list (the dashboard from step 31) | Not tested yet |
| The study page in Swedish | Every text is Swedish ("Dagens uppdrag", "Rätta svaret", "Ut till Mars. Vi ses om 1 månad."); orbit names stay English | Not tested yet |
| Type the right answer with other capitals and a "!" ("mercury!") | Counted as correct | Not tested yet |
| Type a wrong answer | Marked wrong with icon + text, the right answer shown, "Gravity pulled it back one orbit" | Not tested yet |
| Press Enter with an empty answer field | Nothing happens; the card is not counted | Not tested yet |
| Tap a multiple-choice option | Answered in one tap; right/wrong option marked | Not tested yet |
| A multiple-choice card | No text field; the options as large buttons, in a new random order each time the round loads; focus on the first option | Not tested yet |
| Choose a wrong option | It gets a red border, a cross and "Your answer"; the right one a green border, a tick and "Correct"; the feedback says "Not quite. …"; no option can be clicked again | Not tested yet |
| Choose the right option | Only that one is marked "Correct"; "Correct! Out to …" | Not tested yet |
| Multiple choice with the keyboard only | Tab moves between the options, Enter or Space answers, focus then goes to Next card | Not tested yet |
| Multiple choice with a screen reader | Entering the options reads the question; after answering, the feedback is read out | Not tested yet |
| An option with a long text at 375 px | It wraps inside the button; "Correct" / "Your answer" stays at the end | Not tested yet |
| Orbit path at 768 px and wider | A dashed arc with six nodes beside "Round 1 · card 1 of 5": orbits before the card's filled, the card's orbit large and blue with its name under it, later ones hollow, a star at the end; it moves with each card | Not tested yet |
| Orbit path in Swedish | Drawn exactly as in English (the coordinates don't turn into "12,5") | Not tested yet |
| Orbit path at 375 px | Not shown; the type line says "Typed answer · The Moon, 2 weeks orbit" instead | Not tested yet |
| Orbit path in practice mode | Every node filled and the star gold; the type line has no orbit | Not tested yet |
| Orbit path in dark mode | Nodes, arc, label and star clearly visible | Not tested yet |
| Answer a card correctly in orbit 6 (Jupiter) | "A new star in your Constellation" with the gold badge | Not tested yet |
| Reload the page in the middle of a round | Continues where it was; no card is counted twice | Not tested yet |
| The whole round with the keyboard only | Possible; focus is always visible | Not tested yet |

### Today's mission and bonus rounds

| Action | Expected result | Result |
|--------|-----------------|--------|
| Finish the mission | "Mission complete" with a bonus round, practise your stars (if any) or stop | Not tested yet |
| The Mission complete page | Ping, today's date, "Mission complete!", "N Learn-atunities today. M moved out to a wider orbit." (the second sentence missing when none moved out); "Nothing was due today." with no answers; in Swedish "torsdag 10 december" | Not tested yet |
| A card with a very long question becomes a star | Its badge on Mission complete is at most 85 characters: the question cut at a whole word with "…" (English and Swedish) | Not tested yet |
| Make a card a star, then finish the mission | A gold badge with its question: "“…” became a star in your Constellation"; a question with `<b>` in it shows as text (X5) | Not tested yet |
| Open `/Study/Complete` before the mission is complete | Back on the study page | Not tested yet |
| Mission complete with no waiting cards and nothing due | The first choice is "Add new cards" and opens the new-card form | Not tested yet |
| Mission complete with no stars | "Practise your stars" says "You have no stars to practise yet." without a button | Not tested yet |
| Mission complete at 375 / 992 px | One column of choices on phones; three side by side from 992 px, buttons lined up at the bottom; the bonus card in purple | Not tested yet |
| "Done for today" | Opens the card list (the dashboard from step 31) | Not tested yet |
| Finish with cards still left over | Gentle nudge without any number | Not tested yet |
| Take bonus rounds until the new-card limit | Leftover reviews first, then new cards, then "Add new cards" | Not tested yet |
| Practise your stars | 10 random mastered cards; nothing changes afterwards | Not tested yet |
| Open the app again after 04:00 the next day | A new mission; yesterday's wrong answers come first | Not tested yet |

### Dashboard

| Action | Expected result | Result |
|--------|-----------------|--------|
| Open the dashboard on a 375 px phone | Today's mission and Start visible without scrolling | Not tested yet |
| Check the 7-day forecast | No day shows more than the goal | Not tested yet |
| Check the weekly summary | Cards answered and mastered this week (Monday–Sunday) | Not tested yet |
| Nothing waiting and quiet days ahead | Ping says it's a good day to add cards | Not tested yet |

### Constellation

| Action | Expected result | Result |
|--------|-----------------|--------|
| Open the Constellation | All mastered cards, with search | Not tested yet |
| Re-activate a star | It leaves the Constellation and is due tomorrow in High Orbit (orbit 3) | Not tested yet |

### Admin dashboard

| Action | Expected result | Result |
|--------|-----------------|--------|
| Search for a user by email | Matching users with role, locked status and number of cards (no card content) | Not tested yet |
| Lock and unlock a user | The user can't log in while locked | Not tested yet |
| Give and remove the Admin role | The user sees / no longer sees the Admin page | Not tested yet |
| Try to lock, delete or un-admin yourself | Not possible | Not tested yet |
| Delete a user | Confirmation; the user and all their cards are gone | Not tested yet |
| Create a password reset link | Shown once; works once for the user, then fails; not offered for demo accounts or yourself | Not tested yet |

### Language and theme

| Action | Expected result | Result |
|--------|-----------------|--------|
| Switch to Swedish, then reload | Every page in Swedish (incl. Log in / Register), still Swedish after reload | Not tested yet |
| First visit with a Swedish browser | Swedish from the start | Not tested yet |
| Switch theme, then reload | Theme kept | Not tested yet |
| First visit with the system in dark mode | Dark mode from the start | Not tested yet |
| Dark mode chosen, then open another page or reload | No white flash before the page turns dark | Not tested yet |
| Theme button with keyboard and screen reader | Reachable with Tab, switches with Enter/Space, announced as "Dark mode, toggle button, pressed / not pressed" | Not tested yet |

### Ping (mascot)

| Action | Expected result | Result |
|--------|-----------------|--------|
| Look at the navbar logo, the landing page and the New card tips in both themes | Happy Ping (`^ ^` eyes), the same colours in light and dark mode; the antenna tip a gold dot without an outline | Not tested yet |
| The Mission complete page | Celebrating Ping: gold star eyes with all four points visible, two gold sparkles; only the satellite floats gently, the sparkles stay where they are and twinkle | Not tested yet |
| The Mission complete page with reduced motion on (Windows: Settings → Accessibility → Visual effects → Animation effects off) | Ping stands still, sparkles fully visible | Not tested yet |
| Answer a card right / wrong in the study session | The verdict in a speech bubble whose tail points down at a big happy / encouraging Ping (calm dot eyes) on the right, Next to his left; a small green ✓ / red ✗ badge before "Correct!" / "Not quite." | Not tested yet |
| Answer a Jupiter card right | A gold "new star" bubble (its tail gold too) above a celebrating Ping with gold sparkles; a star badge before the label | Not tested yet |
| Long feedback sentence at 375 px, and at 768 px+ | The bubble's text wraps over the full width and the badge lines up with the label; the tail sits above Ping's middle; Next fills the room left of Ping on phones, normal width from 768 px; Ping bigger from 768 px; no sideways scrolling during the star burst | Not tested yet |
| A screen reader on the feedback | Only the text is read (Ping and the badge are hidden from screen readers) | Not tested yet |
| The browser tab in Chrome, Firefox, Edge and Safari | Ping as the favicon (no line and dot under the visor) | Not tested yet |
| Answer a card right (S2b) | The feedback fades in gently (no pop), Ping hops once | Not tested yet |
| Answer a card wrong (S2b) | The feedback fades in calmly; no hop, no stars | Not tested yet |
| Finish round 2 of today's mission (S2b, 29g) | The header appears with segments 1–5 already filled, and 6–10 fill in from the left one after another; in a bonus round or practice the whole bar fills |
| Finish a round (S2b) | The "Round N complete!" heading pops in; a big happy Ping above the full-width Next round button on a phone, to its right from 768 px (button and Ping centred together) |
| Finish a round with every answer right (S2b) | "A perfect round!": the gold star turns into place, then a small ring of gold stars bursts around it; Ping celebrates (star eyes, sparkles) |
| Open the Mission complete page (S2b) | A wide, flat ring of gold stars bursts out around Ping once, without reaching the navbar; no sideways scrolling at 375 px |
| Answer a Jupiter card right (S2b) | The gold bubble pops in, Ping hops, his gold sparkles twinkle twice and a ring of gold stars bursts out from his middle to his edges | Not tested yet |
| The same with reduced motion on | Everything appears at once, no hop, no burst; the round heading and the perfect star appear at once; no burst on Mission complete | Not tested yet |

### Input validation

Every form is tried with bad input.

| Field | Input | Expected result | Result |
|-------|-------|-----------------|--------|
| Question | Empty, or only spaces | "Write a question.", nothing saved | Not tested yet |
| Question | 301 characters (remove `maxlength` in DevTools first) | "The question can be at most 300 characters." | Not tested yet |
| Answer | Empty, or 151 characters (DevTools) | "Write the answer." / "The answer can be at most 150 characters." | Not tested yet |
| Wrong options (MC) | All five fields empty | "Add at least one wrong option." | Not tested yet |
| Wrong options (MC) | Two the same ("Mars", "mars") | The second field is marked: "This wrong option is already in the list." | Not tested yet |
| Wrong options (MC) | One equal to the answer ("saturn" for "Saturn") | That field is marked: "A wrong option can't be the same as the answer." | Not tested yet |
| Card type | Change a radio's `value` to `7` in DevTools | "Choose an answer type.", nothing saved | Not tested yet |
| Any card field, Swedish | Switch to Swedish and leave the question empty | The message is in Swedish ("Skriv en fråga.") | Not tested yet |
| Card form with JavaScript off | Submit an empty question | The server shows the same message (server-side validation) | Not tested yet |
| Study answer | Only spaces | Not sent, not counted | Not tested yet |
| Register password | 7 characters | Refused with the rule | Not tested yet |
| Valid card | Question and answer filled in | Saved; back on the card list with the new card at the top | Not tested yet |


## Responsiveness

Tested with Chrome DevTools and on real devices, in both themes and both languages (Swedish words are longer).

| Width / device | Layout as expected | Result |
|----------------|--------------------|--------|
| 320px (small phone) | One column, no horizontal scroll | Not tested yet |
| 375–390px (phone) | Mission visible without scrolling; tap targets at least 44 px | Not tested yet |
| 768px (tablet) | Two columns where it helps | Not tested yet |
| 1024px (laptop) | Full navigation bar | Not tested yet |
| 1440px+ (desktop) | Content doesn't stretch too wide | Not tested yet |
| Real phone: <model> | Everything usable with touch | Not tested yet |

![Examples of responsive behaviour](./readme-assets/screenshots/responsive.png)
<!-- TODO: take screenshot -->


## Browser compatibility

| Browser | Result |
|---------|--------|
| Chrome | Not tested yet |
| Firefox | Not tested yet |
| Edge | Not tested yet |
| Brave | Not tested yet |
| Safari / mobile browser | Not tested yet |


## Performance

Checked on the deployed site in an Incognito window.

| Check | Result |
|-------|--------|
| First visit after the app and database have been asleep (expected 30–60 s) | Not tested yet |
| Feedback after answering a card, once awake (goal: within 1 second) | Not tested yet |
| Study page with 4× CPU throttling in DevTools → Performance | Not tested yet |

What changed because of the testing:
- TODO


## Validator testing

### HTML

[W3C Markup Validator](https://validator.w3.org/) – the rendered HTML of every page (view source on the live site) – Not tested yet

![Passed without errors](./readme-assets/w3c-html-result.png)
<!-- TODO: take screenshot -->

### CSS

[W3C Jigsaw CSS Validator](https://jigsaw.w3.org/css-validator/) – `site.css` – Not tested yet

![Passed without errors](./readme-assets/w3c-css-result.png)
<!-- TODO: take screenshot -->

### JavaScript

[JSHint](https://jshint.com/) – `study.js`, `theme.js` – Not tested yet

![Lint result](./readme-assets/lint-result.png)
<!-- TODO: take screenshot -->


## Lighthouse

Run on the deployed site in an Incognito window, logged in where needed.

![Lighthouse results](./readme-assets/lighthouse-result-home.png)
<!-- TODO: take screenshot -->

| Page | Performance | Accessibility | Best Practices | SEO |
|------|:-----------:|:-------------:|:--------------:|:---:|
| **Landing page** | | | | |
| Desktop | – | – | – | – |
| Mobile | – | – | – | – |
| **Dashboard** | | | | |
| Desktop | – | – | – | – |
| Mobile | – | – | – | – |
| **Study** | | | | |
| Desktop | – | – | – | – |
| Mobile | – | – | – | – |
| **Your cards** | | | | |
| Desktop | – | – | – | – |
| Mobile | – | – | – | – |
| **How it works** | | | | |
| Desktop | – | – | – | – |
| Mobile | – | – | – | – |


## Accessibility

### WAVE

[WAVE](https://wave.webaim.org/) was run on every page, in both themes. Errors must be 0. Each
alert was checked by hand.

![WAVE result](./readme-assets/wave-result.png)
<!-- TODO: take screenshot -->

| Page | Errors | Contrast errors | Alerts | AIM score |
|------|:------:|:---------------:|:------:|:---------:|
| Landing page | – | – | – | – |
| Dashboard | – | – | – | – |
| Study | – | – | – | – |
| Your cards | – | – | – | – |
| Card form | – | – | – | – |
| Constellation | – | – | – | – |
| How it works | – | – | – | – |
| Privacy | – | – | – | – |
| Admin | – | – | – | – |

**Alerts**

| Page | Alert | Count | Where | Decision |
|------|-------|:-----:|-------|----------|
| – | – | – | – | – |

### Keyboard-only walkthrough

Every page was tested with Tab, Shift+Tab, Enter, Space and Esc only.

| Check | Result |
|-------|--------|
| Skip link appears on first Tab and jumps to main content | Not tested yet |
| Focus order follows the visual order on all pages | Not tested yet |
| Focus ring visible on every link, button and field, in both themes | Not tested yet |
| No keyboard traps | Not tested yet |
| Menus and dialogs: Enter opens, Esc closes, focus returns to the button | Not tested yet |
| Forms: an error can be reached and is read with its field | Not tested yet |
| Study: type + Enter answers; Tab reaches each option; the next card gets focus | Not tested yet |
| Study feedback is read by a screen reader (`aria-live`) | Not tested yet |

### Colour contrast

All text colour pairs were calculated when planning (WCAG AA: 4.5:1 for text, 3:1 for input
borders and focus rings), in both themes; the ratios are in `docs/PROJECT_CONTEXT.md` §8. Gold is
never used as text in light mode. WAVE then confirms it: TODO.


## Security testing

Each risk in [`docs/PROJECT_CONTEXT.md` §9](docs/PROJECT_CONTEXT.md#9-security) gets a row here.

| # | Check | How it was tested | Expected result | Result |
|---|-------|-------------------|-----------------|--------|
| X1 | A user can't reach another user's cards | Logged in as A, open `/Cards/Edit/{id}` and post to the study API with a card id that belongs to B | 404, nothing leaks | Not tested yet |
| X2 | Admin pages and self-protection | Open `/Admin` as a normal user; as admin, try to remove your own Admin role | 403; self-action refused | Not tested yet |
| X3 | CSRF protection | Post a form and call the study API without the antiforgery token | 400 | Not tested yet |
| X4 | The server decides | Change the request in DevTools to claim a different answer result, orbit or user id | Ignored; the server's result is used | Not tested yet |
| X5 | Text is never run as code | Create a card with `<img src=x onerror=alert(1)>` and `' OR 1=1 --` as question, answer and option; study it | Shown as plain text everywhere, no script runs, no database error | Not tested yet |
| X6 | Brute-force login | 5 wrong passwords | Locked for 5 minutes | Not tested yet |
| X7 | Weak passwords | Register with a 7-character password | Refused | Not tested yet |
| X8 | Open redirect | In DevTools, change the flag form's hidden `returnUrl` to `https://example.com` (also `//example.com`), then click the flag; the same with `?returnUrl=https://example.com` on login | Language changes, but you stay on the site (start page) | Not tested yet |
| X9 | No secrets in the repo | Search the repo history for passwords and connection strings | Only the LocalDB connection string (no secret) | Not tested yet |
| X10 | Errors don't leak internals | Open a bad id; stop the database | Friendly page with only a request id; no stack trace, query or path | Not tested yet |
| X12 | No known vulnerable dependencies | `dotnet list package --vulnerable --include-transitive` | None | Clean on 2026-12-02; re-run in step 38 |
| X13 | No overposting | Add extra fields (`Box`, `UserId`, `NextReviewDate`) to the card form in DevTools | Ignored | Not tested yet |
| X14 | Hosting stays free | Azure cost analysis and the free-tier checklist in `docs/DEPLOYMENT.md` | 0 kr | Not tested yet |
| X16 | Demo abuse limits | Start 4 demos within an hour | 4th refused | Not tested yet |
| X17 | Trial restrictions on the server | As a demo user, post directly to card create/edit/delete and the Manage pages | 403 | Not tested yet |
| X18 | Reset link is single-use | Use an admin reset link twice; wait until it expires | Second use and expired link fail | Not tested yet |
| – | Security headers and HTTPS | Run the live URL through [HTTP Observatory](https://developer.mozilla.org/en-US/observatory) | HTTP redirects to HTTPS; TODO: target grade | Not tested yet |
| – | No real personal data published | Read the README, seeds, demo cards and screenshots | Only placeholders | Not tested yet |

TODO: findings and what was done about them. A finding that was fixed also goes in
[Fixed bugs](#fixed-bugs).


## Bugs

### Fixed bugs

One entry per bug: what happened, why, and how it was fixed.

- **Both the tick and the cross showed in the study feedback** (step 28a, found by Niclas in the
  browser). `study.js` hid the unused icons with `icon.hidden = true`, but the icons are `<svg>`
  elements, and the `hidden` property only exists on HTML elements: on an SVG element the line
  just added a plain JavaScript property and nothing was hidden. Fixed with
  `toggleAttribute("hidden", …)`, which sets the real attribute (Bootstrap hides `[hidden]` on any
  element).

- **Edit opened the delete dialog** (step 24b, found by Niclas in the browser). The row links
  shared one Razor function that switched the dialog's `data-delete-link` attribute on with `""`
  and off with `null`. Razor leaves out a normal attribute (`class`, `href`) whose value is null,
  but **always writes `data-*` attributes**, so Edit also got `data-delete-link=""` and the script
  (which looks for the attribute) caught its clicks. Confirmed in the C# that Razor generates
  (`EmitCompilerGeneratedFiles`). Fixed by writing the data attributes out on the Delete link only;
  the two links share just their inside (icon, label, hidden question).

- **A pasted question was cut off without a word** (step 23d, found while reviewing 23c). The
  browser's `maxlength` silently drops everything after 300 characters when you paste, so the end
  of a long question could disappear unnoticed (and screen readers never said the limit was
  reached). Fixed with a message under the field at the limit, in an `aria-live` region that is
  read out once.

- **An empty seed setting stopped the app** (step 17, found by a test before commit).
  `[EmailAddress]` on `Seed:AdminEmail` rejects an empty string, so an App Service setting left
  blank would have crashed startup instead of meaning "not set". Fixed by removing the attribute;
  Identity already rejects a badly formatted email when it creates the account.
- **Button text sat at the top of link buttons** (step 20a). `.btn` got `min-height: 44px` (tap
  target), but Bootstrap's `.btn` is `inline-block`, which keeps the text at the top when the box
  is taller than the text; `<button>` centres by itself, `<a class="btn">` doesn't. Fixed with
  `display: inline-flex` + centring on `.btn`.
- **"On this page" highlighted the wrong section** (step 20b). Scrollspy's default counts a
  section as visible in the top 75 % of the screen, so the next section lit up while the one above
  was still being read, and a section's last line at the top edge lit it up when scrolling up.
  Sub-sections nested inside sections also left nothing highlighted after scrolling up past them.
  Fixed with `data-bs-root-margin="-20% 0px -70% 0px"` (a reading band 20–30 % down) and sibling
  sections instead of nested ones.
- **The star in the orbit table sat too low** (step 20b). Bootstrap's Reboot gives inline SVGs
  `vertical-align: middle`, which centres on the lower-case letters. Fixed with
  `vertical-align: -0.175em`.
- **The cookie table was unreadable on phones** (step 20c). The long cookie names don't wrap, so
  the first column took the whole width and the others got a few words per line (or were cut off).
  Fixed with two layouts from one list: the table from 768 px, one card per cookie below.
- **`<code>` text failed contrast in light mode** (step 20c). Bootstrap's pink code colour was
  3.4–3.9:1 on our light backgrounds (AA needs 4.5:1). Fixed by mapping `--bs-code-color` to
  `--orbit-accent` (5.0–6.8:1 in both themes).

### Unfixed bugs

- **"Sources" may never light up in the "On this page" menu** on tall screens (step 20b): at the
  bottom of the page its heading can't scroll up into Scrollspy's reading band. Accepted for now;
  a `min-height` on the last section would fix it at the cost of empty space.
