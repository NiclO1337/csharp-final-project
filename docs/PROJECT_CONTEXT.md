# PROJECT_CONTEXT – Orbit (ASP.NET Core MVC full-stack, .NET 11)

This is the agreed plan for Orbit. It replaces the brief (`Final Project
Proposal.pdf`, kept outside the repo) and the planning notes: everything that
matters is summarised here. Read this before writing code. `CLAUDE.md` is the
short rulebook for *how* we work. This file is *what* we build and *why*.

> **Status (2026-12-11):**
>
> - **Phase 0 done** (2026-12-03): docs, design, scaffold, Identity security,
>   first deploy live (§13).
> - **Phase 1 done** (2026-12-03): all scheduling rules (R1–R13, R15 bonus
>   limit, R20) are pure, unit-tested classes, configured from
>   `appsettings.json` and registered in DI.
> - **Phase 2 done** (2026-12-05, a day ahead of plan): entities and migrations
>   (`AddCards`, `AddReviewLogsAndDailyPlans`, `AddRoles`), roles and admin seed,
>   self-hosted fonts, theme styles, layout, theme toggle, localization (en/sv),
>   Landing, How it works and Privacy pages. 285 tests green.
> - **Phase 3 done** (2026-12-08, on plan): `CardService` (every query filtered by
>   the user's id, X1), card list with search, paging, orbit dots and "next visit",
>   create/edit form with server validation in en/sv (`CardFormViewModel`, X13),
>   `card-form.js` (options, counter, limit message), delete with a dialog (JS) or a
>   confirmation page (no JS), Bootstrap Icons, cards shown as a grid (1–4 columns). In-memory SQLite test database
>   (`Orbit.Tests/TestDatabase.cs`). 351 tests green. Manual checks for phase 3 are
>   listed in `TESTING.md` ("Not tested yet" until Niclas runs them).
> - **Phase 4 done** (2026-12-10, a day ahead of plan): `StudyService` (daily plan with the
>   two-requests race handled, rounds, answers in Today/Extra/Practice, bonus limit, day summary),
>   `Card.LastReviewedAt` as a concurrency token (double submits → 409), the study API
>   (`StudyApiController`, DTOs that never leak the answer, explicit antiforgery on the POST), the
>   study page (`study.js`: typed answers, multiple choice, feedback sentences, orbit path, round
>   complete with no score) and the server-rendered Mission complete page. C# 15 closed hierarchy
>   (`AnswerOutcome`) and ASP.NET Core 11's automatic CSRF middleware are in §11. Navbar: email
>   replaced by an account icon button, full navbar from 992 px; colours adjusted (§16 #70–72).
>   454 tests green at the handoff; after it, 29d (round numbers survive leaving the study page,
>   §16 #77): 472 tests green. Manual checks for phase 4 are in `TESTING.md` ("Not tested yet"
>   until Niclas runs them).
> - **S2 done** (2026-12-11, on plan; taken before phase 5, §16 #75): **Ping** redrawn to the wireframe as
>   `_Ping.cshtml` with three expressions picked by `data-expression`, fixed light-theme colours in both
>   themes (`--orbit-ping-*`), logo + SVG/ICO favicon (S2a-1–3); Ping **speaks the study feedback** in a
>   speech bubble with Next to his left (S2a-4/5, §16 #82–83); **celebrations** (S2b): Ping hops after a
>   right answer, a new star pops with a star burst (`_StarBurst.cshtml`), the round heading pops, "A perfect
>   round!" star turns in with a burst, Ping on the round-complete screen, a flat star ring and a floating
>   satellite on Mission complete; all off or instant under reduced motion. Study changes made during S2:
>   no header during a round (29e), new-star badges ≤ 85 characters (29f), the round's segments fill in on
>   round complete (29g). No .NET 11 features in S2 (§11). **482 tests green** (35 test files). Manual
>   checks: `TESTING.md` "Ping (mascot)" and "Study session" ("Not tested yet" until Niclas runs them).
> - **Next: phase 5, step 30** — `DashboardService` + tests (§12): today's mission and progress (reuse
>   `StudyService`'s plan/progress, R11–R12), the 7-day forecast **capped at the goal** (R17, overdue counted
>   on day 1), the weekly summary Mon–Sun in app days, answered (any source) + mastered (R18, positive only),
>   and the "good day to add cards" hint (R19). Pure parts (forecast capping, week boundaries, the hint) go
>   in `Services/Scheduling/` with table-driven tests; the service only loads data, filtered by the user's
>   id (X1). Nothing to ask before: no package, no migration. Check §16 "Still open" #5 (UTC on read) only if
>   a timestamp ends up shown. Then step 31 (dashboard page + the phase 4 TODOs listed in its row).
> - **Waiting on Niclas:** publish to Azure now that S2 is done, and apply the empty migration
>   `MakeLastReviewedAtConcurrencyToken` there (applied locally 2026-12-10). Manual checks of phases 3–4
>   and S2 in `TESTING.md`. The Privacy page gets no contact section (§16 #76).
>
> Last review: 2026-12-11.

**From the brief:** "Focus on quality instead of too many features. Build a
working and stable MVP. Plan realistic functionality for a 3-week period.
Prioritize core features first."

**The idea:** **Orbit**: *learn it once, keep it for good.* The question it
answers for its user: *"What should I review today so that I don't forget what
I've learned?"* Every card (a **Learn-atunity**) orbits the user. The better
it is known, the wider its orbit and the longer before it comes back, until it
is mastered and becomes a star in the user's **Constellation**.

**How this file is kept up to date**

- The **Status line** above is the handoff to the next chat: it always names
  the exact next step. Update it at the end of every phase (§12).
- Everything here is agreed with Niclas. A new or changed decision goes in as
  **Proposed** until he confirms it.
- A decision made while building is added to §16 with a date **and** worked into
  the sections it changes. It must not live only in the chat or a commit message.
- Open questions stay in §16 "Still open". **Do not invent answers.** Mark
  missing values with `TODO`.
- Sections are referred to as §N, features as M1 / S1 / C1 (§4), rules as R1
  (§5) and security risks as X1 (§9).
- Background research and the simulations behind the scheduling rules are in
  `docs/science-research.md`. The info page text is in
  `docs/info-page-content.md`. The Azure guide is `docs/DEPLOYMENT.md`.
- The Contents list below must match the headings: update it when a section
  is added, renamed or removed.

---

## Contents

- [1. Requirements from the brief (must have)](#1-requirements-from-the-brief-must-have)
- [2. Agreed decisions](#2-agreed-decisions)
- [3. Audience and goals](#3-audience-and-goals)
- [4. Scope tiers](#4-scope-tiers)
  - [Must](#must)
  - [Should: if time allows](#should-if-time-allows)
  - [Could: later phases](#could-later-phases)
  - [Not doing](#not-doing)
- [5. Domain rules](#5-domain-rules)
  - [Vocabulary](#vocabulary)
  - [Rules](#rules)
- [6. Data model](#6-data-model)
- [7. Structure](#7-structure)
  - [Folder structure](#folder-structure)
  - [Where logic lives](#where-logic-lives)
  - [Routes / screens](#routes--screens)
  - [Components / classes (draft)](#components--classes-draft)
- [8. Design](#8-design)
  - [Colours (decided 2026-12-01)](#colours-decided-2026-12-01)
  - [Typography, spacing and shape](#typography-spacing-and-shape)
  - [States and effects](#states-and-effects)
- [9. Security](#9-security)
  - [Known risks and how we prevent them](#known-risks-and-how-we-prevent-them)
  - [Trust boundaries and data](#trust-boundaries-and-data)
  - [Dependencies](#dependencies)
  - [Accepted risks](#accepted-risks)
- [10. Testing plan](#10-testing-plan)
- [11. Packages and scaffolding](#11-packages-and-scaffolding)
  - [New in .NET 11 that we use](#new-in-net-11-that-we-use)
- [12. Build plan (one step = one commit)](#12-build-plan-one-step--one-commit)
  - [Phases](#phases)
  - [Phase 0 – Setup](#phase-0--setup)
  - [Phase 1 – Scheduling logic (test-first, pure)](#phase-1--scheduling-logic-test-first-pure)
  - [Phase 2 – Data and app shell](#phase-2--data-and-app-shell)
  - [Phase 3 – Cards](#phase-3--cards)
  - [Phase 4 – Study](#phase-4--study)
  - [Phase 5 – Dashboard and Constellation](#phase-5--dashboard-and-constellation)
  - [Phase 6 – Admin](#phase-6--admin)
  - [Phase 7 – Polish and ship](#phase-7--polish-and-ship)
  - [Should steps (only when ahead of the plan, in this order: S0, S5, S2, S1, S3, S4)](#should-steps-only-when-ahead-of-the-plan-in-this-order-s0-s5-s2-s1-s3-s4)
  - [Needs from Niclas](#needs-from-niclas)
- [13. Deployment](#13-deployment)
- [14. Accessibility checklist](#14-accessibility-checklist)
- [15. Risks](#15-risks)
- [16. Review decisions and open questions](#16-review-decisions-and-open-questions)
  - [Decided](#decided)
  - [Still open – do not invent answers](#still-open--do-not-invent-answers)
- [17. Definition of done](#17-definition-of-done)
- [18. Later, if there is time](#18-later-if-there-is-time)

---

## 1. Requirements from the brief (must have)

Core requirements ("your project should include most of the following"):

- [ ] Full-stack web application
- [ ] Authentication and authorization
- [ ] Role-based access control, **at least two roles** with different
      permissions and views (→ `User`, `Admin`, `Trial`)
- [ ] Database planning and design: tables, relationships, normalization,
      **ERD/UML diagrams**, SQL database (→ SQL Server)
- [ ] CRUD operations (→ cards, admin user management)
- [ ] API integration (→ our own JSON API endpoints used by the study page, §7)
- [ ] Responsive user interface
- [ ] Register and login functionality
- [ ] Project planning and documentation: weekly goals, daily tasks, feature
      priorities, timeline (→ this file, §12)
- [x] UML or system design diagrams (→ ERD, architecture, sequence and state diagrams in `docs/diagrams/`, step 3)
- [ ] Technical expectations: clean code structure, good UI/UX, responsive,
      Git usage, proper folder organization, basic security awareness
- [ ] Deliverables: source code (GitHub repo), README/documentation, database
      scripts if necessary (EF Core migrations), **project presentation
      (15–20 min)**: goals, features and functionality, technical architecture,
      challenges and solutions, future improvements; project planning document
- [x] Pre-project planning template, due 2026-12-01 (done)
- Optional in the brief: deployment (→ **we do deploy**, Azure free tier),
  payment integration (→ not doing), AI-powered functionality (→ S1, AI answer
  checking, only if time allows).

---

## 2. Agreed decisions

| Topic | Decision | Status |
|-------|----------|--------|
| Repo | Standalone GitHub repo `csharp-final-project`, solution `Orbit.slnx`, all work on `main`, Niclas commits | Agreed |
| Stack | .NET 11 (STS), C# 15, ASP.NET Core 11 MVC with Razor views + API controllers | Agreed |
| Architecture | Simple layered architecture in one MVC project (Controllers → Services → DbContext) + `Orbit.Tests`. No Clean Architecture, no Repository/Unit of Work | Agreed |
| Data | SQL Server via EF Core 11. LocalDB in development, Azure SQL Database (free offer) in production. Migrations are the database scripts | Agreed |
| Auth | ASP.NET Core Identity (default UI, Razor Pages), roles `User`, `Admin` and `Trial`. Anyone can register (no email confirmation); the first admin is seeded from configuration; recruiters can **try the demo** without signing up (M16) | Agreed |
| Styling / UI | Bootstrap 5.3 (from the template) + our own design tokens in `site.css`. Dark and light mode via `data-bs-theme`. Space theme, original satellite mascot as SVG | Agreed |
| Scheduling | Modified Leitner system, 6 orbits (1-3-7-14-30-90 days), auto-archive, fuzz, dynamic daily goal + waiting room (§5) | Agreed |
| Testing | xUnit in `Orbit.Tests`. Scheduling logic test-first. Access-rule integration tests at the end (§10) | Agreed |
| Quality | Nullable on, warnings treated as errors, `dotnet format` with `.editorconfig` | Agreed |
| Deployment | Azure App Service **Free F1** (Windows) + **Azure SQL Database free offer**. Log stream only: no Application Insights, no Log Analytics (§13, `docs/DEPLOYMENT.md`) | Agreed |
| UI language | English (default) and Swedish, flag toggle, culture cookie. First visit follows the browser's language. Dates shown in the user's culture | Agreed |
| Time | Timestamps stored in UTC. App time zone `Europe/Stockholm`, a new day starts at **04:00** | Agreed |
| Docs | README (full template), `TESTING.md`, `readme-assets/` | Agreed |
| Timeline | Start 2026-12-01, **feature freeze Wed 16 Dec**, Thu 17 Dec finishing touches only (README, screenshots, small fixes, presentation), presentation **17 or 18 Dec** (exact date TODO) | Agreed |

**Why a modified Leitner system instead of SM-2 or FSRS.** Research shows that
*spacing* and *testing yourself* matter much more than the exact intervals
(Karpicke & Roediger 2007/2010). Leitner boxes are easy to explain on the info
page and in the presentation, easy to unit-test, and need no self-rating step.
SM-2 needs the user to rate difficulty. FSRS is the state of the art, but its
C# ports are small community packages with unverified .NET 11 support, which is
too risky for a 2.5-week build. Full reasoning and simulations:
`docs/science-research.md`.

**Why a dynamic daily goal + waiting room instead of a review cap.** Each new
card costs about 7–10 reviews over its lifetime, so the *intake of new cards*
drives the workload. A hard cap on reviews makes overdue cards pile up without
end. Gating *new* cards keeps every day near the goal, and the overflow stays
invisible to the user.

**Considered and not chosen**

- **Clean Architecture / Repository + Unit of Work:** too much ceremony for a
  solo 2.5-week project. EF Core's `DbContext` already is a unit of work.
- **React / separate Web API project:** MVC + a few JSON endpoints meets the
  "API integration" requirement with one deployable app.
- **Decks/subjects:** out of scope. Cards are one flat collection per user.
- **SM-2 / FSRS:** see above. SM-2 stays a Could (C4).
- **Endless 60-day orbit / 21-day orbit / hard daily cap:** rejected during
  planning (see `docs/science-research.md`).
- **Linux App Service:** Windows chosen to match the Visual Studio publish flow.
  Linux would work too.
- **Application Insights / Log Analytics:** they cost money. Log stream only.

**Versions checked on 2026-12-01:** .NET 11 was released 2026-11-10 (STS, two
years of support). The project uses `net11.0` and EF Core / Identity packages
`11.0.0`. The November 2026 ASP.NET Core security advisories affect the .NET 11
previews and release candidates, and are fixed in 11.0.0. **Check that the
installed SDK/runtime is the GA build, not an RC** (`dotnet --list-sdks`,
`dotnet --list-runtimes`), and update when 11.0.x patches ship (Patch Tuesday,
the second Tuesday of each month). Bootstrap 5.3.8, xUnit 2.9.3 (from the
templates).

---

## 3. Audience and goals

**Users**

1. **Learner (role `User`)**, from children to adults: "I want to remember
   what I learn (words, facts, definitions) without having to plan when to
   review."
2. **Admin (role `Admin`):** "I want to manage the user accounts: see who's
   registered, lock abusive accounts, remove accounts and appoint other admins."
3. **Visitor trying the demo (role `Trial`)**, e.g. a recruiter: "I want to
   see what this app does in two minutes, without signing up."
4. *(Later, S4)* **Teacher (role `Teacher`):** "I want to give my students
   cards on a schedule."

**Problem:** most of what we learn is forgotten within days. The popular
study habits (re-reading, highlighting, cramming) do little to prevent that.
Self-testing and spacing work, but they require bookkeeping of what to review
when, which nobody does by hand. Existing tools (Anki) can feel complex.

**Goals**

- A logged-in user sees **Today's mission** (how many cards today) on the
  dashboard **without scrolling** on a 375 px wide phone.
- Answering a multiple-choice card takes **one tap**. A typed card takes **typing
  + Enter**. Feedback (correct/wrong + the right answer) appears **within 1
  second** on the deployed site, once it is awake.
- Creating a card takes **one form**, and it is ready to study the same day,
  if there is room under the goal.
- A day's list **never exceeds the daily goal**, and the user **never sees**
  backlog, overdue or waiting-room counts.
- The whole app works in **English and Swedish**, in **dark and light mode**,
  with **keyboard only**.
- Hosting costs **0 kr**.

---

## 4. Scope tiers

Build order: every Must first, then Should. *Could* is optional.

### Must

| # | Feature |
|---|---------|
| M1 | **Register, log in, log out** with ASP.NET Core Identity. **No email confirmation** (registration as easy as possible). Login, Register, Logout and Reset password are scaffolded and translated (English + Swedish); the other Identity pages stay English (C9) |
| M2 | **Roles** `User`, `Admin` and `Trial` (M16). New accounts get `User`. The first admin is seeded from configuration (§13). Admin pages are only reachable with the `Admin` role |
| M3 | **Card CRUD**: a user creates, lists (with **search** and paging), edits and deletes their own cards. Two types: **typed answer** and **multiple choice** (one correct answer + 1–5 wrong options). New cards go into the waiting room (R10) |
| M4 | **Scheduler**: the modified Leitner rules R1–R8 (orbits, wrong → down one orbit and back tomorrow, relearning, auto-archive, fuzz) |
| M5 | **Today's mission**: dynamic daily goal (R9), waiting room and daily plan (R10–R12), priority order (R13), invisible rollover (R14) |
| M6 | **Study session**: cards served in **rounds of 5** (a remainder of 1–2 cards joins the last round, R12) through the JSON API (§7). The user answers, sees correct/wrong and the right answer, then "Next 5" or "Stop for now". After the goal: **bonus round** (R15), **practise your stars** (R16, only if there are mastered cards) or done |
| M7 | **Dashboard**: Today's mission + progress, "Start", 7-day forecast (R17), weekly summary (R18), "good day to add cards" hint (R19), links to cards, Constellation and info page |
| M8 | **Constellation** (archive): list of mastered cards (with search), practice them freely (no schedule change), **re-activate** a card (R7) |
| M9 | **Info page** ("How it works"): the science, how cards travel, the daily goal and waiting room, tips with numbers, pros/cons, sources. Public. Text from `docs/info-page-content.md` |
| M10 | **Admin dashboard**: list and search users (email, role, locked?, number of cards), lock/unlock, delete (with their cards), give/remove `Admin` (never on yourself), and **create a password reset link** for a user who has forgotten their password (R29) |
| M11 | **English + Swedish**: all our UI text from `.resx`, flag toggle, culture cookie, browser language on first visit |
| M12 | **Dark and light mode**: toggle, saved in `localStorage`, follows `prefers-color-scheme` on first visit. Neither mode too dark nor too bright |
| M13 | **Responsive and accessible** at 375 / 768 / 1024 / 1440 px (§14) |
| M14 | **Deployed** on Azure free tier (§13) |
| M15 | **Docs**: README (full template), `TESTING.md`, ERD + architecture diagram, presentation |
| M16 | **Try the demo**: a "Try the demo" button on the landing page creates a temporary personal demo account (role `Trial`) filled with pre-made demo cards and a realistic history, and logs the visitor straight in. A demo banner on every page. Trial users can study, practise, use the Constellation and see the dashboard, but **can't create, edit or delete cards or change the account**. Demo accounts are deleted after 24 hours or at logout. Abuse protection: rate limit per visitor + a cap on active demo accounts (R25–R27). The README says "Click *Try the demo*, no sign-up needed" |

### Should: if time allows

| # | Feature |
|---|---------|
| S0 | **Smart answer check without AI** (R24): typo tolerance by answer length, squashing repeated letters, "Almost! Watch the spelling: …" feedback, a per-card **exact spelling** setting (new `Card.ExactSpelling` column). First in the Should order |
| S5 | **"Forgot password?" by email**: Identity's built-in Forgot/Reset password pages + an `IEmailSender` that sends through a free SMTP provider (Brevo or Mailjet free tier; key in App Service settings), from an address on `niclashugdahl.dev` authenticated with SPF/DKIM/DMARC records in Cloudflare. Second in the Should order |
| S1 | **AI answer checking** for typed answers: accepts typos and different wording ("Ofc the SUUUUN!" = "the sun"). Spelling cards (a per-card flag) stay exact. External AI API, key in App Service settings. *(This would also add an external API to the "API integration" requirement.)* |
| S2 | **Celebrations + mascot**: animated satellite SVG with expressions (happy, encouraging, celebrating); small effects per correct answer, per round and at the daily goal; off with `prefers-reduced-motion`. *(Basic correct/wrong feedback is part of M6.)* |
| S3 | **Matching game card type** (pairs, e.g. English ↔ German) |
| S4 | **Teacher role + lesson plans**: a teacher creates student accounts and plans that drop cards into students' waiting rooms on chosen days |

### Could: later phases

C1 Tutorial cards for new users · C2 Pre-made categories (geography, spelling…)
· C3 Cap the goal by how much the user actually completes (e.g. 1.25 × recent
daily average) · C4 SM-2 scheduler as a second `ISpacedRepetitionScheduler` ·
C5 180-day orbit before archiving (config only) · C6 Per-user time zone (browser
time zone in a cookie) · C7 Forum + `Moderator` role · C8 Swedish card name
other than "Learn-atunities" · C9 Translate the remaining Identity pages (Manage etc.) ·
C11 Keep `orbit.niclashugdahl.dev` in the address bar with a Cloudflare Worker reverse proxy (free Workers plan) instead of a redirect · C10 Let the daily goal also count already scheduled load ("R9b": max(10 × addRate,
average due over the next 7 days + overdue ÷ 7)); simulation: shortens the backlog after a
big one-time import from ~37 to ~26 days

### Not doing

- **Decks/subjects:** keep it simple: add a card, review it, done.
- **Streaks, push notifications, backlog counters:** stressful; we want a
  no-stress experience.
- **Reviewing cards early** (pulling tomorrow's reviews forward): easier
  retrieval = less learning, and it empties the coming days.
- **Payments:** optional in the brief, not relevant.
- **Clippy or any existing character:** copyrighted. We draw our own mascot.
- **Email sending** (confirmation, password reset by email): no email service
  on the free tier. Registration therefore has no email confirmation (§16 #20).

---

## 5. Domain rules

### Vocabulary

| Term | Meaning |
|------|---------|
| **Learn-atunity** | A card: a question and its answer (UI name, the same in English and Swedish for now). In code: `Card` |
| **Card type** | `TypedAnswer` (the user types the answer) or `MultipleChoice` (the user picks one option) |
| **Orbit** | The card's Leitner box, 0–5. Shown to users as 1–6 with space names. In code: `Box` |
| Orbit names | 0 Launch Pad (1 day) · 1 Low Orbit (3 days) · 2 High Orbit (1 week) · 3 The Moon (2 weeks) · 4 Mars (1 month) · 5 Jupiter (3 months). The names stay **English in both languages**; "orbit" (omloppsbana) and the intervals are translated (§16 #54) |
| **Mastered** | Answered correctly in orbit 5 → automatically archived; it becomes a star |
| **Constellation** | The archive of mastered cards |
| **Waiting room** | Cards that exist but are not scheduled yet (`NextReviewDate` is null). Never shown as a count |
| **App day** | A calendar date in `Europe/Stockholm` that starts at **04:00**. "Today" always means the app day |
| **Due** | An active (not archived) card with `NextReviewDate` ≤ today |
| **Relearning** | A card that was answered wrong and comes back tomorrow for a retry |
| **Today's mission** | The daily goal: how many cards to do today (10–50, multiple of 5) |
| **Daily plan** | The goal and the new cards introduced, fixed when the user first opens the study page or dashboard on an app day |
| **Add rate** | Cards added in the last 14 app days ÷ 14 |
| **Round** | Up to 5 cards served together |
| **Bonus round** | A round after the goal is reached (R15) |
| **Free practice** | Answering mastered (archived) cards for fun; changes nothing (R16) |
| **Fuzz** | Random ±10% on intervals of 7 days or more, to spread out clumps |
| **Demo account** | A temporary account with the `Trial` role, created by "Try the demo", filled with demo cards. Deleted after 24 h or at logout |

### Rules

| # | Rule |
|---|------|
| R1 | **Intervals.** Orbit → days until the next review after a correct answer: 0 → 1, 1 → 3, 2 → 7, 3 → 14, 4 → 30, 5 → 90. Values come from configuration (`Scheduler:IntervalsInDays`), not code |
| R2 | **Correct, normal review:** the card moves up one orbit, and `NextReviewDate` = today + the new orbit's interval (with fuzz). *Example:* orbit 1 → correct on 4 Dec → orbit 2, due 11 Dec (7 days; 7 × 0.9–1.1 gives 6–8 days with fuzz) |
| R3 | **Correct in orbit 5 (normal review):** the card is **archived** (`IsArchived = true`, `ArchivedAt` = now). It leaves Today's list. *Example:* orbit 5 card answered correctly on 1 Mar → mastered |
| R4 | **Wrong answer (normal review):** show the correct answer. The card moves **down one orbit** (never below 0), `IsRelearning = true`, due **tomorrow**. *Example:* orbit 4 card wrong on 10 Dec → orbit 3, relearning, due 11 Dec |
| R5 | **Correct while relearning:** the card **stays** in its (already lowered) orbit, `IsRelearning = false`, due = today + that orbit's interval. *Example:* orbit 3 relearning, correct on 11 Dec → orbit 3, due 25 Dec (±fuzz) |
| R6 | **Wrong while relearning:** down one more orbit, still relearning, due tomorrow |
| R7 | **Re-activate** (from the Constellation): `IsArchived = false`, orbit **2**, `IsRelearning = true`, due **tomorrow** → after a correct answer it waits 7 days. Reason: relearning is faster than first-time learning ("savings") |
| R8 | **Fuzz:** for intervals ≥ 7 days, interval × a random factor in [0.9, 1.1], rounded to whole days (midpoint away from zero). Intervals of 1 and 3 days are never fuzzed. The random source is injected, so tests are deterministic. *Example:* 30 × 0.93 = 27.9 → 28 days |
| R9 | **Daily goal** = clamp(5 × round(2 × addRate), **10**, **50**), where addRate = cards *added* in the last 14 app days ÷ 14 (always divide by 14). Cards added = created by the user (later also teacher-assigned or from a category). *Examples:* 3 cards in 14 days → 0.21 → 5 × 0 = 0 → **10**; 24 cards → 1.71 → 5 × 3 = **15**; 42 cards → 3.0 → **30**; 140 cards → 10 → 100 → **50** |
| R10 | **New cards start in the waiting room** (`NextReviewDate` null, orbit 0). They're introduced only by the daily plan (R11) or a bonus round (R15), oldest first |
| R11 | **Daily plan:** the first time a user opens the dashboard or the study page on an app day, the app computes the goal (R9) and `due` (count of due cards), and introduces `min(waiting, max(0, goal − due))` new cards: orbit 0, due **today**, `IntroducedAt` = now. The goal and count are stored in a `DailyPlan` (one per user and app day), so they don't change during the day |
| R12 | **Remaining today** = min(goal − answered today in Today mode, number of due cards). The mission is complete when it reaches 0. **Round size:** 5, but if 7 or fewer cards remain, they all come in one round (no tiny last round of 1–2). *Examples:* remaining 7 → one round of 7; 12 → 5, then 7; 15 → 5, 5, 5. The same applies to bonus rounds. Rounds only batch the cards; they don't affect the goal or progress. **Round numbers** (§16 #77) follow from the mission's size, whose rounds this rule fixes (15 → 5, 5, 5; 12 → 5, 7), and the cards answered today: a round left halfway (the page was closed) is **finished first**, so "Round 2 · card 3 of 5" is the same after a break. Nothing is stored. Bonus rounds and practice have no fixed size and show no round number |
| R13 | **Priority order** for Today's rounds: relearning first → lowest orbit → oldest `NextReviewDate` → lowest `Id` |
| R14 | **Invisible rollover:** due cards that don't fit under the goal simply stay due and are first in line tomorrow. No count of them is ever shown |
| R15 | **Bonus round** (only after the mission is complete): the next 5 from (1) due cards left over (R14), then (2) new cards from the waiting room. Bonus cards follow the normal rules R2–R6 (logged as source `Extra`). **Limit on new cards in bonus rounds** = 5 × floor(goal ÷ 10), at least 5 → goal 10: 5 · 20: 10 · 30: 15 · 50: 25 per day. When nothing is left, the button becomes "Add new cards". Leftover reviews come first so the backlog shrinks before it grows |
| R16 | **Free practice is for mastered cards only:** 10 random cards from the Constellation (archived; `Scheduler:PracticeRoundSize`). Answers are checked and logged (source `Practice`) but **never change** anything. Cards still in orbit can **not** be practised outside their schedule: an early review makes the next scheduled review too easy (less learning) and could push the card to a wider orbit before it has really proven itself at that gap. "Doing more" = bonus rounds (R15) |
| R17 | **Forecast:** for each of the next 7 app days, the number of active cards with `NextReviewDate` on that day (overdue ones counted on day 1), **shown capped at the goal**, so a backlog is never visible |
| R18 | **Weekly summary:** cards answered (any source) and cards mastered during the current week (Mon–Sun, app days). Positive only: no "missed" days |
| R19 | **"Good day to add cards"** is shown when the waiting room is empty and each of the next 3 forecast days is below the goal |
| R20 | **Answer check (MVP):** trim, collapse whitespace, ignore case, ignore leading/trailing punctuation `. , ! ? ; : " '` and the typographic quotes `“ ” ‘ ’` (§16 #50), compose Unicode so "a" + a combining ring = "å" (NFC, §16 #49), then compare exactly. Letters with diacritics are **different** (å ≠ a, because Swedish words depend on it). Multiple choice: the chosen option text must equal the card's answer. **An empty (or whitespace-only) answer is not accepted:** the submit button stays disabled and the server rejects it with a validation error (400) without logging it or changing the card, so an accidental Enter costs nothing. *Examples:* "The sun" vs "the SUN!" → correct; "Ofc the SUUUUN!" → wrong (that's what S1 fixes); "far" vs "får" → wrong |
| R21 | **The server decides** correctness, orbits, dates and goals. The client only sends the card id, the mode and the answer text |
| R22 | **Editing a card** (question, answer, options) keeps its orbit and dates. The card type can't be changed after creation. **Deleting** a card removes it and its review history permanently (after confirmation) |
| R23 | **Gentle catch-up nudge:** when the mission is complete and due cards are still left over (R14), the completion screen says, without any number: *"A few cards are still waiting for you. A bonus round would help you catch up."* (Bonus rounds serve leftovers first, R15.) |
| R24 | **Smart answer check (S0, no AI):** after R20 normalization, squash runs of **3+ identical letters** to one ("SUUUUN" → "sun") in both strings, then compare with the Damerau-Levenshtein distance (one edit = a wrong, missing, extra or swapped letter). Allowed edits by the length of the expected answer: **≤ 4 letters → 0**, **5–9 → 1**, **≥ 10 → 2**. Answers containing digits, and cards with **exact spelling** on, are always exact. Result: *Correct*, *Almost* (counts as correct; feedback shows the right spelling) or *Wrong*. *Examples* ("the sun"): "teh sun" → Almost; "the SUUUUN" → Correct; "the moon" → Wrong; "cat" vs "car" → Wrong. Extra words ("That would be: the sun!") stay Wrong without AI (S1) |
| R25 | **Demo account lifecycle:** "Try the demo" (POST, antiforgery) creates a user `demo-<random>@demo.orbit.invalid` with a random password nobody sees, role `Trial`, a `DemoAccount` row (created time), demo cards and history (R26), then signs the visitor in with a **persistent** cookie that expires when the demo does (created time + 24 h, no sliding renewal), so closing the tab or browser doesn't lose the demo (R28). **Logout deletes the demo account immediately** (after a confirm: "Logging out ends your demo"). Every time a new demo starts, demo accounts **older than 24 hours** are deleted first (lazy cleanup: no timers, so the database can still auto-pause) |
| R26 | **Demo content:** cards come from a data file per language (`Data/Seed/demo-cards.en.json`, `.sv.json`; the current UI language is used). About 30 cards (space facts + "how Orbit works" tips), mixed typed/multiple choice. Created relative to **today**: some due today (a full first round), some in every orbit with future dates, 3–4 already mastered stars, `CreatedAt` spread over the last 3 weeks (so the goal is 15) and answer history earlier this week, so the dashboard looks alive straight away |
| R27 | **Demo abuse limits** (configurable, `Demo` section): max **3 demo starts per visitor (IP) per hour** (ASP.NET Core's built-in rate limiter; the client IP comes from App Service's forwarded headers) and max **50 active demo accounts**. If the cap is reached after cleanup, the **oldest** demo account is deleted to make room. A blocked visitor sees a friendly "Please try again in a while" page |
| R28 | **Resuming a demo:** while the demo cookie is valid, visiting the site (or clicking "Try the demo" again) goes straight to the visitor's existing demo dashboard; no new account is created. If the demo account no longer exists (cleaned up after 24 h, or the cap removed it), the visitor is signed out and sees a friendly *"Your demo has ended"* page with a "Start a new demo" button. The cookie is strictly necessary for login, so no consent banner is needed; the privacy page lists it |
| R29 | **Admin password reset link** (instead of a fixed default password, which would be public in this repo): on a user's row the admin clicks "Create reset link". The app generates an Identity password-reset token and shows the link **once** to the admin, who sends it to the user (e.g. replying to the user's email). The user opens it and picks a new password on the Reset password page. The link expires (Identity's default token lifetime, 1 day) and stops working once used (the security stamp changes). Not for demo accounts or the admin's own account. The action is logged (who, for whom, when), never the link itself |

**Edge cases**

- A user who never opens the app on some days: nothing happens on those days.
  The next daily plan counts everything due, and rollover handles the rest.
- If the goal is 10 but only 7 cards are due and the waiting room is empty →
  remaining = 7, so the last round has 2 cards. That's fine.
- A card created today goes to the waiting room. It's introduced today only if
  today's plan has room. *If the plan was already made today*, the user can
  still reach it through a bonus round once the mission is complete.
- Answering a due card a few days late: the next interval counts from the day
  it was actually answered (today), not from the original due date.
- Daylight saving time: the app-day calculation must work across the
  Stockholm DST changes (tested in §10).
- **Many cards earlier, none added in the last 14 days:** addRate = 0 → goal =
  **10** (the minimum), and no new cards are introduced while reviews fill the
  goal. The older cards still come back on schedule; on days with more than 10
  due, the rest rolls over (R14), the catch-up nudge appears (R23) and bonus
  rounds serve leftovers first (R15). Simulations: after a stop the leftovers
  stay small and clear by themselves; only a big one-time import (150 cards in a
  day) takes ~5 weeks to settle. C10 (goal also counts scheduled load) would
  shorten that.

---

## 6. Data model

```
IdentityUser (ASP.NET Core Identity, unchanged)              AspNetUsers
  Id, Email, UserName, PasswordHash, LockoutEnd, ...         (+ AspNetRoles, AspNetUserRoles: "User", "Admin")

Card                                                          Cards
  Id               int, PK
  UserId           string, FK → AspNetUsers.Id, required, cascade delete
  Type             CardType (int): TypedAnswer = 0, MultipleChoice = 1
  Question         nvarchar(300), required
  Answer           nvarchar(150), required        ← the correct answer (MC: the correct option)
  Box              int, 0–5 (orbit)
  IsRelearning     bool
  NextReviewDate   date (DateOnly), nullable      ← null = in the waiting room
  CreatedAt        datetime2 (UTC)
  IntroducedAt     datetime2 (UTC), nullable
  LastReviewedAt   datetime2 (UTC), nullable      ← concurrency token: a double submit can't answer a card twice (§16 #66)
  IsArchived       bool
  ArchivedAt       datetime2 (UTC), nullable
  Index (UserId, IsArchived, NextReviewDate)

CardOption  (the WRONG options of a multiple-choice card)    CardOptions
  Id               int, PK
  CardId           int, FK → Cards.Id, cascade delete
  Text             nvarchar(150), required
  SortOrder        int

ReviewLog  (one row per answer)                               ReviewLogs
  Id               int, PK
  CardId           int, FK → Cards.Id, cascade delete
  AnsweredAt       datetime2 (UTC)
  AppDate          date (DateOnly)                ← the app day it counted for (see below)
  WasCorrect       bool
  BoxBefore        int
  BoxAfter         int
  Source           ReviewSource (int): Today = 0, Extra = 1, Practice = 2
  Index (CardId), (AppDate)

DailyPlan  (one per user and app day)                         DailyPlans
  Id                    int, PK
  UserId                string, FK → AspNetUsers.Id, cascade delete
  AppDate               date (DateOnly)
  Goal                  int, 10–50
  NewCardsIntroduced    int
  ExtraNewIntroduced    int                       ← counts toward the bonus limit (R15)
  Unique index (UserId, AppDate)

DemoAccount  (marks a temporary demo user, M16)               DemoAccounts
  UserId                string, PK + FK → AspNetUsers.Id, cascade delete
  CreatedAt             datetime2 (UTC)              ← for the 24-hour cleanup (R25)
  Index (CreatedAt)

(S0 adds Card.ExactSpelling bool, default false.)

Relations: User 1–* Card · Card 1–* CardOption · Card 1–* ReviewLog · User 1–* DailyPlan · User 1–0..1 DemoAccount
```

- **Stored:** only what is listed above. **Derived values are calculated, never
  stored:** daily goal (stored only as the day's snapshot in `DailyPlan`),
  add rate, remaining today, "answered today", forecast, weekly summary, orbit
  names, user's card counts in the admin list.
- `ReviewLog.AppDate` is a **snapshot** of which app day the answer counted for,
  stored so "answered today" is a simple query without time-zone math in SQL.
  It is never recalculated.
- `ReviewLog` has no `UserId`. The user is found through `Card`, which avoids
  SQL Server's "multiple cascade paths" error and keeps the model normalized.
- `UserId` is never accepted from a request. It always comes from the logged-in
  user.

**Validation** (server-side; the same rules in the UI for convenience)

| Field | Rule | Error (localized) |
|-------|------|-------------------|
| Question | required (only spaces = empty), at most 300 characters as typed; trimmed when saved | "Write a question." / "The question can be at most 300 characters." |
| Answer | required (only spaces = empty), at most 150 characters as typed; trimmed when saved | "Write the answer." / "The answer can be at most 150 characters." |
| Options (MC) | 1–5 filled-in wrong options (empty fields are skipped), each at most 150 chars; no duplicates and none equal to the answer (letter case and spaces around ignored). Each problem marks its own field | "Add at least one wrong option." · "A wrong option can't be the same as the answer." · "This wrong option is already in the list." · "A wrong option can be at most 150 characters." |
| Options (typed answer) | ignored and dropped (the user may have filled some in before switching type) | — |
| Type | must be a defined `CardType`; can't change on edit | — |
| Answer (study) | required (not empty/whitespace), max 300 chars. More than a stored answer (150) on purpose: the text is only compared, never stored, so the limit just stops huge input; it leaves room for extra spaces/punctuation (R20) and for whole sentences with the AI check (S1) (confirmed by Niclas 2026-12-09) | "Write an answer first." (not counted) |
| Mode (API) | `today`, `extra` or `practice` (practice = archived cards only) | 400 Bad Request |

**Who can do what**

| Action | User | Admin | Trial (demo) | Not logged in |
|--------|------|-------|--------------|---------------|
| See landing page, info page, privacy page | ✔ | ✔ | ✔ | ✔ |
| Register / log in / **Try the demo** | — | — | — | ✔ |
| List own cards | ✔ | ✔ | ✔ (read-only) | ✘ |
| Create, edit, delete cards | own cards only | own cards only | ✘ | ✘ |
| Study, bonus round, practice, Constellation, re-activate | own cards only | own cards only | own demo cards | ✘ |
| Dashboard | own data | own data | own demo data | ✘ |
| Admin dashboard: list/search users, lock/unlock, delete user | ✘ | ✔ (not themselves) | ✘ | ✘ |
| Give/remove the `Admin` role | ✘ | ✔ (never their own) | ✘ | ✘ |
| Change email/password, delete own account (Identity Manage pages) | ✔ | ✔ | ✘ | ✘ |
| Read another user's cards | ✘ | ✘ (counts only, privacy) | ✘ | ✘ |

---

## 7. Structure

### Folder structure

```
csharp-final-project/                (repo root)
  CLAUDE.md  README.md  TESTING.md  LICENSE  .gitignore  .editorconfig
  Orbit.slnx
  docs/            PROJECT_CONTEXT.md, science-research.md, info-page-content.md,
                   DEPLOYMENT.md, diagrams/ (ERD, architecture)
  readme-assets/   wireframes/, screenshots/
  Orbit/                             ASP.NET Core MVC project
    Areas/Identity/                  Identity UI (scaffolded pages only where we customize them)
    AppCultures.cs, SharedResource.cs  supported UI languages; marker type for the shared .resx texts
    Controllers/                     MVC controllers, thin
    Controllers/Api/                 JSON endpoints for fetch(), thin
    Services/                        application services (use DbContext, IClock)
    Services/Scheduling/             PURE logic: scheduler, fuzz, goal, planning, ordering, answer check
    Data/                            ApplicationDbContext, Migrations/, Seed/
    Models/                          entities + enums
    ViewModels/                      view models and API DTOs
    Options/                         SchedulerOptions, TimeOptions, SeedOptions (bound from appsettings)
    Resources/                       .resx (en default, sv)
    TagHelpers/                      small view helpers (NavLinkTagHelper marks the current page)
    Views/                           Razor views
    wwwroot/                         css/site.css (tokens), js/ (study.js, theme.js), lib/; Ping is an inline SVG partial (`Views/Shared/_Ping.cshtml`) so it follows the theme tokens
  Orbit.Tests/                       xUnit, mirrors Orbit/ folders
```

### Where logic lives

- `Services/Scheduling/`: pure rules and calculations (R1–R20). No UI, no
  database, no I/O, **no clock** (today is passed in), **no hidden randomness**
  (the fuzz factor or a random source is passed in). Heavily unit-tested.
- `Services/` + `Data/`: database (EF Core), Identity, orchestration, the
  clock (`IClock` on `TimeProvider`).
- `Views/`, `wwwroot/js/`: show data and collect input. **No business logic.**
  The browser never decides orbits, dates, correctness or goals (R21).
- *Accepted shortcut (step 20b):* `HowItWorksController` reads `DailyGoalCalculator`
  (Services/Scheduling) directly to compute the bonus example on the info page. It only
  reads a pure rule, nothing points backwards, and the alternative would copy the formula.
- `Controllers/`: authorize, validate the input model, call one service, return
  a view or JSON. Thin.

### Routes / screens

| Route | What it shows | Who can open it |
|-------|---------------|-----------------|
| `/` | Landing page: what Orbit is, register/login buttons. Logged-in users are redirected to `/Dashboard` | Everyone |
| `/HowItWorks` | Info page (M9) | Everyone |
| `/Home/Privacy` | What we store and why (email + cards only) | Everyone |
| `/Identity/Account/Register`, `/Login`, `/Logout`, `/Manage` | Identity UI. `/Manage/*` is blocked for `Trial` | Everyone / logged in |
| `/Dashboard` | Today's mission, progress, Start, forecast, weekly summary, hint, links | User, Admin, Trial |
| `/Study?mode=today\|extra\|practice` | Study page; rounds of 5 via the API | User, Admin, Trial |
| `/Study/Complete` | Mission complete: today's summary, new stars, nudge, the bonus / practice / done choices (redirects to `/Study` while the mission isn't complete) | User, Admin, Trial |
| `/Cards` | Own cards: search, paging, edit/delete buttons, "New card" (read-only for Trial) | User, Admin, Trial |
| `/Cards/Create`, `/Cards/Edit/{id}` | Card form (type, question, answer, options) | Owner (not Trial) |
| `/Cards/Delete/{id}` | GET: "Delete card?" confirmation page. POST (its button): deletes the card | Owner (not Trial, step 34c) |
| `/Constellation` | Mastered cards with search, "Practice" and "Re-activate" | User, Admin, Trial |
| `/Admin` | User list with search and actions | Admin |
| `/Demo/Start` (POST) | Creates a demo account (R25–R27) and signs in; rate limited | Not logged in |
| `/Culture/Set` (POST) | Sets the culture cookie, redirects to a **local** `returnUrl` only | Everyone |
| `GET /api/study/round?mode=…` | Up to 5 (7) cards: id, type, orbit, question, shuffled options for MC (never the answer) + progress; in today's mission also `roundNumber`, `firstCardNumber`, `roundSize` (§16 #77) | User, Admin (own cards) |
| `POST /api/study/answer` | `{ cardId, mode, answer }` → `{ correct, correctAnswer, orbit, nextReviewDate?, newlyMastered, progress }` | User, Admin (own cards), antiforgery |

### Components / classes (draft)

- `Services/Scheduling/CardSchedule`: record with the scheduling fields of a card (`Box`, `IsRelearning`, `NextReviewDate`, `IsArchived`).
- `Services/Scheduling/LeitnerScheduler`: `ApplyAnswer(schedule, isCorrect, today, fuzzFactor)` (R2–R6, R8) and `Reactivate(schedule, today)` (R7); returns a new `CardSchedule`, never changes the input. It does **not** check that the card is due, and it has no clock, so `StudyService` must: only answer cards that are due in that mode (R16, 404 otherwise), copy the result onto the `Card` entity, and set the timestamps from `IClock.UtcNow` (`LastReviewedAt`; `ArchivedAt` when `IsArchived` turns true; `IntroducedAt` when a card leaves the waiting room). An archived card throws, so practice (R16) must never call it.
- `Services/Scheduling/IntervalFuzzer`: R8. `Fuzz(interval, factor)` and `FactorFrom(randomValue)` (0 → 0.9, 1 → 1.1).
- `Services/Scheduling/DailyGoalCalculator`: R9 and the bonus limit (R15).
- `Services/Scheduling/DailyPlanner`: R11 (how many new cards to introduce). Static, no settings.
- `Services/Scheduling/ReviewQueue`: R12 remaining count, round size and the position in today's mission (`PositionInMission` → `RoundPosition`, §16 #77), R13 ordering (on `DueCard`: id, box, relearning, due date; the service loads these few columns and picks a round in memory).
- `Services/Scheduling/AnswerChecker`: R20 (with §16 #49–50). `IsCorrectTyped` normalizes; `IsCorrectChoice` compares exactly. An empty answer **throws** (`ArgumentException`), so the API must reject it with 400 first (model validation) and never pass it on. S0 (R24) will change the `bool` result to Correct / Almost / Wrong.
- `Services/Scheduling/AppDay`: converts a UTC instant to an app day (time zone + 04:00), and an app day to the instant it starts (`StartInstant`).
- `AppCultures`: the supported UI languages, the flag's target language, the language cookie's lifetime.
- `TagHelpers/NavLinkTagHelper`: `orbit-nav-link` on a navbar link adds `aria-current="page"` + the dark pill on the current page.
- `ViewModels/OrbitInterval`: a number of days in words (1 day, 2 weeks, 3 months, 1 year); `LandingViewModel`, `HowItWorksViewModel`, `PrivacyViewModel` give the public pages every number from the settings.
- `Services/IClock` / `AppClock`: `UtcNow`, `Today` (app day) and `StartOf(appDay)` (the UTC instant an app day starts, for comparing stored timestamps with app days) from `TimeProvider` + `TimeOptions`.
- `Services/IRandomSource`: a random number in [0, 1) (`Random.Shared`); `IntervalFuzzer.FactorFrom` turns it into the fuzz factor. A fake in tests (`Orbit.Tests/FixedRandomSource`).
- `Services/RandomSourceExtensions.Shuffle`: a shuffled copy of a list (Fisher–Yates) using `IRandomSource`: the practice round (R16), later the multiple-choice options (step 27).
- `Services/SchedulingServiceCollectionExtensions.AddScheduling`: binds and validates `SchedulerOptions` at startup and registers `IntervalFuzzer`, `LeitnerScheduler`, `DailyGoalCalculator` and `ReviewQueue` as singletons built from the settings (the pure classes never see `IOptions`).
- `Options/TimeOptions`, `Options/SchedulerOptions`: settings as `int?` + `[Required]` + `[Range]`, so a missing value stops the app at startup instead of becoming 0; rules involving several settings in `IValidatableObject.Validate`.
- `Controllers/CardsController`: the card pages; the user id comes from `UserManager.GetUserId(User)`.
- `ViewModels/CardListViewModel`, `CardListItem`, `NextVisit`: the card list, and when each card comes back in words (overdue shows as "Today").
- `ViewModels/CardFormViewModel`: the card form and its §6 rules; `ToInput()` trims and maps it to `CardInput`.
- `Services/CardService`: CRUD for the current user's cards (ownership enforced in every query). Input: `CardInput` (question, answer, wrong options); list result: `CardPage` (cards, page, total pages).
- `Services/StudyService`: daily plan (`GetOrCreatePlanAsync`), next round of today's mission (`GetTodayRoundAsync` → `StudyRound(Cards, StudyProgress)`; `StudyProgress(Goal, AnsweredToday, Remaining)` with `IsMissionComplete`), answers in Today mode (`SubmitTodayAnswerAsync` → `AnswerOutcome`), bonus rounds (`GetExtraRoundAsync`, `SubmitExtraAnswerAsync`; R15), free practice (`GetPracticeRoundAsync`, `SubmitPracticeAnswerAsync`; R16).
- `ViewModels/MissionCompleteViewModel`: the Mission complete page (`DaySummary` + the numbers from the settings; picks the singular/plural/none sentences).
- `Services/DaySummary`: today for the Mission complete page (answered, moved out, new stars, leftovers, bonus cards, stars), from `StudyService.GetDaySummaryAsync`.
- `Services/AnswerOutcome`: C# 15 closed record: `Answered` (the result + progress) / `CardNotFound` (404) / `MissionComplete` (409) / `MissionNotComplete` (409, bonus before the mission) / `AlreadyAnswered` (409) / `Practiced` (the result of a practice answer: correct? + the correct answer).
- `Services/DashboardService`: mission, forecast, weekly summary, hint.
- `Services/ConstellationService`: archived list, re-activate.
- `Services/AdminUserService`: user list, lock/unlock, delete, role toggle.
- `Services/DemoAccountService`: creates a demo account with content relative to today (R25–R26), cleanup and cap (R27).
- Authorization policies: `CanEditCards` (User or Admin) and `CanManageAccount` (not Trial), applied to card actions and the Identity `Manage` folder.
- `Data/Configurations/RoleConfiguration`: the three roles as `HasData` (fixed ids), so a migration creates them (§16 #51).
- `Data/Seed/IdentitySeeder`: creates the first admin (roles `User` + `Admin`) from the `Seed` settings at startup; does nothing (no database call) when they are not set, and never promotes an account that already exists (X19).
- `Data/UserManagerExtensions.CreateWithRolesAsync`: creates a user and adds the roles; deletes the user again if the roles fail, so no account is left without a role. Used by Register, the seeder and later the demo accounts.
- `Controllers/Api/StudyApiController`: the two study endpoints (`GET api/study/round?mode=`, `POST api/study/answer`); maps `AnswerOutcome` to 200 / 404 / 409.
- `ViewModels/StudyModes` (the three mode words), `AnswerRequest` (the POST body), `StudyCardResponse` / `StudyRoundResponse` / `AnswerResponse` (the JSON; never the answer before it is answered).
- `Controllers/StudyController` + `ViewModels/StudyPageViewModel`: the study page shell (`/Study?mode=`); the page carries the mode, the API addresses, the antiforgery token, the translated texts and each orbit's name and interval.
- `wwwroot/js/study.js`: fetches rounds, shows cards, posts answers, renders feedback (sentence chosen from the orbit before and after); no text of its own, `textContent` only.
- `wwwroot/js/theme.js`: dark/light toggle + `localStorage`.
- `wwwroot/js/delete-dialog.js`: the "Delete card?" dialog on the card list (without JavaScript: the confirmation page).
- `ViewModels/BootstrapIcons`: SVG path data of the Bootstrap Icons we use (with their MIT licence).
- `wwwroot/js/card-form.js`: the card form's options (shown only for multiple choice, Add/Remove) and the question counter; display only.

---

## 8. Design

- **Wireframes:** designed on the Orbit wireframes canvas (claude.ai design
  canvas, 14 artboards, style v2 approved 2026-12-01); exported images go in
  `readme-assets/wireframes/`. Colours and fonts come from the tokens below. Screens:
  landing, register/login, dashboard, study (question, feedback, round done,
  mission done), cards list, card form, Constellation, info page, admin — on
  phone and desktop.
- **Theme:** space. Every card orbits you. Wrong answer: *"Gravity pulled it
  back one orbit."* Daily goal: *"Today's mission"*. Mastered: *a new star in
  your Constellation*. The tone suits both children and adults: a little playful,
  never childish.
- **Mascot:** **Ping**, a friendly satellite, our own SVG. Grown-up rather
  than childish: the whole satellite is **tilted about −14°** and asymmetric
  (a bigger left solar panel, a smaller angled right panel, an off-centre
  antenna with a gold tip, a small sensor dish). The face is a **dark visor
  screen with light-blue LED eyes** (no mouth): happy `^ ^`, encouraging (calm
  dots), celebrating (two stars, plus gold sparkles outside). Colours from CSS
  variables: Ping's own `--orbit-ping-*` tokens, **the light-theme colours in both themes** (§16 #78). Also used as the logo and favicon. Name: **Ping** (*"Ping says: today's a good day to add cards!"*).
- **Info page navigation:** the page is long, so desktop gets a **sticky sidebar
  "On this page"** menu that highlights the current section while scrolling
  (Bootstrap's built-in Scrollspy, no extra library). On phones: a collapsible
  "On this page" menu at the top, plus a "Back to top" link.
- **Breakpoints:** phone first, then 768 px and 1200 px (Bootstrap `md`, `xl`). **The navbar** collapses behind the toggler below **992 px** (`lg`), so tablets get the menu button too (§16 #70).

### Colours (decided 2026-12-01)

Contrast checked against WCAG AA (4.5:1 for text, 3:1 for input borders and
focus rings) for every text/background pair below. The ranges are over all three backgrounds (`--orbit-bg`,
`--orbit-surface`, `--orbit-surface-2`), as "light / dark"; re-checked 2026-12-10 after §16 #71–72.

| Token | Light | Dark | Used for |
|-------|-------|------|----------|
| `--orbit-bg` | `#D8E1F0` | `#1A2140` | Page background (light: soft blue-grey, never white; dark: deep navy, never black) |
| `--orbit-surface` | `#E2E9F5` | `#252F55` | Cards, panels, inputs |
| `--orbit-surface-2` | `#CCD7EA` | `#2E3966` | Progress track, subtle fills, table stripes |
| `--orbit-text` | `#1B2340` | `#E9EDF8` | Body text (10.6–12.6:1 / 9.5–13.4:1) |
| `--orbit-text-muted` | `#465170` | `#AEB8D6` | Labels, helper text (≥ 5.4:1 / ≥ 5.6:1) |
| `--orbit-border` | `#BCC8DE` | `#36416C` | Decorative card borders (no contrast requirement) |
| `--orbit-border-strong` | `#6B7899` | `#7A86B4` | Input and control borders (≥ 3.0:1 / ≥ 3.1:1) |
| `--orbit-primary` | `#2A52C2` | `#86A9FF` | Primary buttons, links, progress fill (≥ 4.7:1 / ≥ 4.8:1) |
| `--orbit-primary-hover` | `#2246A8` | `#A4BEFF` | Primary button hover |
| `--orbit-on-primary` | `#FFFFFF` | `#0F1530` | Text on primary buttons (6.8:1 / 7.8:1) |
| `--orbit-accent` | `#6243CC` | `#B6A4FF` | Secondary accent: bonus rounds, "extra" things (≥ 4.5:1 / ≥ 5.1:1) |
| `--orbit-star` | `#E0A93A` | `#F5C95C` | Star icons, Constellation, Ping's details. **Light mode: icon/fill only, never text** (1.6:1) |
| `--orbit-star-badge-bg` | `#F6D47A` | `#F5C95C` | "Mastered" celebration badge background |
| `--orbit-star-badge-text` | `#4A2E00` | `#3A2600` | Text on the gold badge (8.7:1 / 9.2:1) |
| `--orbit-success` | `#18703F` | `#62D39D` | Correct answer (always + icon + text) (≥ 4.6:1 on bg and surface / ≥ 6.0:1). **Light mode: never as text on surface-2** (4.2:1) |
| `--orbit-danger` | `#B02E2E` | `#FF8F8F` | Wrong answer, delete (always + icon + text) (≥ 4.8:1 on bg and surface / ≥ 5.1:1). **Light mode: never as text on surface-2** (4.4:1) |
| `--orbit-focus` | `#2A52C2` | `#9EBBFF` | Focus ring (3 px outline + offset) |

**Gold rule:** gold is only ever an icon or a fill in light mode, never a text
colour (dark gold text looks olive/brown on blue-grey). Star messages use
normal text + a gold star icon (option B); the "mastered" moment uses the gold
badge (option C). In dark mode the bright gold may be used as text.

Bootstrap is themed by mapping its variables (`--bs-body-bg`,
`--bs-body-color`, `--bs-primary`, …) to these tokens under
`[data-bs-theme="light"]` and `[data-bs-theme="dark"]` in `site.css` (step 18).

### Typography, spacing and shape

- Fonts (decided 2026-12-01), both free (SIL Open Font License), **self-hosted**
  as `.woff2` in `wwwroot/fonts/` (no Google Fonts CDN: faster and better for
  privacy), `font-display: swap`:
  - **Lexend** (weights 400, 500) for headings, numbers and the logo. Designed
    to make reading easier; rounded and friendly without being childish.
  - **Atkinson Hyperlegible** (weights 400, 700) for body text, cards and
    inputs. Made by the Braille Institute to keep similar characters apart
    (l / I / 1, O / 0), which matters when people read and type short answers.
  - Fallback: `system-ui, -apple-system, "Segoe UI", Roboto, sans-serif`.
- Body text is **16 px on all screens** (the template's 14 px on phones was removed in
  step 18b: too small for children and against the point of Atkinson Hyperlegible).
- `<code>` uses `--orbit-accent` (Bootstrap's pink was only 3.4–3.9:1 on our light
  backgrounds, step 20c). The **flag colours** on the language button are the official
  flag colours: the one deliberate exception to "colours come from tokens".
- The language and theme buttons sit **inside** the collapsing menu (§12 step 19).
- Spacing: Bootstrap's scale. **Shape language (style v2, approved
  2026-12-01), so it doesn't look like default Bootstrap:**
  - **Cards/panels:** radius `26px 26px 26px 6px` (one tucked corner, echoing
    Ping's tilt), 1.5 px border `--orbit-border`, solid bottom shadow
    `0 5px 0` (light `#AEBBD6`, dark `#0B1024`), no blurred shadows.
  - **Buttons:** pill-shaped (`999px`). Primary: `--orbit-primary` with a
    pressed-down edge `0 4px 0 --orbit-button-edge` (light: `--orbit-text`; dark: `#0B1024`, because the
    dark-mode text colour is light and the wireframe shows a dark edge; decided 2026-12-04, step 18b); secondary: transparent with a
    1.5 px `--orbit-text` outline.
  - **Navigation:** a floating rounded bar (radius 22 px, same bottom shadow)
    inset from the page edges; the current page is a dark pill
    (`--orbit-text` background, `--orbit-surface` text).
  - **Labels above headings ("eyebrows"):** 14 px bold, slight letter spacing,
    `--orbit-accent`, with a small hollow orbit-dot before them.
  - **Headings:** Lexend with `letter-spacing: -0.02em`; key numbers large
    (the mission count at ~88 px).
  - **Inputs:** 1.5 px `--orbit-border-strong` border, radius 12 px; the study
    answer field is a large underlined line (24 px text, 2.5 px bottom border).
  - **Signature elements:** the mission **progress ring** around Ping
    (14 px stroke, dots marking rounds); the **orbit path** on the study screen
    (6 nodes on a dashed arc, the current orbit enlarged and labelled, a star at
    the end); **orbit-dot indicators** (6 dots) for a card's orbit in lists;
    a **segmented progress bar** (one segment per card) in the study header, which is shown only between rounds (§16 #80);
    faint **orbit ellipses** (1.5 px, `--orbit-border`) as decoration on the
    dashboard and landing page (`aria-hidden`).
  - **Notices** (catch-up nudge, info boxes): `--orbit-surface-2` with radius
    `16px 16px 16px 4px`; feedback after an answer: **Ping says it** in a speech bubble (the navbar's plain
    22 px radius, a tail down to Ping) with a small round icon badge before the label; below it Next on the left and a big Ping on
    the right (§16 #78, #82).
- Minimum tap target: **44 × 44 px** (answer options, flag buttons, theme toggle).

### States and effects

- Every hover effect has a matching `:focus-visible` style.
- Correct/wrong feedback uses **colour + icon + text**, never colour alone.
- Celebrations (S2) and mascot animations are subtle: short, once, nothing loops except Ping on Mission complete (§16 #79). Under
  `prefers-reduced-motion: reduce` they are switched off (a static state instead; the star bursts are hidden).

---

## 9. Security

**Researched on 2026-12-01.** Before the first code, and again when a framework,
library or security-relevant feature is added, Claude searches the web for known
security holes and common mistakes in similar applications and in our exact
frameworks, tools and versions (CLAUDE.md, "Security"). The result goes here.

**Sources checked (2026-12-01):**
- OWASP Top 10:2025 (owasp.org/Top10/2025): A01 Broken Access Control is still
  #1; A02 Security Misconfiguration; A03 Software Supply Chain Failures (new);
  A10 Mishandling of Exceptional Conditions (new).
- November 2026 ASP.NET Core security updates (github.com/dotnet/announcements
  #504) and the GitHub Advisory Database. The advisories (e.g. CVE-2026-114150,
  CVE-2026-114147) affect .NET 11 previews/RCs and are **fixed in 11.0.0**.
- Microsoft Learn: "Prevent Cross-Site Request Forgery (XSRF/CSRF) attacks in
  ASP.NET Core"; "Configure ASP.NET Core Identity" (lockout, password, cookie
  options).
- **Step 6 (2026-12-01):** ASP.NET Core 11 release notes and breaking changes
  (no change to password login; the Identity items are passkeys and external
  logins, which we don't use). OWASP Authentication Cheat Sheet + NIST SP
  800-63B-4: length over composition rules, max length ≥ 64, rate limiting or
  lockout. **CVE-2026-70175** (Identity UI, High 8.1): password-reset and
  confirmation emails could go to an unvalidated request address; fixed in
  8.0.32 / 9.0.21 / 10.0.13, 11.x not listed (11.0.0 shipped after the fix).
  Not reachable today (no email sender, confirmation code removed from our
  Register page); **re-check before S5**.
- **Step 17 (2026-12-04):** ASP.NET Core 11 Identity: no role-related breaking
  changes found; no new advisories for 11.0.0 (CVE-2026-70175 already covered in step 6).
  Microsoft's guidance: Identity *users* need code (password hashing), fixed reference
  data like roles can be `HasData`. Risks for this step: X19 (admin seed takeover), X9
  (seed password only in user secrets / App Service settings), and role changes reaching
  the login cookie late (roles are copied into the cookie at sign-in; the security stamp
  check refreshes them every 30 minutes by default) → handle in steps 33–34.
- **Step 19 (2026-12-04):** no localization changes in ASP.NET Core 11. OWASP Unvalidated
  Redirects cheat sheet + Microsoft "Prevent open redirect attacks": redirect only to local
  URLs. Pitfall in the common culture-switch sample: `LocalRedirect(returnUrl)` **throws** on a
  foreign URL (500), so we check `Url.IsLocalUrl` first and fall back to the start page. The
  culture value is checked against the supported list before it goes into the cookie; the
  cookie is HttpOnly, Secure, SameSite=Lax. The framework already limits how many
  Accept-Language values it tries (3).
- **Step 15 (2026-12-04):** EF Core 11 "What's new" and breaking changes. Nothing
  security-related for our model. The only SQL Server item is Microsoft.Data.SqlClient 7.0, which was already
  handled in step 4. The new card tables enforce ownership in the schema: `UserId` is required
  and has a cascade FK to `AspNetUsers`. The per-user filtering itself (X1) is done in
  `CardService` (step 21).
- **Step 21 (2026-12-06):** OWASP IDOR Prevention Cheat Sheet and current ASP.NET Core / EF Core
  guidance: `[Authorize]` only says *someone* is logged in, so ownership must be part of the query
  itself (never `FindAsync(id)` alone). `CardService` filters every query on `UserId` (also
  `ExecuteDeleteAsync`), and someone else's card looks exactly like a missing one. Search uses
  LINQ `Contains`, which EF sends as a parameter and escapes `%` and `_` in (no injection, no
  wildcard surprises); `EF.Functions.Like` would **not** escape them. No EF Core 11 breaking change
  touches this. Microsoft's testing guide recommends in-memory SQLite over the EF InMemory
  provider for service tests.
- **Step 22 (2026-12-07):** ASP.NET Core 11 breaking changes: nothing for MVC, Razor encoding or
  model binding. X5: Razor HTML-encodes every `@value` (question, search text), and the page uses
  no `Html.Raw`. The search is a GET form (it changes nothing, so no antiforgery token is needed)
  and is limited to 300 characters on the server (`[StringLength]` on the action parameter; a
  too-long search or a non-numeric page gives 400). The user id comes from `UserManager.GetUserId(User)`
  (the login cookie), never from the query string.
- **Step 23a (2026-12-07):** .NET 11's async validation (`Microsoft.Extensions.Validation`,
  `AsyncValidationAttribute`) is for Minimal APIs and Blazor and "not supported by default in MVC"
  (Microsoft Learn, validation overview); our card rules are synchronous, so MVC's classic
  validation is used. X13: the form binds to `CardFormViewModel` (type, question, answer, wrong
  options), never to `Card`, so the owner, orbit and dates can't be posted. An enum binds any number,
  so the type is checked with `Enum.IsDefined`. More option fields than the form has are refused.
  The POST is covered by the global antiforgery filter (X3).
- **Step 23b (2026-12-07):** Edit: the card is loaded with the user's id before anything else, so a
  foreign id is a 404 (X1). The type is never taken from the request: the stored type is put on the
  model and the model is validated again with it (otherwise a request claiming "typed answer" for a
  multiple-choice card would skip the option rules and make `CardService` throw, a 500, OWASP A10).

### Known risks and how we prevent them

| # | Risk | Where it applies here | How we prevent it | Source | Step (§12) |
|---|------|-----------------------|-------------------|--------|-----------|
| X1 | **Broken access control / IDOR:** a user reads, answers, edits or deletes another user's card by changing an id | `/Cards/*`, `/Constellation`, `/api/study/*` | Every query filters on `UserId` from the logged-in user; missing or someone else's card → 404. `[Authorize]` on all user controllers. Integration tests | OWASP A01 | 21, 26, 36 |
| X2 | **Privilege escalation:** a non-admin reaches admin pages, or an admin removes their own admin role / deletes themselves | `/Admin` | `[Authorize(Roles = "Admin")]` on the whole controller; self-protection in `AdminUserService`; tests | OWASP A01 | 33–34, 36 |
| X3 | **CSRF** on state-changing requests | All POST forms, `POST /api/study/answer`, `/Culture/Set` | ✅ (step 19) Global `AutoValidateAntiforgeryTokenAttribute` filter (cookie named `Orbit.Antiforgery` since step 20c; the name doesn't change the protection): every non-GET MVC action needs the token, so none can forget it; Razor Pages check it by default. `fetch()` sends the token in the `RequestVerificationToken` header. ✅ (step 27) The study API's POST has `[ValidateAntiForgeryToken]` explicitly (Microsoft recommends the global filter for non-API controllers). .NET 11's automatic CSRF middleware (Fetch Metadata, on by default) is a second layer for forms but does **not** reject JSON endpoints, so the token is the API's protection No state changes on GET | Microsoft Learn (anti-request-forgery) | 19, 27 |
| X4 | **Client-side tampering:** the client claims "correct", picks its orbit, or sends someone else's `UserId` | Study API | The server checks the answer and computes orbit/date (R21). DTOs contain no `UserId`, `Box` or dates | OWASP A01/A06 | 26–27 |
| X5 | **XSS** via card text (question, answer, options) | Cards list, study page, Constellation | Razor encodes output by default; **never `Html.Raw`** on user data; study.js uses `textContent`, **never `innerHTML`**, for card text | Microsoft Learn; OWASP A05 | 22, 28 |
| X6 | **Brute-force login** | `/Identity/Account/Login` | ✅ (step 6) Lockout enabled. The default Identity UI login calls `PasswordSignInAsync(..., lockoutOnFailure: false)`, so the Login page is scaffolded with `true`; the default lockout options (5 attempts, 5 min, also for new users) are written out in `Program.cs` | Microsoft Learn (Identity config) | 6 |
| X7 | **Weak passwords** | Register | ✅ (step 6) Identity's default complexity rules + minimum **8** characters (§16 #41); max 100 (`StringLength` on the Register form). The minimum lives only in `PasswordOptions`, not in the form attribute | Microsoft Learn | 6 |
| X8 | **Open redirect** via `returnUrl` | `/Culture/Set`, login | ✅ (step 19, `/Culture/Set`) `Url.IsLocalUrl` first, else the start page; then `LocalRedirect` (which alone would throw a 500 on a foreign URL). Unit-tested with foreign, `//`, `/\` and `javascript:` URLs. Login: Identity's scaffolded page already uses `LocalRedirect` (check in step 36) | OWASP | 19 |
| X9 | **Secrets in the repo** (connection string, admin password, later AI key) | Config | LocalDB string only in `appsettings.json` (no secret). Dev secrets → user secrets. Prod → App Service settings. Nothing secret in git | OWASP A02/A04 | 7, 17 |
| X10 | **Security misconfiguration / leaking internals** | Error handling | Production uses the error page (no stack traces), HTTPS only, HSTS (template default), the developer exception page only in Development. ✅ (step 7a) Removed the template's "Development Mode" text from `Error.cshtml` (it told visitors about `ASPNETCORE_ENVIRONMENT`); only the request id is shown | OWASP A02, A10 | 7, 38 |
| X11 | **Mishandling exceptions:** half-saved state when something fails mid-request | Answer handling | Answer + log + archive saved in **one** `SaveChangesAsync`; catch only specific exceptions; never continue with half-loaded data | OWASP A10 | 26 |
| X12 | **Vulnerable or untrusted dependencies** | NuGet packages | Few packages (§11), only from Microsoft/known publishers, `dotnet list package --vulnerable` when adding/updating and before release; keep the runtime on the latest 11.0.x patch | OWASP A03; dotnet/announcements | 5, 38 |
| X13 | **Mass assignment / overposting** | Card create/edit | Bind to view models, never to the `Card` entity; map explicitly | Microsoft Learn | 23 |
| X14 | **Denial of wallet** (free tier exceeded) | Azure | F1 + SQL free offer with "auto-pause until next month", no App Insights, budget alert, no DB timers | `docs/DEPLOYMENT.md` | 7, 39 |
| X15 | **Prompt injection** via card text sent to an AI (S1 only) | AI answer checking | Treat card/answer text as data, fixed system prompt, structured yes/no output, key in App Service settings, per-user rate limit | OWASP (LLM guidance) | S1 |
| X16 | **Demo abuse / resource exhaustion:** a script creates thousands of demo accounts and fills the free database or burns vCore seconds | `/Demo/Start` | POST + antiforgery; built-in rate limiter per client IP (forwarded headers from App Service); cap of 50 active demo accounts; lazy 24 h cleanup; small fixed demo data set | OWASP A06 (insecure design) / A02 | 34b |
| X17 | **Trial privilege abuse:** a demo visitor adds offensive content, edits cards, or changes the demo account | Cards CRUD, Identity Manage pages | `CanEditCards` / `CanManageAccount` policies (server-side, not just hidden buttons); demo accounts are personal and short-lived anyway; integration tests | OWASP A01 | 34c, 36 |
| X18 | **Weak admin password reset:** a fixed default password (e.g. "Summer123!") in a public repo lets anyone log in to a reset account before its owner does | Admin reset | Reset *link* with a single-use, expiring Identity token instead of a known password (R29); shown only to the admin over HTTPS; never logged | OWASP A07 (authentication failures) | 34d |
| X19 | **Admin seed takeover:** someone registers the admin email before the seeder runs, and the seeder then makes that account admin | `IdentitySeeder` | The seeder only **creates** a new account; if the email already exists and isn't an admin it logs a warning and does nothing. The seed password is removed from the settings once the admin exists. Error messages contain Identity error codes only, never the email or password | OWASP A01 / A07 | 17 |

### Trust boundaries and data

- **Untrusted input:** form fields (card text, search terms), route ids, query
  strings (`mode`, `returnUrl`, paging), JSON bodies (study API), cookies
  (culture, theme in `localStorage`). All validated on the server: data
  annotations on view models + checks in services.
- **Personal data stored:** email (and Identity's password hash, lockout
  fields) — needed to log in. The user's own cards and answer history — needed
  for the app. Nothing else (no name, no age). Kept until the user or an admin
  deletes the account. An admin sees emails and card *counts*, never card
  content. The privacy page says this.
- **Secrets** (names only): `ConnectionStrings:DefaultConnection` (production),
  `Seed:AdminEmail`, `Seed:AdminPassword`, later `Smtp:Password` (S5) and `Ai:ApiKey` (S1). In development
  they live in **user secrets** (`UserSecretsId` is already in `Orbit.csproj`);
  in production in App Service **Environment variables**. No `.env` file is used
  in this .NET project.

### Dependencies

Checked on 2026-12-01 by reading the advisories (`dotnet list package
--vulnerable --include-transitive` run in step 5 on 2026-12-01: no vulnerable packages in either project):

| Package | Version | Known advisories | Action |
|---------|---------|------------------|--------|
| Microsoft.AspNetCore.* / EF Core 11 packages | 11.0.0 | Nov 2026 advisories affect previews/RCs only; fixed in 11.0.0 | None. Verify the installed runtime is GA |
| Microsoft.Data.SqlClient.Extensions.Azure | 1.0.0 | none found | **Removed in step 4** (2026-12-01): only needed for Entra ID auth; we use SQL auth |
| Microsoft.Extensions.Logging.AzureAppServices | 11.0.0 | none found (2026-12-01); adds no Azure Storage packages | Added in step 7a |
| Bootstrap Icons (2 shapes: pencil, trash3) | 1.13.2 | none (static SVG path data, no code); MIT | Added in step 24b (2026-12-08), downloaded from the `v1.13.2` tag of github.com/twbs/icons and checked (one plain `<path>` each) |
| Fonts Lexend 400/500 + Atkinson Hyperlegible 400/700 (Fontsource 5.3.0, Latin `.woff2`) | 5.3.0 | none (static font files, no code); SIL OFL 1.1, licence files shipped next to them | Added in step 18a (2026-12-04), downloaded from jsDelivr and checked (woff2 signature, 14–17 KB each) |
| Microsoft.EntityFrameworkCore.Sqlite (tests only) | 11.0.0 | none found (2026-12-06); `dotnet list package --vulnerable --include-transitive`: clean | Added in step 21 |
| Microsoft.Extensions.TimeProvider.Testing (tests only) | 11.0.1 | none found (2026-12-02); `dotnet list package --vulnerable --include-transitive`: clean | Added in step 8 |
| xunit 2.9.3, xunit.runner.visualstudio 3.1.5, Microsoft.NET.Test.Sdk 17.14.1, coverlet.collector 6.0.4 | template versions | none found (2026-12-01) | Kept on purpose (decided step 5): newer majors exist (runner 4, Test.Sdk 18, coverlet 10) but upgrading risks xunit 2 compatibility for no security gain. Re-check in step 38 |

### Accepted risks

- **No email confirmation** (agreed 2026-12-01): anyone can register with an
  address they don't own. Accepted because easy sign-up for recruiters matters
  more, and we store nothing sensitive. Revisit if the app goes commercial.
- *TODO, to be agreed:* no rate limiting beyond Identity lockout on the free tier.
- **Opening the dashboard or study page (a GET) creates today's plan** (R11, §16 #65;
  agreed 2026-12-08): a write on a GET. Accepted because it is idempotent: every
  later GET that day returns the same plan, so a forged request (CSRF) can only do
  what the user's own first visit would have done.
- **No published contact** (§16 #76; agreed 2026-12-10): the Privacy page names no way to reach
  the site owner. Users manage and delete their own data themselves; a user who forgets their
  password can't ask for the admin's reset link (R29) without knowing the admin. Accepted for a
  school project; S5 (Forgot password by email) would fix the password part.
- **The bonus limit can be passed by one card in a race** (R15, step 26c; agreed
  2026-12-09): two bonus answers on two different waiting cards at the same moment
  both read the same `ExtraNewIntroduced`, so one extra new card may be introduced
  and counted once. Only the user's own parallel requests can do this, and the cost
  is one card more to review. Not worth a lock or another concurrency token.

---

## 10. Testing plan

Setup: xUnit in `Orbit.Tests` (project reference to `Orbit`). A fake clock
(`FakeTimeProvider`, package to be approved) and a fake `IRandomSource`.
Integration tests use `WebApplicationFactory` (package to be approved) with a
test database (in-memory SQLite, approved and added in step 21; see §11).

**Unit tests (written with each piece, same commit)**

| Target | What we test |
|--------|--------------|
| `AppDay` | 2026-12-02 03:59 Stockholm → app day 1 Dec; 04:00 → 2 Dec; 00:30 → previous day; the DST changes (last Sunday of March / October) |
| `LeitnerScheduler` | R2 for every orbit 0→1 … 4→5; R3 archive from orbit 5; R4 from orbit 0 stays 0; R4 from orbit 4 → 3; R5; R6 twice in a row; R7 re-activate; dates from a fixed "today" and a fixed fuzz factor |
| `IntervalFuzzer` | factor 0.9 / 1.0 / 1.1 on 7, 14, 30, 90; 1 and 3 untouched; rounding (27.9 → 28; a half day rounds up, tested as 8 × 1.0625 = 8.5 → 9 because both numbers are exact in binary) |
| `DailyGoalCalculator` | the R9 examples (3 → 10, 24 → 15, 42 → 30, 140 → 50, 0 → 10); bonus limit (10 → 5, 15 → 5, 20 → 10, 30 → 15, 50 → 25) |
| `DailyPlanner` | due ≥ goal → 0 new; goal 30, due 12, waiting 40 → 18; waiting 5 → 5 |
| `ReviewQueue` | ordering R13; remaining R12 (goal 15, answered 10, due 3 → 3); round sizes (7 → [7], 12 → [5, 7], 15 → [5, 5, 5], 6 → [6]) |
| `AnswerChecker` | the R20 examples, whitespace, punctuation, case, å/ä/ö; empty answer → rejected, not wrong |
| `AnswerChecker` (S0) | the R24 examples: length thresholds (4/5/9/10 letters), swapped letters, repeated letters, digits exact, exact-spelling flag |
| `StudyService` practice | practice mode only ever serves archived cards |
| `DemoAccountService` | content relative to today (due today, every orbit, stars, history this week), goal = 15, cleanup > 24 h, cap → oldest deleted |
| `StudyService` (with test DB) | plan created once per day; answer updates card + log in one save; practice changes nothing; bonus limit respected |

**Integration tests (end of the build):** register/login flow; the access rules
from §6: user A can't GET/POST user B's card (404) through MVC or the API; a
`User` gets 403 / a redirect on `/Admin`; anonymous → login redirect; the API
without an antiforgery token → 400.

**Security tests:** X1–X4, X8 covered above; lockout after 5 wrong passwords
(X6).

**Manual tests:** documented in `TESTING.md`: Chrome, Firefox, Edge + a phone;
375 / 768 / 1024 / 1440 px in both themes and both languages; keyboard only;
Lighthouse and WAVE; HTML validator; the deployed site after each deploy.

**Not tested, and why:** Razor view markup (covered by manual tests);
Bootstrap/JS animations; Azure configuration (checked with the
`docs/DEPLOYMENT.md` checklist).

---

## 11. Packages and scaffolding

Exactly these. Ask before adding anything else.

| Package | Version | Used for | Status |
|---------|---------|----------|--------|
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 11.0.0 | Identity stores | In template |
| Microsoft.AspNetCore.Identity.UI | 11.0.0 | Default login/register UI | In template |
| Microsoft.EntityFrameworkCore.SqlServer | 11.0.0 | SQL Server / Azure SQL | In template |
| Microsoft.EntityFrameworkCore.Design / .Tools | 11.0.0 | Migrations | In template |
| Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore | 11.0.0 | Dev database error page | In template |
| ~~Microsoft.Data.SqlClient.Extensions.Azure~~ | 1.0.0 | Entra ID auth for SqlClient 7 | **Removed** in step 4 (2026-12-01): unused, we use SQL auth. Add back only if we switch to Entra ID / managed identity |
| xunit, xunit.runner.visualstudio, Microsoft.NET.Test.Sdk, coverlet.collector | template | Tests | In template |
| Microsoft.Extensions.TimeProvider.Testing | 11.0.1 | `FakeTimeProvider` in tests | **Approved** 2026-12-01 (step 5); **added** 2026-12-02 (step 8) with its first tests |
| Microsoft.AspNetCore.Mvc.Testing | 11.0.x | `WebApplicationFactory` integration tests | **Proposed**, ask in step 36 |
| Microsoft.EntityFrameworkCore.Sqlite | 11.0.0 | In-memory test database for service/integration tests (tests only) | **Approved and added** 2026-12-06 in step 21 (moved forward from step 25: `CardService` needed a database to test X1). Pinned to 11.0.0 to match the app's EF Core; `dotnet list package --vulnerable --include-transitive`: clean |
| Microsoft.Extensions.Logging.AzureAppServices | 11.0.0 | App logs in Log stream on Windows (`AddAzureWebAppDiagnostics()`); not in the shared framework | **Approved and added** 2026-12-01 (step 7a) |
| Bootstrap Icons "pencil", "trash3" | 1.13.2 | Edit/Delete button icons, copied as SVG path data into `ViewModels/BootstrapIcons.cs` (no font, no package), MIT licence text in that file | **Approved and added** 2026-12-08 (step 24b, Niclas) |
| Fonts: Lexend, Atkinson Hyperlegible (Fontsource) | 5.3.0 | Self-hosted `.woff2` in `wwwroot/fonts/` (§8); not NuGet, files copied from `cdn.jsdelivr.net/npm/@fontsource/...@5.3.0/files/` | **Approved and added** 2026-12-04 (step 18a) |

```
# Already done (2026-11-30):
dotnet new sln -n Orbit
dotnet new mvc -n Orbit --auth Individual --use-local-db
dotnet new xunit -n Orbit.Tests
dotnet sln add Orbit Orbit.Tests
dotnet add Orbit.Tests reference Orbit
```

- Quality settings (✅ step 4): `TreatWarningsAsErrors` + `EnforceCodeStyleInBuild`
  for both projects in `Directory.Build.props`; `.editorconfig` with the C# conventions from CLAUDE.md (naming rules need `dotnet_diagnostic.IDE1006.severity` to fail the build; EF migrations are marked `generated_code`).
- Configuration sections (in `appsettings.json`, bound to options classes and
  validated at startup):
  `Scheduler` (IntervalsInDays `[1,3,7,14,30,90]`, FuzzPercent 10,
  FuzzMinIntervalDays 7, MinDailyGoal 10, MaxDailyGoal 50, AddRateWindowDays 14,
  RoundSize 5, MergeRemainderUpTo 2, ReactivateBox 2, ReviewsPerNewCard 10), `Time` (TimeZoneId `Europe/Stockholm`,
  DayStartHour 4), `Demo` (LifetimeHours 24, MaxActiveAccounts 50,
  StartsPerIpPerHour 3), `Site` (SourceCodeUrl, the footer's GitHub link), `Seed` (AdminEmail, AdminPassword: **user secrets / App
  Service only**).
- Gotchas: the template database name is `aspnet-Orbit-<guid>`; rename to `Orbit`
  (step 4). The template sets `RequireConfirmedAccount = true` with no email
  sender: set it to `false` (§16 #20). `AddDefaultIdentity` has no roles: add
  `.AddRoles<IdentityRole>()` (step 17).
- **Scaffolding Identity pages (step 6):** `dotnet-aspnet-codegenerator` /
  `Microsoft.VisualStudio.Web.CodeGeneration.Design` have no .NET 11 version
  (10.0.3 conflicts with EF Core 11 and pulls `NuGet.Packaging` 6.12.1 with
  GHSA-g4vj-cjjj-v7hg). Instead: run `dotnet scaffold aspnet identity` in a
  **throwaway** `dotnet new mvc --auth Individual` project outside the repo,
  copy only the pages we need into `Areas/Identity/Pages/Account/`, and replace
  `ApplicationUser` with `IdentityUser`. Pages we don't copy are still served by
  the Identity UI package. Scaffolded pages are **our copies**: future security
  fixes to those pages in the package don't reach them, so keep them close to
  the original and re-check advisories in step 38. Used again for Reset
  password (34d) and Forgot password (S5b).

### New in .NET 11 that we use

Kept up to date by Claude Code (CLAUDE.md, ".NET 11"): every feature or
changed default from .NET 11 / C# 15 / ASP.NET Core 11 / EF Core 11 that we
actually use, for the presentation.

| Feature | What it is | .NET 10 way | Where we use it | Step |
|---------|-----------|-------------|-----------------|------|
| SqlClient 7 package split (template) | Entra ID auth moved to `Microsoft.Data.SqlClient.Extensions.Azure` | Included in `Microsoft.Data.SqlClient` | Removed from the template in step 4 (we use SQL auth) | 4 |
| Migration class names include the migration ID (EF Core 11 changed default) | `dotnet ef migrations add AddCards` generates the class `_20261204082605_AddCards` (the file name is unchanged) | Class name was just `AddCards` | Every migration from step 15 on. Our `.editorconfig` treats `Data/Migrations` as generated code, so the underscores don't break the build | 15 |
| SQL Server compatibility level 160 by default (EF Core 11 changed default) | `UseSqlServer` now generates SQL for SQL Server 2022 (level 160) unless you call `UseCompatibilityLevel(...)` | Default was 150 (SQL Server 2019) | No code needed: LocalDB here is SQL Server 2025 (17.0) and Azure SQL supports 160. Checked 2026-12-04 | 15 |
| **Closed hierarchies** (C# 15) | `public closed record AnswerOutcome { ... }`: only types in the same assembly can derive from it, so the compiler knows every case. A `switch` that handles them all needs no default arm (`_ =>`), and it warns where a newly added case isn't handled. Released in C# 15 (no preview flag); a closed class is implicitly abstract. Checked on Microsoft Learn 2026-12-08 | An abstract base record + a `_ => throw` default arm, so a forgotten case is only found at run time | `Services/AnswerOutcome.cs`: Answered / CardNotFound / MissionComplete / AlreadyAnswered; the API's `switch` maps each to 200 / 404 / 409 / 409 (step 27). Chosen over a C# 15 `union` (which combines types that already exist): here we design the family ourselves | 26b |
| **Automatic CSRF protection middleware** (ASP.NET Core 11, on by default) | Every app built with `WebApplication.CreateBuilder` checks the browser's `Sec-Fetch-Site` / `Origin` headers (which JavaScript can't fake) and refuses cross-site requests that change data. No tokens. Safe methods and same-origin requests pass; requests without the headers (non-browser clients) pass too. **A JSON endpoint is not rejected automatically**, even cross-origin. Checked on Microsoft Learn (anti-request-forgery, ASP.NET Core 11), 2026-12-09 | Only the token-based antiforgery system (`AutoValidateAntiforgeryToken` + hidden field / header) | Nothing to write: it is on for our MVC forms as an extra layer. For the study API (JSON) we still rely on the token: `[ValidateAntiForgeryToken]` on `POST api/study/answer` | 27 |
| *TODO* | | | | |

Phase 1 (steps 8–14) used no .NET 11 features: everything there (`TimeProvider`,
`DateOnly`, records, options validation, collection expressions) existed in .NET 10.
Phase 2 (steps 15–20) used no new .NET 11 features either; the only .NET 11 effects were
EF Core 11's changed defaults above. Entities, `HasData`, roles, localization, view
localization, tag helpers and the antiforgery filter all work as in .NET 10.
Phase 3 (steps 21–24b) used no new .NET 11 features either. Checked and not used: ASP.NET Core
11 async validation (MVC isn't supported by default, see below). Things that may look new but
aren't: the `Async` suffix being dropped from action names (`SuppressAsyncSuffixInActionNames`,
since ASP.NET Core 3.0), `ExecuteDeleteAsync` (EF Core 7), filtered `Include` (EF Core 5).

Phase 4 (steps 25–29c): C# 15 closed hierarchies (26b) and ASP.NET Core 11's automatic CSRF middleware (27, on by
default) are in the table above. Not new although they appear in step 27: the 401 instead of a login redirect for
`[ApiController]` endpoints (.NET 10), `[AllowedValues]` (.NET 8), `JsonStringEnumConverter<T>` (.NET 8).

S2 (mascot + celebrations, 2026-12-11) used no .NET 11 features: inline SVG partials, CSS animations and custom
properties, `prefers-reduced-motion` and the 29f string shortening are all plain HTML/CSS/C# that worked the same in
.NET 10. SVG favicons are a browser feature (Safari from 26), not a .NET one.

Candidates to check when relevant (verify in the docs first): C# 15 union
types (closed hierarchies are used since 26b; Correct | Almost | Wrong for R24 could be one more case), ASP.NET Core 11 async
validation (card form), the antiforgery/Fetch Metadata guidance in the current
CSRF docs.

*Checked and not used (step 23a, 2026-12-07):* ASP.NET Core 11 async validation
(`AsyncValidationAttribute`, `IAsyncValidatableObject` in `Microsoft.Extensions.Validation`) only
works out of the box in Minimal APIs and Blazor, not MVC, and our rules don't need async.

Breaking changes to check when relevant: the .NET 11 breaking-changes list has
"DateOnly and TimeOnly TryParse methods throw for invalid input" (seen 2026-12-02,
not verified in detail). Read it before we parse dates from user input or the URL.

---

## 12. Build plan (one step = one commit)

**Rules**

- **One step = one commit.** Tests go in the same commit as the code they test.
  If a step grows past one commit, split it. If a fix needs another fix, stop
  and rethink (CLAUDE.md).
- **Niclas makes every commit himself.** Claude finishes the step, runs the
  checks, says what to look at and suggests the commit message from the last
  column.
- Commit messages are very short, imperative and lowercase.
- **Logic before UI.** The scheduling logic is written test-first (phase 1). UI
  comes after the logic it shows.
- The *Covers* column points to the features (§4), rules (§5) and risks (§9) a
  step delivers. "—" in *Commit* means a checkpoint, not a commit.
- **Every phase ends with a docs handoff** (CLAUDE.md, "End of a phase"): the
  Status line, the ✅ steps, §16 and the other docs are brought up to date in
  their own commit (`update docs after phase <N>`). The next phase starts in a
  new chat that only has the repo, so nothing may live only in the chat.
- Dates are targets. **Feature freeze Wed 16 Dec evening**; Thu 17 Dec is for
  finishing touches only; presentation 17 or 18 Dec.
  If we fall behind, Should features are dropped first, then polish, never
  tests or security.

### Phases

| Phase | Dates | Content | Steps |
|-------|-------|---------|-------|
| 0 | Tue 1 – Wed 2 Dec | Docs, wireframes, diagrams, scaffold clean-up, tests, Identity security, first deploy | 1–7 |
| 1 | Wed 2 – Fri 4 Dec | Scheduling logic, test-first | 8–14 |
| 2 | Fri 4 – Sun 6 Dec | Entities, migrations, roles, layout, themes, localization, public pages | 15–20 |
| 3 | Mon 7 – Tue 8 Dec | Cards CRUD | 21–24c |
| 4 | Tue 8 – Fri 11 Dec | Study flow (service, API, UI) | 25–29c |
| S2 | Thu 10 – Fri 11 Dec ✅ done 2026-12-11 (on plan) | Mascot + celebrations, taken early (§16 #75); also study tweaks 29e–29g | S2a-1–S2a-5, S2b-1–S2b-2 |
| 5 | Fri 11 – Sat 12 Dec | Dashboard, Constellation | 30–32 |
| 6 | Sun 13 – Mon 14 Dec | Admin + Try the demo | 33–34d |
| 7 | Mon 14 – Wed 16 Dec | Swedish, integration tests, accessibility, security check, final deploy, README | 35–41 |
| — | Thu 17 Dec (+ 18) | Finishing touches, presentation (17 or 18) | 40–41 |
| S | Any time ahead of plan | Should features S2 ✅ → S0 → S5 → S1 → S3 → S4 | S-steps |

### Phase 0 – Setup

| # | Step | Covers | Check before committing | Suggested commit |
|---|------|--------|-------------------------|------------------|
| 0 | ✅ Commit the scaffold as generated (2026-11-30) | §11 | Builds and runs (F5) | `add mvc and test projects` |
| 1 | `docs/` (this file, research, info page, deployment) + `CLAUDE.md` updates (`CLAUDE.md` itself committed 2026-11-30). Base `README.md` + `TESTING.md` in step 1b, completed in step 40 | M15 | Read through | `add project docs` |
| 1b | ✅ (2026-12-03) Base `README.md` (full template) and `TESTING.md` from the templates: everything known so far, TODOs for screenshots, results and the live URL; planned test files listed as "Not written yet (step N)" | M15 | Read through | `add base readme and testing docs` |
| 2a | ✅ (2026-12-01) Colour palette + fonts decided **first** (§8 tokens, contrast checked in both themes), so the wireframes don't need redoing | M12 | Niclas approves | `add design tokens` |
| 2b | ✅ (2026-12-01) Wireframes (phone + desktop) using those tokens, in `readme-assets/wireframes/` | M13 | Niclas approves | `add wireframes` |
| 3 | ✅ (2026-12-01) ERD + architecture diagram in `docs/diagrams/` (Mermaid), plus a sequence diagram (answer flow) and a state diagram (card lifecycle) | §1 UML | Matches §6/§7 | `add erd and architecture diagrams` |
| 4 | ✅ (2026-12-01) Clean up scaffold: rename DB to `Orbit`, `TreatWarningsAsErrors`, `.editorconfig`, `dotnet format`, decide on the Azure SqlClient package, remove demo text | §11 | Builds with no warnings, runs | `clean up scaffold` |
| 5 | ✅ (2026-12-01) Replace `UnitTest1` with a smoke test; approve `TimeProvider.Testing` (added in step 8); `dotnet list package --vulnerable` | §10, X12 | `dotnet test` green, no vulnerable packages | `set up tests` |
| 6 | ✅ (2026-12-01) Identity security: `RequireConfirmedAccount = false`, scaffold Login/Register/Logout, Login with `lockoutOnFailure: true`, password/lockout/cookie options | M1, X6, X7 | Register, log in, 5 wrong passwords → locked | `configure identity security` |
| 7a | ✅ (2026-12-01) Production readiness (code): `EnableRetryOnFailure`, App Service logging provider, error page without internals | M14, X10 | Builds, tests green | `prepare azure deployment` |
| 7b | ✅ (2026-12-03) **First deploy** following `docs/DEPLOYMENT.md` (Niclas, guided): budget alert, create Azure resources, migrate, publish, free-tier checklist | M14, X9, X14 | Live URL shows the app; register works on Azure; Log stream shows logs; cost 0 | `add publish profile` (if the `.pubxml` is committed) |

### Phase 1 – Scheduling logic (test-first, pure)

| # | Step | Covers | Check before committing | Suggested commit |
|---|------|--------|-------------------------|------------------|
| 8 | ✅ (2026-12-02) `TimeOptions`, `AppDay`, `IClock`/`AppClock` + tests (04:00, DST); add `Microsoft.Extensions.TimeProvider.Testing` | Vocabulary "App day" | Tests green | `add app clock` |
| 9 | ✅ (2026-12-02) `LeitnerScheduler` (R1–R7) + tests. Fuzz is added in step 10 | M4 | Tests green; matches the trace in `science-research.md` | `add leitner scheduler` |
| 10 | ✅ (2026-12-03) `IntervalFuzzer` + `IRandomSource` (R8) + tests. `LeitnerScheduler.ApplyAnswer` takes the fuzz factor; the service gets it with `IntervalFuzzer.FactorFrom(IRandomSource.NextDouble())` | M4 | Tests green | `add interval fuzz` |
| 11 | ✅ (2026-12-03) `DailyGoalCalculator` (R9, bonus limit) + tests. The "2" in R9 is written as ReviewsPerNewCard (10) ÷ RoundSize (5), so both come from config (§16 #48) | M5 | Tests green | `add daily goal calculator` |
| 12 | ✅ (2026-12-03) `DailyPlanner` + `ReviewQueue` (R11–R14) + tests | M5 | Tests green | `add daily planner and queue` |
| 13 | ✅ (2026-12-03) `AnswerChecker` (R20, §16 #49–50) + tests | M6 | Tests green | `add answer checker` |
| 14 | ✅ (2026-12-03) `SchedulerOptions` bound from `appsettings.json`, validated at startup; scheduler classes registered in DI (`AddScheduling`) | R1 | App starts; bad config → clear startup error | `add scheduler options` |

### Phase 2 – Data and app shell

| # | Step | Covers | Check before committing | Suggested commit |
|---|------|--------|-------------------------|------------------|
| 15 | ✅ (2026-12-04) `Card`, `CardOption`, enums, EF configuration (`Data/Configurations/`, one `IEntityTypeConfiguration` per entity; max lengths as constants on the entities so view models can reuse them), migration `AddCards` | §6 | Migration reviewed; `database update` (Niclas) works | `add card entities` |
| 16 | ✅ (2026-12-04) `ReviewLog`, `DailyPlan`, `ReviewSource`, EF configuration, migration `AddReviewLogsAndDailyPlans`. No navigation properties yet: add `ReviewLog.Card` when a query needs it (step 25/26). That changes no schema, so no migration | §6 | Same | `add review log and daily plan` |
| 17 | ✅ (2026-12-04) Roles (`User`, `Admin`, `Trial`) created by migration `AddRoles` (`HasData`, §16 #51) + `IdentitySeeder` (first admin from user secrets, only while the `Seed` settings are set; never promotes an existing account, X19); new users get `User`; `CreateWithRolesAsync` deletes a new account again if its roles can't be saved | M2, X9 | Admin can log in; a new user has `User` | `add roles and admin seed` |
| 18 | Split into 18a–18d (agreed 2026-12-04); UI text stays English until step 19 moves it to `.resx`; navbar links are added in the step that builds each page | | | |
| 18a | ✅ (2026-12-04) Self-hosted fonts (Lexend 400/500, Atkinson Hyperlegible 400/700, Latin) + licences + `@font-face` | M12 | Text uses the new fonts | `add self-hosted fonts` |
| 18b | ✅ (2026-12-04) Theme styles: §8 tokens (light + dark) mapped to Bootstrap variables, typography, shape language (cards, buttons, inputs; eyebrows, notices and the other signature elements come with the screens that use them), focus styles, reduced motion; template CSS removed. Contrast of the new hover/focus pairs checked (all AA) | M12 | Pages readable; focus visible | `add theme styles` |
| 18c | ✅ (2026-12-04) Layout: skip link, floating navbar (Ping placeholder logo, current page pill), login part, footer | M12, M13 | Keyboard: skip link + focus visible | `add layout` |
| 18d | ✅ (2026-12-04) Theme toggle (`theme.js` + `localStorage`, no flash, follows the system setting until chosen). `theme.js` is a blocking file in `<head>`, not an inline script (keeps a future CSP simple); only `light`/`dark` are accepted from storage; the button is hidden without JavaScript and is a toggle button (`aria-pressed`) labelled "Dark mode" | M12 | Both themes; reload keeps the choice | `add theme toggle` |
| 19 | ✅ (2026-12-04) Localization: `.resx` en/sv, culture cookie, flag toggle, `CultureController` with local redirect. One shared resource (`Resources/SharedResource.resx` + `.sv.resx`, named keys, a comment per key saying where it is used); views get `Localizer` from `_ViewImports`; a test fails if a Swedish text is missing. Language = culture cookie, else the browser's language; the `?culture=` query string is switched off. Layout, navbar and error page translated; landing/privacy (step 20) and Identity pages (step 35) later. Global `AutoValidateAntiforgeryTokenAttribute` for all MVC POSTs. Language and theme buttons sit **inside** the collapsing menu, before the account links (Niclas, 2026-12-04: rarely switched, so they don't need a place in the phone bar) | M11, X3, X8 | Switch language; reload keeps it; `returnUrl=https://evil` is rejected | `add localization` |
| 20 | Split into 20a–20c (agreed 2026-12-04). Numbers in page texts (intervals, round size, goal limits, day start) come from the options classes, never typed into the text. Swedish drafted with each page (§16 #53) | | | |
| 20a | ✅ (2026-12-04) Landing page: hero, Register/Log in buttons (Try the demo in 34b), three feature cards, orbit chips (names from `.resx`, intervals from `Scheduler:IntervalsInDays` via `OrbitInterval`), Ping on its orbit; footer with Privacy + source code link (`Site:SourceCodeUrl`). Logged-in redirect comes with the dashboard (30) | M9 | Readable on phone and desktop, both themes and languages | `add landing page` |
| 20b | ✅ (2026-12-05) How it works: localized views (§16 #52), sections from `info-page-content.md`, orbit table from settings, forgetting-curve SVG, Scrollspy sidebar / phone menu + Back to top, navbar and footer links. Scrollspy uses `data-bs-root-margin="-20% 0px -70% 0px"` (a section is "being read" in a band 20–30 % down the screen) and the sections are siblings, never nested, so exactly one is active. The last section (Sources) may not light up on tall screens; accepted (fix if needed: `min-height` on the last section) | M9 | Sidebar highlights while scrolling; keyboard; both languages | `add how it works page` |
| 20c | ✅ (2026-12-05) Privacy page (localized views): what we store and why (§9), every cookie (login, antiforgery, language, TempData message) and the theme in `localStorage`; cookie lifetimes come from the code (`AppCultures.CookieLifetime`, Identity's cookie options), never typed in. The cookie list is a table from 768 px and one card per cookie on phones, both from one list per language (`_CookieList` partial). The antiforgery cookie has a fixed name, `Orbit.Antiforgery`, so the page can list it exactly. "Where it's stored" added 2026-12-05 (app and database in Azure Sweden Central); the contact section waits for Niclas | M9, R28 | Lists everything we store | `add privacy page` |

### Phase 3 – Cards

| # | Step | Covers | Check before committing | Suggested commit |
|---|------|--------|-------------------------|------------------|
| 21 | ✅ (2026-12-06) `CardService` (create into the waiting room, list with search/paging, get/edit/delete own only) + tests. Takes the user id as a parameter (the controller reads it from the logged-in user) and a `CardInput` record (question, answer, wrong options; no owner, orbit or dates). The type is only given at creation. Update/Delete return `false` and Get returns `null` for a missing **or** foreign card, so the controller answers 404 either way. Delete is one `ExecuteDeleteAsync`; the database cascades options and history. The list shows **active cards only** (mastered ones are in the Constellation), newest first, `PageSize` 20 (a constant), out-of-range pages move to the nearest page. Text validation (lengths, trimming, MC rules) is the form's job in step 23; the service only refuses options that don't fit the type (a bug, not user input). SQLite test package added here (§11); `TestDatabase` helper for later service tests. Registered as scoped, no interface (one implementation, tested against a real database) | M3, R10, R22, X1 | Tests green, incl. "other user's card → not found" | `add card service` |
| 22 | ✅ (2026-12-07) Cards list page with search and paging. `CardsController` (`[Authorize]`; the action is `IndexAsync`, MVC drops the suffix so the route stays `/Cards`), `CardListViewModel` / `CardListItem` / `NextVisit` ("When there is room", "Today" also for overdue cards, "Tomorrow", "In N days"), orbit dots (one per interval in the settings), table from 768 px and one card per Learn-atunity on phones (the cookie-list pattern; the phone-card CSS is shared). *The table was replaced by a card grid in step 24c.* Navbar link "Your cards" for logged-in users. "64 Learn-atunities in orbit" under the heading (active cards incl. the waiting room; hidden while searching and when there are none; `CardPage.TotalCount`). **Difference from the wireframe** (§16 #58): paging is Previous / "Page 2 of 5" / Next instead of numbered buttons. The New card, Edit and Delete buttons come with steps 23 and 24 | M3, X5 | Search works; a `<script>` in a question shows as text | `add card list` |
| 23 | Split into 23a–23c (2026-12-07): the wireframe's form (type pills, counter, Add/Remove option, tips) is too much for one commit | | | |
| 23a | ✅ (2026-12-07) New card: `CardFormViewModel` (binds instead of the entity, X13; attribute rules + `IValidatableObject` for the option rules, §6), `Create` GET/POST (`CreateAsync`, redirects to the list), Create page with type pills (radio buttons), question, answer, five option fields and the tips panel with Ping; "New card" button on the list. Messages are resource keys translated by `AddDataAnnotationsLocalization` (server and client-side); `Validate` gets the localizer from the `ValidationContext`. Works without JavaScript: all five option fields show, empty ones are skipped, options are dropped for typed answers. The question/answer lengths count the text as typed (`maxlength` in the browser stops longer input anyway) | M3, X13 | Validation messages; MC rules | `add new card form` |
| 23b | ✅ (2026-12-07) Edit page + Edit buttons on the list (table and phone cards; each link has the question as hidden text for screen readers). `EditAsync` GET/POST: a missing or foreign card → 404 (X1). The type is shown as text, not posted; the POST loads the stored card, sets its type on the model and validates again (`ModelState.Clear()` + `TryValidateModel`), so a tampered type can't skip the option rules or crash `CardService`. Option fields only for multiple-choice cards. The edit form posts back to its own address (no `asp-action`), so the id comes along. Shared partials: `_CardTextFields`, `_CardOptionFields`, `_CardTips`. `CardFormViewModel.FromCard` | M3, R22, X1 | Edit keeps orbit and date; another user's card id → 404 | `add card edit` |
| 23c | ✅ (2026-12-08) `card-form.js`: options only for multiple choice, Add/Remove option, question character counter (display only; the server still checks everything). The buttons and the counter are rendered by Razor with `hidden` and translated text, so the script has no text of its own and no limit (it uses the fields the server rendered); hooks are `data-*` attributes. Remove moves the values below up one field (filled fields always come first), clears the server's option messages (they would point at the wrong field) and moves focus to the field that took its place. The counter is linked with `aria-describedby`, not a live region (it would be read out on every key press) | M3 | Works with keyboard; without JS the form still works | `add card form script` |
| 23d | ✅ (2026-12-08) Limit message under the question: "You've reached the limit of 300 characters." when the text is full, also after a paste the browser silently cut off. A separate `aria-live="polite"` paragraph that is always in the page and empty until then (screen readers only announce changes to a live region that already existed); the script only changes it when the state changes, so it is read once. Text and number from the server (`data-limit-message`) | M3, accessibility | Read out once at the limit; gone below it | `add question limit message` |
| 24 | ✅ (2026-12-08) Delete with confirmation: a confirmation **page** (GET `/Cards/Delete/{id}`: question, answer, warning) instead of a JavaScript dialog: works without JavaScript and is accessible; only its POST deletes (`DeleteConfirmedAsync` with `[ActionName("Delete")]`, because GET and POST take the same parameters). Missing or foreign card → 404 on both (X1). Edit and Delete on each row come from one Razor function (`RowLink`). No new unit tests: the logic is `CardService.DeleteAsync` (step 21) | M3, R22 | Confirm page, card gone | `add card delete` |
| 24b | ✅ (2026-12-08) Delete dialog + Bootstrap Icons (§16 #60). `delete-dialog.js` opens one Bootstrap modal for all cards (event delegation), sets the form's address from the link and the question with `textContent` (X5); focus starts on Cancel and returns to the Delete link. Without JavaScript or Bootstrap the links open the confirmation page. The modal's form has no action until then and still gets the antiforgery token (X3). Edit/Delete icons are now "pencil" and "trash3" from Bootstrap Icons (filled, 16 × 16) | M3, R22, X3, X5 | Dialog by keyboard; without JS the page | `add delete dialog` |
| 24c | ✅ (2026-12-08) Card list as a **card grid** on every screen size instead of a table from 768 px (§16 #62): 1 / 2 / 3 / 4 columns at 0 / 768 / 992 / 1200 px (Bootstrap's md / lg / xl). In each card: the card type as an eyebrow label at the top (instead of a "Type" line: same information, less height), the question, then Orbit (dots + orbit name) and Next visit under each other; Edit/Delete pushed to the bottom so they line up. Tried and dropped (Niclas): Orbit and Next visit side by side, and the dots next to the Orbit label. The table markup, `th.orbit-card-question` and the "Actions" and "Type" texts are removed (`.orbit-table` stays: privacy and info pages) | M3 | Columns at each width; buttons line up | `show cards as a grid` |

### Phase 4 – Study

| # | Step | Covers | Check before committing | Suggested commit |
|---|------|--------|-------------------------|------------------|
| 25 | ✅ (2026-12-08) `StudyService` part 1: `GetOrCreatePlanAsync` (R11) and `GetTodayRoundAsync` (R12–R13), registered as scoped, no interface. The plan's goal counts the cards created in the last 14 app days **today included** (from 04:00 Stockholm on day −13, §16 #63), via the new `IClock.StartOf(appDay)` / `AppDay.StartInstant` (DST-tested) and `DailyGoalCalculator.AddRateWindowDays`. Introduced cards (oldest first) and the plan are saved in **one** `SaveChangesAsync`, so a failed save leaves nothing half done. **Race** (two requests create the same day's plan, §16 #64): the unique index refuses the second plan, the database rolls back its whole save (incl. the introduced cards), the service clears the change tracker and returns the plan that won; if no plan exists after the error it is rethrown. Tested with a `SaveChangesInterceptor` that saves a competing plan just before the service does (`TestDatabase.CreateContext(interceptors)`). The round: answered today = Today-mode logs on the user's cards on today's app day; due cards are loaded as `DueCard` (few columns) and picked in memory; the round's cards come back with their options in R13 order as `StudyRound(Cards, StudyProgress)`. The cards include the answer: the API's DTO must leave it out (step 27) | M5, R9–R14, X1 | Tests green | `add daily plan and rounds` |
| 26 | Split into 26a–26d (2026-12-08): answers, bonus rounds and practice are too much for one commit. Every answer is **one save** (no hand-written transaction: with `EnableRetryOnFailure` it would need `CreateExecutionStrategy()`). R7 (re-activate) is used in step 32, not here | | | |
| 26a | ✅ (2026-12-08) `Card.LastReviewedAt` is a **concurrency token** (§16 #66): EF only saves a card when it still has the value EF read, so the second of two simultaneous answers throws `DbUpdateConcurrencyException`. Migration `MakeLastReviewedAtConcurrencyToken` is **empty** (no schema change; only the model snapshot changes). Tests: the model setting, and two contexts answering the same card on SQLite (the second save throws). Side effect: editing a card at the very moment it is answered also fails the edit; accepted (practically impossible) | X4, X11 | Tests green; `dotnet ef database update` (Niclas) | `add card concurrency token` |
| 26b | ✅ (2026-12-08) `StudyService.SubmitTodayAnswerAsync` (one public method per mode, so each mode keeps its own rules; 26c/26d add Extra and Practice). Order of checks: today's plan (created if needed, R11) → the card must be the user's and due, else `CardNotFound` → the mission must not be complete, else `MissionComplete` (§16 #67) → R20 check (`IsCorrectChoice` for multiple choice, `IsCorrectTyped` otherwise) → `LeitnerScheduler.ApplyAnswer` with the fuzz factor from `IRandomSource` (R2–R6, R8) → `LastReviewedAt` (and `ArchivedAt` when mastered) from `IClock` → `ReviewLog` (source `Today`, `AppDate` = today) → **one save**. A `DbUpdateConcurrencyException` → `AlreadyAnswered` (§16 #66). The result is a C# 15 **closed** record `AnswerOutcome` (§11); `Answered` carries correct?, the correct answer, orbit, next date, mastered and the progress after the answer. The empty-answer check is the API's job (step 27; `AnswerChecker` throws on empty). Tests: `FixedRandomSource` (test helper); the race interceptor became `OtherRequestSavesFirst` (takes any change), also used for the double submit. Gotcha found by a test: a waiting card **is** answerable when the answer creates today's plan, because the plan introduces it first (correct per R11) | M4–M6, R2–R6, R8, R20, R21, X1, X4, X11 | Tests green | `add answer handling` |
| 26c | ✅ (2026-12-09) Bonus rounds (R15). `GetExtraRoundAsync`: only after the mission is complete; otherwise an **empty round whose progress says the mission isn't complete** (the API turns that into 409, step 27). Leftover due cards first (R13 order), then the oldest waiting cards up to the limit left (`BonusNewCardLimit(goal) − ExtraNewIntroduced`); the R12 round size applies to the total. It **changes nothing** (§16 #65). `SubmitExtraAnswerAsync`: the card must be the user's, active and due **or** waiting while the limit has room (else `CardNotFound`); the mission must be complete (else the new case `AnswerOutcome.MissionNotComplete`). A waiting card is introduced (due today, `IntroducedAt`) and `ExtraNewIntroduced` raised in the same save as the answer. Bonus answers follow R2–R6, are logged as `Extra` and don't count toward the mission. Shared private helpers now: `SaveAnswerAsync` (check, schedule, log, one save, concurrency → `AlreadyAnswered`), `GetProgressAsync`, `LoadDueCardsAsync`, `LoadRoundAsync`, `NewBonusCardsLeft`. Accepted risk (§9, agreed 2026-12-09): two bonus answers on two *different* waiting cards at the same moment can each count the same `ExtraNewIntroduced` value, so one card may slip past the limit | M6, R12, R15, X1 | Tests green; limit respected | `add bonus rounds` |
| 26d | ✅ (2026-12-09) Free practice (R16). `GetPracticeRoundAsync`: the user's mastered cards (ids in a fixed order), shuffled with `IRandomSource` (§16 #69) and cut to **`Scheduler:PracticeRoundSize`** (10; a new validated setting, because round sizes live in config); returns `IReadOnlyList<Card>` (no mission progress) and needs **no daily plan**. `SubmitPracticeAnswerAsync`: the card must be the user's and mastered (else `CardNotFound`: a card still in orbit can't be practised, R16); the answer is checked and logged (source `Practice`, box before = after) and the card is read without tracking, so nothing about it can change. New case **`AnswerOutcome.Practiced(IsCorrect, CorrectAnswer)`**: practice has no orbit, date or progress to report. No concurrency check: a double submit only adds a second practice log. New `RandomSourceExtensions.Shuffle` (Fisher–Yates on a copy; step 27 reuses it to shuffle multiple-choice options). The How it works page now takes the number from the settings (`HowItWorksViewModel.PracticeRoundSize`, en + sv) instead of a written "10". Shared private `IsCorrect(card, answer)` (R20) | M6, R16, X1 | Tests green; card unchanged | `add free practice` |
| 27 | ✅ (2026-12-09) `Controllers/Api/StudyApiController` (`[ApiController]`, `[Route("api/study")]`, `[Authorize]`; the user id from `UserManager.GetUserId`). `GET round?mode=`: today → the round (empty when the mission is complete; the progress says so), extra → **409** before the mission is complete, practice → `progress: null`. `POST answer` (`AnswerRequest`: `cardId`, `mode`, `answer` only, X13): `[ValidateAntiForgeryToken]` **on the action** (Microsoft recommends the global filter for non-API controllers, so it is explicit here; token in the `RequestVerificationToken` header); the outcome `switch` over the closed `AnswerOutcome` has no default arm (Answered/Practiced → 200, CardNotFound → 404, MissionComplete/MissionNotComplete/AlreadyAnswered → 409). Mode = a string checked by `[AllowedValues]` (`StudyModes` constants), not an enum: MVC binds any number to an enum (`?mode=5`), and exact lowercase words are the contract. Answer: `[Required]` (spaces only = empty) + max 300 → 400 "Write an answer first." (`StudyAnswerRequired`; `StudyModeUnknown` for the mode, because `[AllowedValues]` fills in an English default message that the resource test caught). DTOs in `ViewModels/`: `StudyCardResponse` (id, type as "TypedAnswer"/"MultipleChoice", question, options: **never the answer on its own**; multiple choice = answer + wrong options shuffled with `IRandomSource`), `StudyRoundResponse`, `AnswerResponse` (correct, correctAnswer, orbit, nextReviewDate, newlyMastered = "became a star with this answer", always false in practice; renamed from `mastered` after step 27 because it read as "the card isn't mastered", progress). Not logged in → **401** (not a login redirect: .NET 10 behaviour for `[ApiController]`). Tests: DTO mapping incl. "the answer isn't in the typed card's JSON" and the exact JSON fields, request validation, `[Authorize]` + antiforgery attribute on the controller. Manual checks: `TESTING.md` "Study API" | M6, API req., X1, X3, X4, X13 | Manual calls; no answer leaked in round JSON | `add study api` |
| 28 | Split into 28a–28c (2026-12-09): page + typed answers, multiple choice, orbit path. Decided with Niclas: a **temporary "Study" link** in the navbar until the dashboard's Start button (step 31, wireframe has no Study link); **"Stop for now" goes to the card list** until step 31; **no fallback without JavaScript** (a `<noscript>` message: almost everyone has it, and a second form-based study flow isn't worth building). Ping with expressions in the feedback stays in S2a (§8) | | | |
| 28a | ✅ (2026-12-09) `StudyController` (`/Study?mode=`, today when left out, unknown → 400 via `[AllowedValues]` + `ModelState`), `StudyPageViewModel` (mode + each orbit's interval), `Views/Study/Index.cshtml` and `wwwroot/js/study.js` for **typed answers**. The page is a shell: header with the mode title (the `<h1>`), "· 6 of 15" and the segmented progress bar (today: the mission, answered + remaining from the server; bonus/practice: the round), "Stop for now"; the card ("Round 2 · card 1 of 5", type, question as `<h2>`, the underlined answer field, hint, Check answer); feedback in a `role="status"` region that is always in the page; Next card (full width on phones). **All text from `.resx`** (26 new keys, en + sv) via `data-text-*` attributes and a hidden list of orbit names + intervals; the script has none of its own and uses `textContent` only (X5). The feedback sentence is chosen by comparing the orbit before (round JSON, **`orbit` added to `StudyCardResponse`**) and after (answer JSON): moved up (R2), stayed (R5), pulled back (R4/R6), stays on Launch Pad, new star (R3, gold badge), practice ("The answer is …"). Check is disabled while the field is empty (R20) and while an answer is on its way (§16 #66); focus goes to the answer field on each card and to Next after the feedback; the answer field is described by the question and the hint. 404/409 on an answer → load a new round; 409 on a bonus round → "Finish today's mission first."; an empty round → a one-line message by mode (step 29 builds the real screens); network or server error → "Something went wrong. Reload the page…". **Until 28b**, a multiple-choice card is shown with the text field (typing the option text works) | M6, R2–R5, R20, X3, X5 | Typed round on phone + keyboard only | `add study page` |
| 28b | ✅ (2026-12-09) Multiple choice: the text field is hidden and the options (shuffled by the server, step 27) become large buttons (44 px), built by `study.js` from a `<template>` in the page (text with `textContent`, X5), in a `role="group"` named by the question; focus starts on the first option. One click answers: the option's text is sent as the answer (exact match, R20) and all options are disabled (no double submit, no second try). Afterwards the right option is marked "Correct" (green, tick) and a wrong choice "Your answer" (red, cross), using `correctAnswer` from the server; the others stay as they were. Options keep their normal colours when disabled (readable). New key `StudyOptionCorrect`; "Your answer" reuses `StudyYourAnswer` | M6, R20, X5 | Keyboard and screen reader | `add multiple choice to study` |
| 28c | ✅ (2026-12-10) The orbit path beside the round label (§8): an inline SVG drawn by the view (a quadratic curve, one node per orbit in the settings at equal steps along it, our star at the end), shown **from 768 px**, `aria-hidden`. `study.js` marks passed orbits (filled), the card's orbit (primary colour, scaled up with `transform`, named underneath) and later ones (hollow); in practice every node is passed and the star is lit gold (a fill, gold rule). The same information as **text** for screen readers and phones, after the card type: "Multiple choice · Mars, 1 month orbit" (`StudyCardOrbit`, en + sv; not in practice). Gotcha: the node coordinates are written with the **invariant culture** (`Svg()` helper in the view), because Razor writes `12,5` in Swedish, which breaks SVG | M6 | Both themes, 375 px | `add orbit path to study` |
| 29 | Split into 29a–29c (2026-12-10): the numbers must come from the server (a reload would lose anything study.js kept), so a summary service, a server-rendered Mission complete page and a round-complete screen. "Done for today" links to the card list until step 31 (like "Stop for now"); the celebrating Ping comes with S2a, the placeholder Ping until then | | | |
| 29a | ✅ (2026-12-10) `StudyService.GetDaySummaryAsync` → `DaySummary` (app day, progress, answered, moved out, new stars, has leftovers, has bonus cards, has stars); creates today's plan if needed, changes nothing else. **Counts** today's answers in the mission **and** bonus rounds, not practice (§16 #73). "Moved out" = answers that raised the orbit + cards that became stars today: a mastering answer keeps box 5 → 5 in its log, so **stars are found by `ArchivedAt` ≥ the start of the app day** (`IClock.StartOf`). Leftovers = due cards still there (R23 nudge, never a number); bonus cards = leftovers, or waiting cards while the R15 limit has room. Tests incl. the 04:00 boundary for stars and both sides of the bonus limit | M6, R15, R16, R18, R23 | Tests green | `add day summary` |
| 29b | ✅ (2026-12-10) The **Mission complete page**, `GET /Study/Complete` (`StudyController.CompleteAsync`), server-rendered from `DaySummary` via `MissionCompleteViewModel` (round size, practice round size and the 04:00 start from the settings; it picks the sentences: "15 Learn-atunities today." / "1 Learn-atunity today." / "Nothing was due today.", and "9 moved out to a wider orbit." left out when 0, positive only). Layout as the wireframe: placeholder Ping (TODO S2a), the app day in the culture ("Thursday 10 December" / "torsdag 10 december"), `<h1>` "Mission complete!", a **gold badge per new star** (the question is user text, encoded by Razor, X5), the R23 nudge (no number), three choice cards (`<h2>` each; 1 column, 3 from 992 px, buttons lined up at the bottom): **Bonus round** in the accent colour (new `.orbit-btn-accent`, 6.6:1 / 8.3:1) or **Add new cards** → `/Cards/Create` when a bonus round would be empty (R15); **Practise your stars** (the button only when there are stars); **Done for today** → the card list (TODO step 31). Opened while the mission isn't complete → redirect to `/Study`. `study.js` goes to the page when a today or bonus round comes back empty (practice keeps its "no stars" line); `StudyMissionComplete` and `StudyNothingExtra` removed (unused). 17 new texts (en + sv) | M6, R15, R16, R18, R23, X5 | Both themes, 375 px, keyboard | `add mission complete page` |
| 29c | ✅ (2026-12-10) **Round complete** screen in `study.js` + a panel in the study view. On the last card of a round the button says "Finish round"; then "Round 2 complete!" (the `<h2>` gets focus for screen readers), **no score** (§16 #74), "A perfect round!" with a gold star icon only when every card was right, "10 of 15 done today." in today's mission (nothing in bonus rounds and practice), and Next round, or after a practice round "Practise more stars" + "Back to today's mission" (→ `/Study/Complete`, which shows the summary or sends to today's mission); "Stop for now" stays in the header. Headings and messages that get focus from the script (`tabindex="-1"`) show no focus ring (a global rule: they are never reached with Tab); `.orbit-lead` is centred as a box on the centred screens (it has a max width). When the last round **completes the mission**, the page goes straight to Mission complete (the bigger celebration). A 404/409 on an answer still reloads the round without this screen. 6 new texts (en + sv) | M6, R12, R16 | Keyboard, screen reader | `add round complete screen` |
| 29d | ✅ (2026-12-10, after the phase 4 handoff) **Round numbers across visits** (§16 #77): `ReviewQueue.PositionInMission(missionSize, answered)` → `RoundPosition(RoundNumber, CardNumber, RoundSize)` (pure, table-driven tests incl. 12 → 5, 7 and 8 → 5, 3); `GetTodayRoundAsync` serves `CardsLeft` of the current round and returns the position (`StudyRound.Position`); the round JSON gets `roundNumber`, `firstCardNumber`, `roundSize` (null in bonus rounds and practice); `study.js` shows them instead of counting rounds itself. 4 new texts (en + sv) for bonus and practice labels and titles | M6, R12 | Leave after 3 answers, come back: "Round 1 · card 4 of 5" | `keep round numbers across visits` |
| 29e | ✅ (2026-12-11, during S2) **No study header during a round** (§16 #80): the header (title + "· 10 of 15", the segmented bar, Stop for now) is shown only on the round-complete screen and with a message (no stars, error, finish the mission first). During a round it is **visually hidden only** (`visually-hidden`, so screen readers keep the page's `<h1>`) and the progress text and the Stop link get `hidden` (an invisible link could still be tabbed to); `study.js` `showHeader(isShown)`. The page starts in the round state, so nothing flashes before the first card. The progress text now counts **answered** cards ("10 of 15") instead of the card on screen. "10 of 15 done today." on the round-complete screen removed (`StudyMissionProgress` gone, en + sv). Leaving mid-round: the navbar (no Stop button during a round, Niclas) | M6, R12 | Round: only the card; round complete: header with bar and Stop | `hide study header during rounds` |
| 29f | ✅ (2026-12-11, during S2) **New-star badges at most 85 characters** (§16 #81): `MissionCompleteViewModel.NewStarQuestion(question, badgeTemplate)` gives the question room = 85 − the rest of the translated badge (English 47, Swedish 51), cut at the last whole word (unless that loses more than half) with "…", never inside an emoji, no trailing comma etc. The view passes `Localizer["MissionNewStar"].Value`, so the limit holds in both languages; Razor still encodes the text (X5). The cut question is all a screen reader gets too: accepted. 10 new tests | M6, X5 | A long question's badge ≤ 85 characters | `shorten long questions in star badges` |
| 29g | ✅ (2026-12-11, during S2) **The round's segments fill in on the round-complete screen:** since 29e the bar is hidden during rounds, so S2b-1's "segment grows in" played unseen. `finishRound` now redraws the bar after showing the header with `updateProgress(answeredInRound)`: the round's segments (only those answered on this visit) are marked `is-new` with their order in `--segment-order` and grow in one after another (0.08 s apart, `animation-fill-mode: backwards` keeps each empty until its turn); at the end of round 2 of 15, segments 1–5 are already filled and 6–10 fill in. Bonus rounds and practice: the whole round fills. Answers no longer mark a segment | M6, S2 | Round complete: the round's segments fill in | `fill round segments on round complete` |

### Phase 5 – Dashboard and Constellation

| # | Step | Covers | Check before committing | Suggested commit |
|---|------|--------|-------------------------|------------------|
| 30 | `DashboardService` (mission, forecast R17, weekly summary R18, hint R19) + tests | M7 | Tests green | `add dashboard service` |
| 31 | Dashboard page. **Also (TODOs from phase 4):** remove the temporary "Study" navbar link (`_Layout.cshtml`; the dashboard's Start button opens `/Study`), and point "Stop for now" (`Views/Study/Index.cshtml`), "Done for today" / "Back to your cards" (`Views/Study/Complete.cshtml`, rename the text) at the dashboard | M7, §3 goals | Mission visible without scrolling at 375 px | `add dashboard` |
| 32 | Constellation: list + search, practice archived, re-activate (R7) | M8 | A re-activated card is due tomorrow in High Orbit (box 2) | `add constellation` |

### Phase 6 – Admin

| # | Step | Covers | Check before committing | Suggested commit |
|---|------|--------|-------------------------|------------------|
| 33 | `AdminUserService` + admin list with search (email, role, locked, card count) + tests | M10, X2 | Only admins can open it | `add admin user list` |
| 34 | Lock/unlock, delete user (with cards), give/remove Admin; never on yourself + tests | M10, X2 | Self-actions blocked | `add admin user actions` |
| 34a | Demo content files (en/sv) + `DemoAccount` entity/migration + `DemoAccountService` creating a demo user with content relative to today (R25–R26) + tests | M16 | Tests green; content reviewed by Niclas | `add demo account seeding` |
| 34b | "Try the demo" button + `/Demo/Start`: rate limiter, cap, lazy cleanup, logout deletes, demo banner (R25, R27) **Update the privacy page** (demo accounts, the 24 h demo cookie, IP-based rate limit). | M16, X16 | Click → logged in with a full dashboard; 4th start within an hour → friendly page | `add try the demo` |
| 34c | Trial restrictions (**also:** hide the navbar account button for Trial, TODO in `_LoginPartial.cshtml`, §16 #70): `CanEditCards` + `CanManageAccount` policies, read-only card list, Manage pages blocked + tests. `CanEditCards` goes on `CardsController`'s Create, Edit and Delete actions (GET and POST), and the list hides New card / Edit / Delete for Trial (until then any logged-in user can use them; no Trial accounts exist before 34b) | M16, X17 | Trial can study but gets 403 on card create/edit and Manage | `restrict trial role` |
| 34d | Admin "Create reset link" (R29) + scaffold/translate the Reset password page + tests | M10, X18 | Link works once, then fails; not offered for demo/self | `add admin password reset link` |

### Phase 7 – Polish and ship

| # | Step | Covers | Check before committing | Suggested commit |
|---|------|--------|-------------------------|------------------|
| 35 | All Swedish texts (incl. info page) + Identity pages per Q2. Also: the Swedish privacy page quotes the Login checkbox as "Remember me" and says the Personal-data pages are in English; update both when Identity is translated. Review all Swedish drafted in steps 19–20 (§16 #53) | M11 | Every page in both languages | `add swedish translations` |
| 36 | Integration tests: access rules (incl. Trial), antiforgery, lockout, demo rate limit (approve the Mvc.Testing package) | X1–X4, X6, X16, X17 | Tests green | `add access tests` |
| 37 | Accessibility + responsive pass (§14), fixes | M13 | Lighthouse/WAVE clean, keyboard only | `fix accessibility issues` |
| 38 | Security check: walk through §9, `dotnet list package --vulnerable`, runtime patch level, accepted risks agreed | §9 | Table complete | `complete security review` |
| 39 | Final deploy + migrations + live smoke test; free-tier checklist (`DEPLOYMENT.md` §8) | M14, X14 | Live site works end to end; cost 0 | — |
| 40 | README (full template) with screenshots, "Try the demo" instructions + `TESTING.md` results | M15, M16 | Fresh clone runs by following the README | `complete readme and testing docs` |
| 41 | Presentation (slides, demo script, ".NET 11 features we used" from §11) | M15 | Rehearsed 15–20 min | — |

### Should steps (only when ahead of the plan, in this order: S2 ✅ (moved first, §16 #75), S0, S5, S1, S3, S4)

| # | Step | Covers | Suggested commit |
|---|------|--------|------------------|
| S0 | `ExactSpelling` column + migration, typo-tolerant `AnswerChecker` (R24) + table-driven tests, "Almost!" feedback, setting on the card form | S0 | `add typo-tolerant answer check` |
| S5a | Sign up for a free SMTP provider (Niclas), `IEmailSender` via SMTP, settings in user secrets / App Service **Update the privacy page** (emails are sent). | S5 | `add email sender` |
| S5b | Scaffold + translate Forgot password; "Forgot password?" link on Login; test on the live site | S5 | `add forgot password` |
| S2a | Split into S2a-1–S2a-3 (2026-12-11, §16 #78) | S2 | |
| S2a-1 | ✅ (2026-12-11) `Views/Shared/_Ping.cshtml` (model: a `PingExpressions` constant) replaces the placeholder `_PingLogo`. Redrawn to match the wireframe (`component-ping.png`): primary-coloured outlines, light body, panels with grid lines, sensor dish, gold antenna tip, dark visor with light-blue eyes; drawn level and tilted −14° as one group. **All three faces are in one SVG**; `data-expression` on the `<svg>` picks the face in CSS (and the gold sparkles, only when celebrating), so S2a-2's `study.js` only changes an attribute. Navbar, landing and card tips: happy; Mission complete: celebrating, with a gentle float (on the `<svg>`: a CSS transform on the tilted `<g>` would replace its `transform` attribute) and twinkling sparkles. Reduced motion: the global rule runs each animation once in 0.01 ms, and both keyframes end where they start, so Ping stands still. `.orbit-logo` renamed `.orbit-ping`. Ping has **his own fixed colour tokens** in the shared `:root` (`--orbit-ping-line`, `-panel`, `-body`, `-visor`, `-eye`, `-gold`, `-stroke`): the light-theme colours and 1.2-unit lines in both themes (Niclas; tried first: thinner light-blue lines and a light body in dark mode, which looked washed out); the panel colour is the light primary at 20 % over the light surface made solid (`#BDCBEB`), so it doesn't turn dark on a dark page; the celebrating **star eyes are gold** with slightly blunt points (curve control points off the centre), because thin light-blue points vanished on the dark visor; the antenna tip is a gold dot without an outline. Navbar logo enlarged to 4.5rem with no gap before "Orbit" (Niclas: the SVG has room around it) | S2 | Both themes; reduced motion on → still | `add satellite mascot` |
| S2a-2 | ✅ (2026-12-11) Ping in the study feedback, beside the label (the small ✓/✗ icon stays, unlike the wireframe, §16 #78): happy after a right answer, encouraging after a wrong one, celebrating when the card becomes a star; practice the same by right/wrong. `study.js` only sets `data-expression` (a small map from its verdict to the `PingExpressions` values). The feedback is now a box with the card radius instead of a pill (multi-line text beside a 4.5rem Ping); the ✓/✗/star badge shrank to 1.5rem and sits inline before the label. No motion in the feedback yet (S2b). On the gold new-star box the celebrating Ping's gold sparkles are faint: accepted | S2 | `add ping to study feedback` |
| S2a-3 | ✅ (2026-12-11) `wwwroot/favicon.svg`: the happy Ping, **one icon for both themes** (Ping's colours are fixed, §16 #78), linked in `_Layout.cshtml` (the Identity pages use it too) with `asp-append-version` so browsers fetch a changed icon. Simplified for 16–32 px: no line and dot under the visor (too small to see, Niclas), lines 2.4 units (grid lines 1.4), the visor a little taller with the eyes centred. The colours are written in the file (a favicon can't read `site.css`): keep them in step with the `--orbit-ping-*` tokens. Safari supports SVG favicons from Safari 26 but **prefers an ICO when there is one** (WebKit bug 315573), so `favicon.ico` is replaced by a **Ping ICO** (16/32/48 px, made by Niclas from `favicon.svg`; Niclas chose this over deleting it) and linked with `sizes="32x32"`: browsers that read SVG icons pick the SVG, Safari the ICO, both Ping. Manual checks: `TESTING.md` "Ping (mascot)" | S2 | `add ping favicon` |
| S2a-4 | ✅ (2026-12-11, after S2b-1) **Ping speaks the feedback** (§16 #82): a feedback zone (always in the page) holds the speech bubble (the `role="status"` live region, unchanged) and below it a row with Next on the left and a big Ping on the right (8rem, 10rem from 768 px: `--orbit-feedback-ping-size`, enlarged by Niclas), hidden until an answer. The bubble's tail is a square turned 45° (`::after`, inheriting the bubble's fill and border colour) above Ping's middle. The verdict class moved from the bubble to the zone (`is-correct/-wrong/-star`), so the bubble and Ping both follow it. Ping stands on the page now, so his celebrating sparkles are gold again (the dark override from S2b-1 is gone). The star burst is a ring from Ping's middle to his edges (the ring is now `_StarBurst`'s default direction set); not further, because Ping is at the page's right edge and `overflow-x: clip` would have cut the Next button's focus ring. Next is no longer full width on phones: it fills the room left of Ping | S2 | `let ping speak the feedback` |
| S2a-5 | ✅ (2026-12-11) Feedback tweaks (§16 #83): a right answer's bubble **fades in** like a wrong one (only a new star pops; Ping's hop is the celebration); the bubble uses the navbar's plain radius (`--orbit-radius-navbar`, 22 px) instead of the card's tucked corner; the icon badge is **19 × 19 px** (was 24; the icon inside unchanged, `vertical-align` −0.125rem, centred on the label by eye); the star-burst stars are **1.25rem** (was 0.75rem; the ring still ends at Ping's edges, so a star sticks out at most 10 px past the page content, inside the side padding) | S2 | `tweak study feedback` |
| S2b | Split into S2b-1–S2b-2 (2026-12-11, §16 #79). Celebrations per correct answer, round and goal: the feedback (`study.js`), the round-complete panel (a little extra for "A perfect round!") and the Mission complete page; all off or toned down under `prefers-reduced-motion` | S2 | |
| S2b-1 | ✅ (2026-12-11) Answer celebrations (all CSS, in a "Celebrations (S2b)" section of `site.css`): the feedback fades in (wrong: calm) or pops in (right, new star); Ping hops after a right answer; the segment an answer filled grows in (`study.js` marks it `is-new`, the only JS change; **moved to the round-complete screen in 29g**, since 29e hides the bar during rounds). **New star:** Ping's sparkles in the badge's dark text colour on the gold box (gold on gold barely showed), twinkling twice, and a burst of 8 gold stars from Ping fanned **upwards out of the gold box**. The burst is a reusable partial `_StarBurst.cshtml` (the place, distance and directions come from the CSS where it is used: `--burst-distance`, `--burst-x/y`). The feedback animations restart by themselves because the box is hidden between cards. Reduced motion: the global rule makes every animation instant and the bursts are hidden (`display: none`) | S2 | `add answer celebrations` |
| S2b-2 | ✅ (2026-12-11) Round and mission celebrations (CSS + `_StarBurst`, no JS): the **round-complete heading pops in** (the panel is hidden during rounds, so it pops every time); **"A perfect round!"** grows with the heading (16 px on phones up to 22 px, the star icon 1.5em; Niclas: it looked too small next to the 40 px heading); the gold star turns into place (`star-turn`, from −180° and small) and a small ring of stars bursts around it after it lands; **Ping (10rem) above the full-width button(s) on phones, to their right from 768 px** (Niclas; `order` moves him first on phones only, he is decoration so the reading order doesn't matter): happy, celebrating after a perfect round (`study.js` sets it; standing still); **Mission complete**: one bigger burst around the celebrating Ping 0.3 s after the page opens, as a **flat ring** (7rem wide, 4.5rem high: the new optional `--burst-distance-y`, so the top stars don't reach the navbar), on top of the float and twinkle. The float now moves **only the satellite** (a new `ping-satellite` group in `_Ping.cshtml`, around the tilted group, whose `transform` attribute a CSS transform would replace); the sparkles stay put and only twinkle (Niclas). The float goes **down** 3 viewBox units (about 6–7 px) and back: going up cut off the antenna tip, which almost touches the top of the SVG (anything outside the viewBox is clipped). Reduced motion: the bursts are hidden, the heading and star appear at once (the star's animation is off, because the global rule keeps its delay) | S2 | `add round and mission celebrations` |
| S1a | Research + choose an AI provider (free tier?), security review (X15) | S1 | — |
| S1b | `IAnswerJudge` with an AI implementation behind `AnswerChecker`; per-card "exact spelling" flag | S1 | `add ai answer checking` |
| S3 | Matching card type | S3 | `add matching cards` |
| S4 | Teacher role + lesson plans | S4 | (split when planned) |

### Needs from Niclas

| Before step | What |
|-------------|------|
| 2a, 2b | Approval of the colours/fonts, then of the wireframes |
| 4 | ✅ Removed `Microsoft.Data.SqlClient.Extensions.Azure` (2026-12-01) |
| 5 | ✅ Approved `Microsoft.Extensions.TimeProvider.Testing` (2026-12-01) |
| 7 | Azure account signed in; follow `docs/DEPLOYMENT.md` to create resources (Claude guides) |
| 17 | Admin email + password in user secrets (dev) and App Service settings (prod) |
| 20c | ✅ Privacy page: region confirmed (app and database both in Sweden Central, 2026-12-05); no contact section (decided 2026-12-10, §16 #76) |
| 21 | ✅ Approved `Microsoft.EntityFrameworkCore.Sqlite` for tests (2026-12-06, moved forward from step 25) |
| 26a | `MakeLastReviewedAtConcurrencyToken` (empty migration): ✅ applied locally (2026-12-10); on Azure with the publish after S2 |
| S2a | ✅ The mascot's three expressions approved during S2 (2026-12-11), after the changes in §16 #78 |
| S2a-3 | ✅ A Ping `favicon.ico` (16, 32 and 48 px in one file) converted from `Orbit/wwwroot/favicon.svg` with RealFaviconGenerator (2026-12-11) |
| 34a | Review the demo card texts (English + Swedish) |
| 35 | Check the Swedish texts |
| 36 | Approve `Microsoft.AspNetCore.Mvc.Testing` |
| 40 | Screenshots |

---

## 13. Deployment

Full click-by-click guide: **`docs/DEPLOYMENT.md`**. Summary:

0. **Address:** live at `https://orbit-h5g8baetb2dta8gq.swedencentral-01.azurewebsites.net/` (first deploy 2026-12-03).
   Planned: `https://orbit.niclashugdahl.dev` (Cloudflare) → redirects to the
   app's `*.azurewebsites.net` address, because F1 can't bind custom domains
   (Proposed, `docs/DEPLOYMENT.md` §9).
1. **Host:** Azure App Service, **Free F1** plan, **Windows**, runtime **.NET 11**,
   resource group `rg-orbit`, region **Sweden Central** for both the app and the database (confirmed 2026-12-05; the privacy page says so). HTTPS
   only. **Application Insights off.**
2. **Settings (names only):** connection string `DefaultConnection` (type
   SQLAzure); app settings `Seed__AdminEmail`, `Seed__AdminPassword` (later
   `Ai__ApiKey`). `ASPNETCORE_ENVIRONMENT` stays Production. The `Time` and
   `Scheduler` settings are not secret and come from `appsettings.json`; one can be
   overridden in App Service with e.g. `Scheduler__RoundSize`.
3. **Database:** Azure SQL Database **free offer**, "Auto-pause the database
   until next month", SQL authentication, firewall: Azure services + Niclas's
   IP. Tables created with `dotnet ef database update --connection "…"` from
   Niclas's PC **before** publishing code that adds a migration (decided
   2026-12-04: our migrations only add, so the old code keeps working; the
   other order gives 500 errors until the tables exist). Development uses LocalDB
   (separate database).
4. **After each deploy:** open the site (first load can take 30–60 s), register
   a test user with a placeholder email, create and answer a card, check Log
   stream if anything fails, check free vCore seconds remaining.
5. **Before the presentation:** open the site ~5 minutes early to wake the app and
   the database.
6. **Production status (2026-12-05):** the live site still runs the step-7b code. The
   Azure database has only the Identity tables and **no users** (checked with the
   Query editor 2026-12-05). Not applied there yet: `AddCards`,
   `AddReviewLogsAndDailyPlans`, `AddRoles`. **Next deploy:** apply the migrations
   first (`docs/DEPLOYMENT.md` §4), then publish, then seed the first admin with
   `Seed__AdminEmail` / `Seed__AdminPassword`, log in once, and delete both settings
   (`docs/DEPLOYMENT.md` 3.4).

The repo is **public** (MIT license). It may be made private later if the project
goes commercial. Never commit connection strings or
passwords. Secrets live in user secrets (dev) and App Service settings (prod).

---

## 14. Accessibility checklist

- `lang` on `<html>` follows the selected culture (`en` / `sv`); meaningful
  `<title>` and meta description on every page
- Landmarks, exactly one `<h1>` per page, no skipped heading levels
- `alt` text on images; `aria-hidden="true"` on the decorative mascot and icons;
  labels on icon-only buttons (flags: "Svenska" / "English"; theme toggle)
- Every input has a label. Errors use `aria-invalid` and `aria-describedby`
- Visible `:focus-visible` on everything that can be focused; the whole study
  flow works with keyboard only (Enter submits, Tab moves between options)
- Contrast at WCAG AA in **both** themes. Colour is never the only signal
  (correct/wrong also has an icon + text)
- Tap targets at least 44 px. `prefers-reduced-motion` respected
- Study feedback is announced to screen readers (`aria-live="polite"` region)
- Multiple-choice options are real `<button>`s (or radio buttons in a fieldset
  with a legend)
- Tested with keyboard only, Lighthouse and WAVE
- *Noted in phase 3, check in step 37:* the card form's server errors are MVC's
  `asp-validation-for` spans, not yet linked with `aria-invalid` / `aria-describedby`;
  the chosen answer-type pill is shown by background + border colour (check that it
  is clear enough without colour vision, e.g. add a check mark)

---

## 15. Risks

| Risk | Mitigation |
|------|------------|
| **Scope** is too large for 2.5 weeks, solo | Must / Should / Could tiers (§4). Should features only when ahead. Dated build plan (§12), feature freeze 16 Dec |
| **New versions** of .NET 11 / ASP.NET Core 11 differ from older tutorials | Follow the current docs, flag .NET 11 differences (CLAUDE.md), pin versions (§11) |
| **Azure free-tier limits**: F1 CPU quota, SQL vCore seconds | `docs/DEPLOYMENT.md` checklist, LocalDB for development, no DB timers, budget alert |
| **Cold start during the demo** (app asleep + DB paused) | Open the site 5 minutes early; `EnableRetryOnFailure`; a backup screen recording of the main flow |
| **Identity UI pages are not localized** out of the box | Open question 2; scaffold only the pages we need |
| **Time-zone/day-boundary bugs** | One central `AppDay`/`IClock`, UTC storage, DST unit tests |
| **Scheduling bugs** that only show after days or weeks | Pure, test-first logic with a fake clock; tests can "jump" months ahead |
| **Swedish translations** take longer than expected | All texts in `.resx` from the start; translation in one step (35) |
| **No email service:** password reset by email isn't possible | Accepted for MVP; admin can delete/recreate accounts (Q1) |

---

## 16. Review decisions and open questions

### Decided

| # | Date | Decision |
|---|------|----------|
| 1 | 2026-11-30 | Core logic: modified Leitner system based on spacing/testing research (`science-research.md`) |
| 2 | 2026-11-30 | Orbits 1-3-7-14-30-90 days; no 21-day box; no endless 60-day box. Correct at 90 days → auto-archive |
| 3 | 2026-11-30 | Wrong → down one orbit and back tomorrow; wrong again → down another orbit |
| 4 | 2026-11-30 | All card types advance the same way (simplicity), although multiple choice can be guessed |
| 5 | 2026-11-30 | Fuzz ±10% on intervals ≥ 7 days, in the MVP |
| 6 | 2026-11-30 | Dynamic daily goal from the add rate, 10–50 in multiples of 5, waiting room, invisible overflow; no backlog numbers shown |
| 7 | 2026-11-30 | Rounds of 5; partial last round only when there aren't enough cards; celebrations per correct answer, round and goal (S2) |
| 8 | 2026-11-30 | Extra new cards per day limited to half the goal (whole rounds, minimum 5). Free practice never moves cards |
| 9 | 2026-11-30 | Re-activated cards go to orbit 2, relearning, due tomorrow |
| 10 | 2026-11-30 | SM-2 = Could / future; FSRS = future-improvement slide |
| 11 | 2026-11-30 | No decks. API requirement met by our own JSON endpoints |
| 12 | 2026-11-30 | Simple layered architecture in one project + test project |
| 13 | 2026-11-30 | .NET 11 (STS), SQL Server (LocalDB / Azure SQL), Bootstrap |
| 14 | 2026-11-30 | Name **Orbit** (same in both languages), space theme, cards = "Learn-atunities" in both languages for now |
| 15 | 2026-11-30 | Mascot: original satellite SVG |
| 16 | 2026-11-30 | App time zone Europe/Stockholm, a day starts at 04:00, timestamps in UTC |
| 17 | 2026-12-01 | Hosting: Azure App Service F1 + Azure SQL free offer; Log stream only, no App Insights/Log Analytics |
| 18 | 2026-12-01 | Daily plan stored per user and day (`DailyPlan`) so the goal and new cards are fixed for the day (R11) |
| 19 | 2026-12-01 | Bonus rounds serve leftover due reviews before new cards (R15) |
| 20 | 2026-12-01 | No email confirmation: registration as easy as possible (recruiters should be able to try the app) |
| 21 | 2026-12-01 | Identity pages: Login, Register, Logout translated; the rest English (C9) |
| 22 | 2026-12-01 | Forecast capped at the goal (R17) + gentle catch-up nudge without numbers (R23). Simulations show the backlog clears by itself after a break or a burst; the nudge helps it along |
| 23 | 2026-12-01 | Weekly summary = calendar week Mon–Sun (R18) |
| 24 | 2026-12-01 | Orbit names confirmed: Launch Pad, Low Orbit, High Orbit, The Moon, Mars, Jupiter |
| 25 | 2026-12-01 | Card type can't be changed after creation (R22) |
| 26 | 2026-12-01 | Repo public, MIT license |
| 27 | 2026-12-01 | Colours and fonts are decided before the wireframes (step 2a → 2b) |
| 28 | 2026-12-01 | **Try the demo** (M16): one-click temporary personal demo accounts with the `Trial` role (not a shared account with public credentials), with lazy cleanup and abuse limits to protect the free tier (R25–R27) |
| 29 | 2026-12-01 | **Smart answer check without AI** (S0, R24) accepted, first in the Should order |
| 30 | 2026-12-01 | Mascot name: **Ping** the satellite |
| 31 | 2026-12-01 | Free practice only for mastered (Constellation) cards (R16): practising cards still in orbit would undermine spacing |
| 32 | 2026-12-01 | Demo resumes from a persistent cookie for up to 24 h (R28) instead of creating a new demo |
| 33 | 2026-12-01 | Feature freeze 16 Dec; 17 Dec finishing touches; presentation 17 or 18 Dec |
| 34 | 2026-12-01 | Remainders of 1–2 cards join the previous round (rounds of up to 7, R12) |
| 35 | 2026-12-01 | Empty answers are not accepted and never count as wrong (R20) |
| 36 | 2026-12-01 | Admin can help a user who forgot their password (M10); "Forgot password?" by email is Should S5 (free SMTP provider) |
| 37 | 2026-12-01 | Info page gets an "On this page" sidebar (desktop) / collapsible menu (phone) |
| 38 | 2026-12-01 | Admin password help = one-time reset **link** (R29), not a default password |
| 39 | 2026-12-01 | Emails (S5) will be sent from Niclas's own domain `niclashugdahl.dev` (DNS at Cloudflare) through a free SMTP provider with SPF/DKIM/DMARC set up; Cloudflare Email Routing (free) can receive replies |
| 40 | 2026-12-01 | Colour tokens (light v2 + dark), fonts Lexend + Atkinson Hyperlegible (self-hosted), gold rule (§8) |
| 41 | 2026-12-01 | Passwords: Identity's complexity rules + minimum 8 characters (stricter than the default 6; NIST's 15 judged too hard for children) (X7) |
| 42 | 2026-12-01 | Identity pages are scaffolded with `dotnet scaffold` in a throwaway project and only the needed pages are copied (§11), because the old scaffolder has no .NET 11 version |
| 43 | 2026-12-01 | Our Register page has no email-confirmation code (no sender, no confirmation); the user is signed in directly after registering |
| 44 | 2026-12-01 | Retries via `UseSqlServer(..., sql => sql.EnableRetryOnFailure())`, not `UseAzureSql` (EF Core 9+), so dev (LocalDB) and production run the same code |
| 45 | 2026-12-01 | Step 7 split into 7a (code, commit) and 7b (Azure resources and first deploy, by Niclas) |
| 46 | 2026-12-02 | (Confirmed 2026-12-03) A mastered card gets `NextReviewDate = null` (R3), so an archived card never has a stale due date. Queries for the waiting room must also filter `IsArchived = false` |
| 47 | 2026-12-02 | (Confirmed 2026-12-03) No `ISpacedRepetitionScheduler` interface yet (mentioned in `science-research.md` §3). `LeitnerScheduler` is the only scheduler; add the interface when SM-2 (Could) is built, so there is no abstraction with a single implementation |
| 48 | 2026-12-03 | (Confirmed 2026-12-03) R9's "5 × round(2 × addRate)" is computed as RoundSize × round(addRate × ReviewsPerNewCard ÷ RoundSize). Same result with today's values (5 and 10); `science-research.md` §4 calls the 10 configurable, so it is a `Scheduler` setting instead of a hidden constant |
| 49 | 2026-12-03 | (Confirmed 2026-12-03) R20 composes Unicode (NFC) on both sides before comparing, so "å" typed as one character and "a" + a combining ring are the same letter. Text with broken Unicode (which `Normalize` can't handle) is compared as it is and is simply wrong, never an error |
| 50 | 2026-12-03 | (Confirmed 2026-12-03) R20 also ignores the typographic quotes “ ” ‘ ’ at the start and end of an answer (Swedish uses ” ”, and phone keyboards often insert ’ instead of ') |
| 51 | 2026-12-04 | Roles are created by an EF migration (`HasData`), not at startup, and the admin seeder only runs while the `Seed` settings are set (remove them after the first admin exists). Reason: a startup database call would wake the free Azure SQL database on every cold start, and would crash the whole site while the database is paused at the free limit. An admin has both `User` and `Admin`. Accounts registered before step 17 have no role and are deleted by Niclas (test accounts only) |
| 52 | 2026-12-04 | **Long-form pages** (How it works, Privacy) are **localized views** (`HowItWorks.cshtml` + `HowItWorks.sv.cshtml`), not `.resx`: whole paragraphs with normal Razor markup are easier to write, read and translate, and a missing Swedish view falls back to English. Short UI text (buttons, labels, headings in app screens, the landing page) stays in `.resx`. CLAUDE.md needs a matching exception (Niclas) |
| 53 | 2026-12-04 | Swedish texts are drafted by Claude **with each page** (not all in step 35), so the flag works everywhere and the `.resx` translation test stays strict. Niclas reviews all Swedish in step 35 |
| 54 | 2026-12-05 | The six **orbit names** (Launch Pad … Jupiter) stay in **English** in the Swedish UI too (space names, like a brand). The common word "orbit" (omloppsbana), the intervals (1 dag, 3 veckor) and "Constellation" (stjärnbild) are translated, so Swedish sentences read naturally. Done in `SharedResource.sv.resx` with a comment on each name |
| 55 | 2026-12-06 | `Microsoft.EntityFrameworkCore.Sqlite` (in-memory, tests only) approved in **step 21** instead of 25, so the card service's ownership rules (X1) are tested against a real database in the same commit |
| 56 | 2026-12-06 | The Cards list (`/Cards`) shows **active cards only** (waiting room + in orbit); mastered cards are listed and managed in the Constellation (step 31). Edit and delete by id still work for any own card |
| 57 | 2026-12-06 | Async test methods also end in `Async` (`CreateAsync_NewCard_GoesToWaitingRoomAsync`): the build's naming rule applies to every async method, and following it beats an `.editorconfig` exception for tests |
| 58 | 2026-12-07 | Card list paging is Previous / "Page 2 of 5" / Next instead of the wireframe's numbered buttons (they don't fit on a phone once there are many pages). The wireframe's count line "64 Learn-atunities in orbit" is **kept** (Niclas): it counts all active cards, waiting room included, and is hidden while searching (a count of matches would look like the total). Revisit before the deadline (Still open #9) |
| 59 | 2026-12-08 | `TESTING.md` "Test results" has **one row per phase** (the full run at the end of the phase, written in the handoff), not one per step: the per-step log had grown too long to read (Niclas). Tests are still run after every step |
| 60 | 2026-12-08 | Deleting: a **dialog** with JavaScript (Bootstrap modal, focus starts on Cancel and goes back to the Delete button), the confirmation **page** without it (Niclas). Both post to the same action. Button icons are **Bootstrap Icons** "pencil" and "trash3" (Niclas), copied as SVG path data, not the icon font or package |
| 61 | 2026-12-08 | Async controller actions end in `Async` too (`IndexAsync`, `CreateAsync`); MVC drops the suffix, so routes, `asp-action` and `Url.Action` use the plain name ("Index"), and `RedirectToAction` takes `"Index"`, never `nameof(IndexAsync)`. When a GET and a POST have the same parameters, the POST gets its own C# name plus `[ActionName]` (`DeleteConfirmedAsync`). A Razor local function that contains a tag helper must be async, so row links use `Url.Action`. **Razor always writes `data-*` attributes** (a null value becomes `""`; only normal attributes like `class` are left out when null), so never switch a `data-*` marker on and off with null: write it only where it belongs (bug fixed after step 24b, `TESTING.md`) |
| 62 | 2026-12-08 | The card list shows **cards on every screen size** (no table): they are cards, so they look like cards (Niclas). 1 column on phones, 2 on tablets, 3 on small and 4 on large computers. In each card the type is an eyebrow label at the top; Orbit and Next visit stay under each other (side by side looked worse). Differs from the `your-cards.png` wireframe, which has a table |
| 63 | 2026-12-08 | (Confirmed 2026-12-08) R9's "cards added in the last 14 app days" = today and the 13 app days before it (from 04:00 Stockholm on day −13), counting every card the user still has, mastered ones included (deleted cards are gone and no longer count). With a plan made early in the day, today's cards hardly matter either way |
| 64 | 2026-12-08 | Two requests creating the same day's plan (a second tab, a double click): no lock or hand-written transaction. The unique index `(UserId, AppDate)` is the guard; the plan and its introduced cards are one save, so the losing request's save is rolled back as a whole. The service catches `DbUpdateException`, clears the change tracker (the failed changes would otherwise be saved again by the next `SaveChanges`) and reloads the winning plan; when no plan exists the error was something else and is rethrown. Provider-neutral (no SQL Server error numbers 2601/2627), so the same code is tested on SQLite |
| 65 | 2026-12-08 | **Bonus rounds introduce new cards when they are answered, not when the round is loaded.** `GET` round only lists the candidates (leftover due cards first, then the oldest waiting cards up to the remaining limit); the answer (`POST`, antiforgery) moves the card out of the waiting room and raises `DailyPlan.ExtraNewIntroduced` in the same save. Reason: no state changes on GET (X3), and reloading the page must not use up the bonus limit. Creating today's plan on a GET stays (R11): it is idempotent (Accepted risks, §9) |
| 66 | 2026-12-08 | **Double submits:** `Card.LastReviewedAt` is a concurrency token (every answer changes it), so of two simultaneous answers to one card only the first is saved; the second gets `DbUpdateConcurrencyException` and the API answers **409** ("already answered"). The disabled submit button in `study.js` is only a convenience, not the protection. Empty migration (snapshot only), step 26a |
| 67 | 2026-12-08 | **The server checks the client's `mode`, it never trusts it** (R21): *Today* = the card is due and the mission isn't complete; *Extra* = the mission is complete and the card is a leftover due card or a waiting card while the bonus limit has room; *Practice* = mastered cards only. A card that is missing, someone else's, or not answerable in that mode → **404** (X1, the same answer for all). The right card in the wrong mission state (Today after the mission is complete, Extra before) → **409**. Answers are never silently moved to another mode |
| 68 | 2026-12-08 | Still open #5 (UTC on read) stays open: step 26 sends only `DateOnly` dates, no timestamps |
| 69 | 2026-12-08 | Free practice (R16) picks its 10 random cards with the injected `IRandomSource` (shuffled in the service), not SQL `NEWID()`, so tests are deterministic |
| 70 | 2026-12-10 | **Navbar (Niclas):** the email is no longer shown (it took a lot of room for little benefit). The account pages (change email/password, delete the account, §6) are reached through a **round person-icon button** next to Log out, like the theme toggle (label "Manage your account" for screen readers and as a tooltip). The full navbar shows from **992 px** (`navbar-expand-lg`); tablets get the toggler. The button will be hidden for Trial users in step 34c |
| 71 | 2026-12-10 | **Colours adjusted (Niclas):** dark `--orbit-bg` lighter, `#161C33` → `#1A2140`; light `--orbit-surface` a little darker, `#E8EEF8` → `#E2E9F5`. Every text colour still passes WCAG AA on both (lowest: light success green 5.0:1 on surface, dark primary 6.8:1 on bg); the cards stay lighter than the page in both modes, so the layers still read. Note (unchanged by this): light success/danger text is below 4.5:1 on `--orbit-surface-2` (4.2 / 4.4), so never put them there |
| 72 | 2026-12-10 | **Dark surfaces lighter (Niclas),** so cards and fills stand out from the lighter page (#71): `--orbit-surface` `#1F2746` → `#252F55` (step from the page 1.08 → 1.21), `--orbit-surface-2` `#29335C` → `#2E3966` (1.29 → 1.42). The lightest surface-2 that keeps input borders ≥ 3:1 and primary text ≥ 4.5:1 (`#313D6C` would fail both). The §8 contrast ranges are now all measured over bg, surface and surface-2 (they were mixed before) |
| 73 | 2026-12-10 | **Day summary numbers (Niclas):** "N Learn-atunities today" counts today's answers in the mission and in bonus rounds; free practice is not counted (it changes nothing). "Moved out to a wider orbit" = the answers that raised a card's orbit or made it a star. Positive only, like R18: nothing about wrong answers |
| 74 | 2026-12-10 | **Round complete shows no score** (proposed by Claude, confirmed by Niclas 2026-12-10). Every round ends with "Round N complete!" and the mission progress. Reasons: R13 serves relearning and low-orbit cards first, so early rounds are the hardest by design and a low score would mostly reflect the schedule; 5 cards is too few for a meaningful rate; R18 and the no-stress rule keep the UI positive; each wrong answer already showed the right answer. Plus one extra line "A perfect round!" when every card in the round was right (users who miss some never see a "bad" message) |
| 75 | 2026-12-10 | **S2 (mascot + celebrations) before S0 and S5** (Niclas): phase 4 finished a day early, and S2 adds most to the experience right after the study screens it decorates were built. New Should order: S2, S0, S5, S1, S3, S4. Phase 5 still starts Fri 11 Dec; if S2 runs late, it stops and phase 5 comes first (Musts before Shoulds) |
| 76 | 2026-12-10 | **No contact section on the Privacy page** (Niclas): this is a school project, so no real contact details are published, and an invented example address would be misleading. Users can download and delete their own data themselves (Identity's Personal data page, linked on the Privacy page). The only thing that needs a person is a forgotten password (an admin's reset link, R29), and there is no published way to reach the admin: accepted (§9 Accepted risks). S5 (Forgot password by email) would remove that need |
| 77 | 2026-12-10 | **Round numbers survive leaving the study page** (Niclas found it while testing: after a break it said "Round 1" again). The rounds of today's mission are derived from its size (answered + remaining) with R12, and the position from the answered count (`ReviewQueue.PositionInMission`); a round left halfway is finished first (only its remaining cards are served). Bonus rounds and practice show "Bonus round · card 2 of 5" / "Practice · card 3 of 10" and "Bonus round complete!" / "Practice round complete!" instead of a number that would restart at 1. "A perfect round!" only when the whole round was answered in one visit (the answers before a break aren't known in the browser). If a due card is deleted mid-mission, the mission shrinks and the numbers adjust: harmless |
| 78 | 2026-12-11 | **Ping (Niclas):** (1) redrawn to match the wireframe `component-ping.png` (the phase 2 placeholder was not accurate). (2) In the study feedback Ping sits beside the label **and the small ✓/✗ icon stays** (the wireframe shows Ping instead of the icon), because Ping's face is too subtle to be the "icon" in colour + icon + text (§8). (3) Ping is also the favicon now (S2a, not phase 7): one SVG for both themes, since (4) makes Ping's colours fixed. (4) Ping keeps his **light-theme colours in both themes** (fixed `--orbit-ping-*` tokens): the dark theme's light-blue outlines looked too thick, and a light body with them looked washed out. (5) Motion in S2a: only the celebrating Ping on Mission complete floats and its sparkles twinkle; the logo stays still; anything bigger is S2b |
| 79 | 2026-12-11 | **Celebrations (S2b, Niclas):** short (under a second), run once, nothing loops except the Mission complete float and twinkle (S2a-1); no confetti for now. A wrong answer gets no celebration, only a calm fade-in. On the gold new-star box, Ping's sparkles use the badge's dark text colour (to try: they are small, so they may have to be hidden there instead), and the star burst flies upwards out of the box, where gold shows |
| 80 | 2026-12-11 | **No study header during a round (Niclas):** "Today's mission · 6 of 15", the segmented bar and Stop for now take room, and "3 of 50" could feel stressful (the no-stress rule). They are shown only on the round-complete screen (where "Today's mission · 10 of 15" with the bar replaces the "10 of 15 done today." sentence) and with a message. During a round only the card shows; the way out is the navbar |
| 81 | 2026-12-11 | **New-star badges at most 85 characters in total (Niclas):** a long question made the gold badge on Mission complete long and messy. The question is cut (whole words, "…") so the whole sentence, "“…” became a star in your Constellation", fits in 85 characters in each language |
| 82 | 2026-12-11 | **Ping speaks the feedback (Niclas):** instead of a small Ping inside the feedback box, a much bigger Ping on the right with the feedback in a speech bubble above him, as if he says it, and Next to his left. This also settles #79's sparkle question: Ping isn't on the gold box any more, so his sparkles stay gold |
| 83 | 2026-12-11 | **Feedback tweaks (Niclas):** no pop on a right answer (with Ping's hop it was too much; a gentle fade like a wrong answer), bigger star-burst stars, a plain-radius bubble that matches the navbar instead of the signature tucked corner, and a smaller 19 px icon badge |

### Still open – do not invent answers

1. **Presentation date:** 17 or 18 Dec.
2. **Custom domain `orbit.niclashugdahl.dev`:** the F1 plan can't bind a custom
   domain. *Proposed:* a free Cloudflare redirect to the `azurewebsites.net`
   address (`docs/DEPLOYMENT.md` §9). Alternatives: a Cloudflare Worker proxy
   (keeps the nice address, C11) or a paid plan (B1). Niclas decides.
3. **Swedish name for "Learn-atunities":** revisit before the deadline (C8).
4. **Demo limits** (R27: 3 starts per IP per hour, 50 active accounts, 24 h):
   *Proposed* values, adjustable in config.
5. **UTC on read:** EF Core reads `datetime2` back as `DateTimeKind.Unspecified`, not
   `Utc`. Harmless while we only store timestamps; decide how to handle it (for example
   a value converter that marks them as UTC) before the first timestamp is shown or sent
   as JSON (step 26 or 30). *2026-12-08:* step 26 sends no timestamps (only `DateOnly`
   dates), so this stays open until a timestamp is actually shown, maybe never in the MVP.
6. ~~**`wwwroot/js/site.js`**~~ ✅ Resolved 2026-12-05: the template's empty script and its `<script>` tag
   were removed.
7. **`OrbitInterval` name:** since step 20c it also turns cookie lifetimes into words.
   *Optional:* rename it (e.g. `DurationInWords`) in a separate refactor commit.
8. ~~**CLAUDE.md vs §16 #52**~~ ✅ Resolved 2026-12-05: CLAUDE.md now has the exception for
   long-form pages (localized views).
9. **Count line on the card list** ("64 Learn-atunities in orbit", §16 #58): it includes
   waiting-room cards, which is close to the no-stress rule (never show waiting-room counts).
   Kept for now (Niclas, 2026-12-07); revisit before the deadline: keep, count only cards in
   orbit, or remove.

---

## 17. Definition of done

- [ ] All requirements in §1 are ticked
- [ ] All Must features (§4) work **on the deployed site**
- [ ] The main flow works from start to finish: register → create cards →
      study today's mission (incl. a wrong answer and its retry the next day,
      checked with a fake clock in tests) → see the dashboard → master a card
      (tests) → re-activate it
- [ ] Data is still there after a restart / redeploy
- [ ] Bad input is handled everywhere: empty, too long, wrong type, unknown
      mode, someone else's id
- [ ] Every risk in §9 has its prevention in place, access rules (§6) are tested,
      the dependency check is clean, no secrets or real personal data in the repo
- [ ] Tests pass, `dotnet build` has no warnings, `dotnet format
      --verify-no-changes` is clean
- [ ] Responsive at 375 / 768 / 1024 / 1440 px, in both themes and both languages
- [ ] Accessibility checked (§14)
- [ ] Hosting cost is 0 kr (free-tier checklist in `docs/DEPLOYMENT.md`)
- [ ] README and `TESTING.md` complete; a fresh clone runs by following the README
- [ ] "Try the demo" works on the live site; demo accounts are cleaned up
- [x] ERD + architecture diagram in `docs/diagrams/`
- [ ] Deployed; repo and live links work; presentation ready; submitted

---

## 18. Later, if there is time

Not in scope now. Listed so today's design doesn't block them.

- *AI answer checking (S1):* plugs in behind `AnswerChecker` as an
  `IAnswerJudge`; needs a per-card "exact spelling" flag (one new column).
- *Matching cards (S3):* a new `CardType` value; pairs could reuse `CardOption`
  (text + partner text) or get their own table.
- *Teacher role (S4):* a `Teacher` role; `LessonPlan` (teacher, name),
  `LessonPlanItem` (day offset, card template), `LessonPlanAssignment` (plan,
  student, start date). Assigned cards go into the student's waiting room and
  count in the add rate (R9), so the load balancing works automatically.
- *SM-2 (C4):* a second `ISpacedRepetitionScheduler`; needs `EaseFactor` on
  `Card` and a self-rating step.
- *Per-user time zone (C6):* a cookie with the browser's time zone; `AppDay`
  already takes the zone as a parameter.
- *Tutorial cards / categories (C1, C2):* seed data inserted into a new user's
  waiting room.
