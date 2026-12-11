# Orbit – flashcards that plan your reviews for you

**Add what you want to remember. Orbit decides when you see it again, based on the science of forgetting.**
Solo final project (3 weeks) of the C# / .NET full-stack course: an ASP.NET Core MVC web app on **.NET 11**.
<!-- TODO: add the school/course name if wanted -->

> **Try it without signing up:** click **Try the demo** on the start page. You get your own temporary
> demo account with cards that are ready to study. It is deleted after 24 hours or when you log out.
<!-- TODO: confirm when M16 is built (step 34) -->

![Orbit shown on a phone, a tablet and a desktop screen](readme-assets/screenshots/am-i-responsive.png)
<!-- TODO: take an "Am I Responsive" screenshot when the site is finished -->

Link to live website: [Orbit](https://orbit-h5g8baetb2dta8gq.swedencentral-01.azurewebsites.net/)
<!-- TODO: switch to orbit.niclashugdahl.dev if the Cloudflare redirect is set up (open question, PROJECT_CONTEXT §16) -->

> 🚧 **Work in progress** (December 2026). Sections marked with a TODO describe the plan and are
> updated as each feature is built. The full plan is in [`docs/PROJECT_CONTEXT.md`](docs/PROJECT_CONTEXT.md).

<hr>

## Table of contents

* [User Experience (UX)](#user-experience-ux)
    * [Target audience](#target-audience)
    * [User stories](#user-stories)
        * [Site owner goals](#site-owner-goals)
        * [Learner goals](#learner-goals)
        * [Admin goals](#admin-goals)
        * [Demo visitor goals](#demo-visitor-goals)
* [Design](#design)
    * [Sitemap](#sitemap)
    * [Layout](#layout)
    * [Colours](#colours)
    * [Typography](#typography)
    * [Logo, mascot and icons](#logo-mascot-and-icons)
    * [Shapes and effects](#shapes-and-effects)
    * [Wireframes](#wireframes)
    * [Accessibility](#accessibility)
* [Features](#features)
    * [The navigation bar](#the-navigation-bar)
    * [Landing page and Try the demo](#landing-page-and-try-the-demo)
    * [Register and log in](#register-and-log-in)
    * [Dashboard: Today's mission](#dashboard-todays-mission)
    * [Study session](#study-session)
    * [Your cards](#your-cards)
    * [The Constellation](#the-constellation)
    * [How it works](#how-it-works)
    * [Privacy](#privacy)
    * [Admin dashboard](#admin-dashboard)
    * [English and Swedish, dark and light](#english-and-swedish-dark-and-light)
    * [The footer](#the-footer)
* [How Orbit schedules your cards](#how-orbit-schedules-your-cards)
* [Architecture](#architecture)
* [Future features](#future-features)
* [Technologies used](#technologies-used)
    * [Languages](#languages)
    * [Frameworks & Libraries](#frameworks--libraries)
    * [Tools](#tools)
* [Testing](#testing)
* [Deployment](#deployment)
    * [Local development](#local-development)
* [Credits](#credits)
    * [Content](#content)
    * [Media](#media)
    * [Code](#code)
* [License](#license)


## User Experience (UX)

Most of what we learn is forgotten within days. The popular study habits (re-reading,
highlighting, cramming) do little to stop that. Two things do work: **testing yourself** and
**spacing the tests out over time**. But spacing needs bookkeeping (which card, which day) that
nobody wants to do by hand, and existing tools like Anki can feel complex.

Orbit does the bookkeeping. You write a question and its answer (a *Learn-atunity*). Each card
travels outwards through six orbits, from the Launch Pad (1 day) to Jupiter (3 months), every
time you remember it. Forget it, and gravity pulls it back one orbit. Answer it correctly at
Jupiter and it becomes a star in your **Constellation**. Every day you get a **mission** sized to
how much you add, so the workload never piles up, and you never see a stressful backlog counter.

The space theme is a little playful but never childish, so it works for children and adults.
Ping, a small satellite, keeps you company.

### Target audience

- **Learners**, from school children to adults: anyone who wants to remember words, facts or
  definitions without planning when to review them.
- **Recruiters and visitors** who want to see what the app does in two minutes, without signing up.
- **Admins**, who manage the user accounts.

### User stories

#### Site owner goals
- Help people remember what they learn, using methods that research shows work.
- Keep the daily workload realistic, so users keep coming back instead of giving up.
- Let anyone try the app instantly, without being able to misuse a shared account.
- Keep users' data private: only an email address and their own cards are stored.
- Run the whole app for free.

#### Learner goals
- I want to create a card in one form, as typed answer or multiple choice.
- I want the app to tell me how many cards to do today, and to keep that number manageable.
- I want to study in short rounds and see straight away if I was right, and what the right answer is.
- I want to do more on days when I have time, without ruining tomorrow.
- I want to see my progress: how far each card has travelled and how many I have mastered.
- I want to find, edit and delete my cards.
- I want to understand why the app works the way it does.
- I want to use the app in English or Swedish, in dark or light mode, on my phone or computer,
  and with the keyboard only.

#### Admin goals
- I want to see who is registered and search for a user.
- I want to lock an abusive account, delete an account, and appoint other admins.
- I want to help a user who has forgotten their password, without ever knowing their password.

#### Demo visitor goals
- I want to try a realistic, already-filled account with one click and no sign-up.
- I want to come back to the same demo if I close the tab.


## Design

### Sitemap

TODO: confirm the pages when the app is built.

```mermaid
flowchart LR
    Landing["Landing page"] --> HowItWorks["How it works"]
    Landing --> Login["Log in / Register"]
    Landing --> Demo["Try the demo"]
    Login --> Dashboard
    Demo --> Dashboard
    Dashboard --> Study["Study session"]
    Dashboard --> Cards["Your cards"]
    Dashboard --> Constellation
    Cards --> CardForm["New / edit card"]
    Constellation --> Study
    Dashboard -.->|admins only| Admin["Admin dashboard"]
```

### Layout

Phone first. One column on phones, with breakpoints at **768 px** and **1200 px** (Bootstrap
`md` and `xl`). The most important thing on every page fits on a 375 px wide phone without
scrolling, for example Today's mission on the dashboard.
TODO: describe the final layout per page.

### Colours

A space theme without being dark and heavy. Light mode uses soft blue-grey instead of white;
dark mode uses deep navy instead of black. Blue is the main action colour, purple marks
"extra" things such as bonus rounds, and **gold is saved for stars**, the reward for a mastered
card. Every text colour meets **WCAG AA** (4.5:1) in both modes. In light mode gold is only ever
an icon or a fill, never text, because gold text on blue-grey has too little contrast.

![Colour scheme with every colour and its hex code, in dark and light mode](readme-assets/colour-scheme.png)
<!-- TODO: export the colour scheme -->

| Role | Light | Dark |
|------|-------|------|
| Background | `#D8E1F0` | `#1A2140` |
| Surface (cards, navbar, inputs) | `#E2E9F5` | `#252F55` |
| Text | `#1B2340` | `#E9EDF8` |
| Muted text | `#465170` | `#AEB8D6` |
| Primary (links, buttons, focus) | `#2A52C2` | `#86A9FF` |
| Accent (bonus rounds) | `#6243CC` | `#B6A4FF` |
| Star (icons and fills) | `#E0A93A` | `#F5C95C` |
| Correct | `#18703F` | `#62D39D` |
| Wrong | `#B02E2E` | `#FF8F8F` |

The full list of tokens and contrast ratios is in [`docs/PROJECT_CONTEXT.md` §8](docs/PROJECT_CONTEXT.md#8-design).

### Typography

Both fonts are free (SIL Open Font License) and self-hosted, so no requests go to Google.

- **Lexend** is used for headings, numbers and the logo. It was designed to make reading easier,
  and it is rounded and friendly without being childish (`system-ui` as backup font).
- **Atkinson Hyperlegible** is used for body text, cards and inputs. It was made by the Braille
  Institute to keep similar characters apart (l / I / 1, O / 0), which matters when people read
  and type short answers (`system-ui` as backup font).

### Logo, mascot and icons

**Ping** is a small satellite drawn as an original SVG for this project. It is tilted and
asymmetric, with a dark visor face and LED eyes that change with its mood: happy, encouraging
and celebrating. Ping keeps the same colours in light and dark mode. He is the logo and the favicon,
says the feedback after each answer in a speech bubble, cheers on the round-complete screen and
floats among twinkling sparkles when the daily mission is complete.

![Ping the satellite in its three moods: happy, encouraging and celebrating](readme-assets/wireframes/component-ping.png)

The button icons (pencil, trash can) come from [Bootstrap Icons](https://icons.getbootstrap.com/), copied
into the code as SVG shapes, so they take the text colour and need no icon font. The other small icons
(theme toggle, star) are hand-drawn SVGs.

### Shapes and effects

To not look like default Bootstrap, Orbit has its own shape language:

- Cards and panels with one tucked corner (echoing Ping's tilt) and a solid shadow underneath.
- Pill-shaped buttons with a pressed-down edge.
- A floating, rounded navigation bar where the current page is a dark pill.
- Small purple labels with an orbit dot above the headings.
- Signature elements: a progress ring around Ping for today's mission, an orbit path on the
  study screen showing where the card is going, and six orbit dots for each card in lists.

Celebrations are small and short: Ping hops after a correct answer, a new star gets a gold
speech bubble and a burst of stars, the round-complete heading pops in, "A perfect round!" has its
star spin into place, and the Mission complete page opens with a ring of stars around Ping. For
visitors who prefer reduced motion they are turned off: everything simply appears.

![The celebration when the daily mission is complete](readme-assets/screenshots/mission-complete.gif)
<!-- TODO: record GIF -->

### Wireframes

The wireframes were made before coding, in the final colours and fonts. The final design may differ.

TODO: describe how the wireframes changed into the final design.

<details><summary>Landing page – desktop</summary> <p align="left"><img src="readme-assets/wireframes/landing-page.png" alt="Landing page wireframe with Ping inside faint orbit lines, the tagline and buttons to register, log in and try the demo" width="700"/></p> </details>

<details><summary>Log in – desktop</summary> <p align="left"><img src="readme-assets/wireframes/log-in.png" alt="Log in wireframe with email and password fields and a link to register" width="700"/></p> </details>

<details><summary>Dashboard – desktop</summary> <p align="left"><img src="readme-assets/wireframes/dashboard.png" alt="Dashboard wireframe with today's mission in a progress ring around Ping, a start button, the 7-day forecast and the weekly summary" width="700"/></p> </details>

<details><summary>Study session, typed answer – desktop</summary> <p align="left"><img src="readme-assets/wireframes/study-typed-answer.png" alt="Study wireframe with the question, a large answer field, the orbit path and a segmented progress bar" width="700"/></p> </details>

<details><summary>Mission complete – desktop</summary> <p align="left"><img src="readme-assets/wireframes/mission-complete.png" alt="Mission complete wireframe with a celebrating Ping, a gold mastered badge and buttons for a bonus round or stopping for today" width="700"/></p> </details>

<details><summary>Your cards – desktop</summary> <p align="left"><img src="readme-assets/wireframes/your-cards.png" alt="Card list wireframe with search, each card's orbit shown as six dots, and edit and delete buttons" width="700"/></p> </details>

<details><summary>New card – desktop</summary> <p align="left"><img src="readme-assets/wireframes/new-card.png" alt="Card form wireframe with a choice between typed answer and multiple choice, the question, the answer and wrong options" width="700"/></p> </details>

<details><summary>Constellation – desktop</summary> <p align="left"><img src="readme-assets/wireframes/constellation.png" alt="Constellation wireframe with mastered cards as stars, a practice button and re-activate buttons" width="700"/></p> </details>

<details><summary>How it works – desktop</summary> <p align="left"><img src="readme-assets/wireframes/how-it-works.png" alt="Info page wireframe with an On this page sidebar and sections about the science and how cards travel" width="700"/></p> </details>

<details><summary>Admin dashboard – desktop</summary> <p align="left"><img src="readme-assets/wireframes/admin-users.png" alt="Admin wireframe with a searchable user list showing email, role, locked status and number of cards, with actions per user" width="700"/></p> </details>

<details><summary>Demo dashboard, dark mode – phone</summary> <p align="left"><img src="readme-assets/wireframes/phone-demo-dashboard(dark).png" alt="Phone dashboard wireframe in dark mode with the demo banner at the top and today's mission" width="350"/></p> </details>

<details><summary>Wrong multiple-choice answer – phone</summary> <p align="left"><img src="readme-assets/wireframes/phone-wrong-answer-(multiple-choice).png" alt="Phone study wireframe where the chosen option is marked wrong with an icon and text, and the correct option is shown" width="350"/></p> </details>

<details><summary>Navigation bar – component</summary> <p align="left"><img src="readme-assets/wireframes/component-navigation.png" alt="Navigation bar wireframes for visitors, users and admins, with the current page as a dark pill" width="700"/></p> </details>

### Accessibility

Planned (checklist in [`docs/PROJECT_CONTEXT.md` §14](docs/PROJECT_CONTEXT.md#14-accessibility-checklist)):
`lang` follows the chosen language; landmarks and one `<h1>` per page; labels on every input and
icon-only button; visible focus everywhere; the whole study flow works with the keyboard only
(Enter submits); correct and wrong are shown with colour **and** an icon **and** text; study
feedback is read out by screen readers (`aria-live`); tap targets of at least 44 px; reduced
motion respected; contrast at WCAG AA in both themes.

TODO: rewrite as what was done after the accessibility pass (step 37).

<details><summary>Screenshot of the responsive behaviour from phone to tablet to computer</summary> <p align="left"><img src="readme-assets/screenshots/responsive-behaviour.png" alt="The dashboard on a phone, a tablet and a computer" width="700"/></p> </details>
<!-- TODO: take screenshot -->


## Features

<!-- Each section: what the user can do, how it works in a few sentences, a screenshot.
     Update each one when the feature is built. -->

### The navigation bar

A floating rounded bar with the logo, the main pages, the language and theme toggles, a round
account button (change email or password, delete the account) and Log out. The current page is
marked with a dark pill. Visitors, users and admins see different links. On phones and tablets
(below 992 px) the bar shows only the logo and a Menu button; everything else folds out below it. A "Skip to main content"
link appears for keyboard users.

![Navigation bar with the logo, links to the main pages and the current page marked](readme-assets/screenshots/navbar.png)
<!-- TODO: take screenshot -->

### Landing page and Try the demo

Explains Orbit in a few lines and offers **Register**, **Log in** and **Try the demo**. The demo
creates a personal account with about 30 cards and a realistic history (some due today, some in
every orbit, a few stars), so the dashboard looks alive straight away. Demo users can study but
can't create, edit or delete cards. Closing the browser keeps the demo for 24 hours; logging
out deletes it.

![The landing page with Ping and the Try the demo button](readme-assets/screenshots/landing-page.png)
<!-- TODO: take screenshot -->

### Register and log in

Register with an email and a password, no email confirmation needed. After five wrong passwords
the account is locked for five minutes.

![The register page](readme-assets/screenshots/register.png)
<!-- TODO: take screenshot -->

### Dashboard: Today's mission

Shows how many cards to do today, how far you have come, and a **Start** button. Below: a 7-day
forecast, what you did this week, and a hint from Ping when it's a good day to add cards. No
backlog numbers, no streaks.

![The dashboard with today's mission, the forecast and the weekly summary](readme-assets/screenshots/dashboard.png)
<!-- TODO: take screenshot -->

### Study session

Cards come in **rounds of 5** (up to 7, so there is never a tiny last round). Type the answer
and press Enter, or tap one of the multiple-choice options. You see straight away whether you
were right, the correct answer, and where the card went: *"Correct! Out to Mars. See you in 1
month."* or *"Not quite. The answer is Saturn. Gravity pulled it back one orbit…"*, said by Ping in a
speech bubble. During a round
the screen shows only the card and its orbit path: no counter of how much is left. The cards load without
reloading the page (our own JSON API), but the **server** checks every answer and decides where
the card goes next; the answer is never sent to the browser before you answer.

Each round ends with "Round 2 complete!" and how far the mission has come ("Today's mission · 10 of
15" with a progress bar): no score, because the
hardest cards come first on purpose ("A perfect round!" when every card was right). When the
mission is done, the **Mission complete** page shows what you did today, the cards that became
stars, and three choices: a **bonus round** (leftover cards first, then new ones; "Add new cards"
when there is nothing left), **practise your stars**, or done for today.

![A study round with a question, the answer field and the orbit path](readme-assets/screenshots/study.png)
<!-- TODO: take screenshot -->

### Your cards

All your cards with search and paging. Each card shows its orbit as six dots. Create, edit and
delete cards; editing keeps the card's progress. A new card waits in the waiting room until
there is room for it in a mission.

![The card list with search and orbit dots](readme-assets/screenshots/cards.png)
<!-- TODO: take screenshot -->

### The Constellation

Your mastered cards, as stars. Practise them freely (it changes nothing), or **re-activate** a
card to send it back into orbit.

![The Constellation with mastered cards](readme-assets/screenshots/constellation.png)
<!-- TODO: take screenshot -->

### How it works

A public info page about the science, how cards travel, how the daily mission is calculated, and
tips with numbers ("adding 3 cards a day gives a mission of about 30"). A sidebar shows where you
are on the page.

![The How it works page with the On this page sidebar](readme-assets/screenshots/how-it-works.png)
<!-- TODO: take screenshot -->

### Privacy

A plain-language page about what Orbit stores (email, password hash, your cards and answers)
and why, who can see it, how to delete your account, and every cookie with how long it lasts.
There are no tracking or advertising cookies and no analytics, so there is no cookie banner.
On phones the cookie list turns into one small card per cookie.

![The privacy page with the cookie list](readme-assets/screenshots/privacy.png)
<!-- TODO: take screenshot -->

### Admin dashboard

Admins can search users, see each user's role, lock status and number of cards (never their
content), lock and unlock, delete, give or remove the Admin role (never their own), and create a
one-time **password reset link** for a user who has forgotten their password.

![The admin dashboard with the user list](readme-assets/screenshots/admin.png)
<!-- TODO: take screenshot -->

### English and Swedish, dark and light

The whole app is available in English and Swedish (flag toggle, remembered in a cookie; the
first visit follows your browser's language) and in dark and light mode (follows your system
setting until you choose). The six orbit names (Launch Pad … Jupiter) stay in English in both
languages, like names of places in space.

![The dashboard in Swedish and dark mode](readme-assets/screenshots/swedish-dark.png)
<!-- TODO: take screenshot -->

### The footer

On every page: © 2026 Orbit and links to How it works, Privacy and the source code on GitHub.

![The footer](readme-assets/screenshots/footer.png)
<!-- TODO: take screenshot -->


## How Orbit schedules your cards

The scheduler is a **modified Leitner system**, based on Ebbinghaus's forgetting curve, the
testing effect and the spacing effect. The research and the decisions behind it are in
[`docs/science-research.md`](docs/science-research.md).

| Orbit | Name | Wait in this orbit before the next review |
|:-----:|------|------------------------------------|
| 1 | Launch Pad | 1 day |
| 2 | Low Orbit | 3 days |
| 3 | High Orbit | 1 week |
| 4 | The Moon | 2 weeks |
| 5 | Mars | 1 month |
| 6 | Jupiter | 3 months |

- **Correct:** the card moves out one orbit. Correct at Jupiter: it becomes a star.
- **Wrong:** the card falls back **one** orbit (not to the start) and comes back tomorrow. A
  correct retry keeps it in that orbit.
- **Fuzz:** intervals of a week or more get ±10%, so cards added on the same day spread out.
- **Configurable:** every number above (and the daily-goal limits and round size) lives in the
  `Scheduler` section of `appsettings.json`, and the app refuses to start if a value is missing
  or invalid.
- **Today's mission** is about 10 × the number of cards you add per day (averaged over the last
  14 days), rounded to the nearest 5, and always between 10 and 50. New cards only join a mission
  when there is room, so reviews never pile up out of control.
- **No reviewing early:** cards still in orbit wait for their date, because a review that comes
  too early makes the next one too easy and teaches less.

The card's whole journey is drawn in [`docs/diagrams/card-lifecycle.md`](docs/diagrams/card-lifecycle.md).


## Architecture

One ASP.NET Core MVC project in simple layers, **Controllers → Services → DbContext**, plus an
xUnit test project. The scheduling rules are pure C# (no database, no clock, no hidden
randomness), so they are easy to unit-test.

```
Orbit/
  Controllers/          MVC pages (thin)
  Controllers/Api/      JSON endpoints used by the study page
  Services/             database, Identity and orchestration
  Services/Scheduling/  the pure scheduling rules
  Data/                 DbContext, migrations, seed data
  Models/  ViewModels/  Options/  TagHelpers/  Views/  Resources/ (en, sv)  wwwroot/
Orbit.Tests/            xUnit, mirrors the Orbit folders
```

Diagrams (Mermaid, rendered by GitHub) in [`docs/diagrams/`](docs/diagrams/README.md):
[ERD](docs/diagrams/erd.md) · [architecture](docs/diagrams/architecture.md) ·
[answer flow](docs/diagrams/answer-flow.md) · [card lifecycle](docs/diagrams/card-lifecycle.md).

**Roles:** `User` (own cards), `Admin` (own cards + user management) and `Trial` (demo accounts:
study only). All rules are checked on the server.


## Future features

- **Smart answer check without AI:** accept small typos depending on the length of the answer,
  with "Almost! Watch the spelling" feedback, and an "exact spelling" option per card.
- **"Forgot password?" by email**, sent through a free email provider from my own domain.
- **AI answer checking**, so "Ofc the SUUUUN!" counts as "the sun".
- **Matching game** as a new card type.
- **Teacher role and lesson plans** that drop cards into students' accounts on chosen days.
- Tutorial cards for new users, ready-made card categories, and a per-user time zone.

TODO: update at the end (move built features out of this list).


## Technologies used

### Languages
- C# 15
- HTML (Razor views)
- CSS
- JavaScript
- SQL (SQL Server, through Entity Framework Core)

### Frameworks & Libraries
- .NET 11 and ASP.NET Core MVC 11
- Entity Framework Core 11: database access and migrations
- ASP.NET Core Identity: accounts, roles, lockout and password reset
- ASP.NET Core localization: `.resx` texts and localized views (long pages) in English and Swedish
- Bootstrap 5.3: grid and components, restyled with our own design tokens
- xUnit with `Microsoft.Extensions.TimeProvider.Testing`: unit tests with a fake clock

### Tools
- Git and GitHub
- Visual Studio
- SQL Server LocalDB (development)
- Azure App Service and Azure SQL Database (free tier, production)
- Cloudflare (DNS and the redirect from my domain)
- Mermaid (diagrams)
- Claude (planning, research, design and wireframes)
- Claude Code (implementation)
- [Am I Responsive](https://ui.dev/amiresponsive) (the responsive screenshot)
- [RealFaviconGenerator](https://realfavicongenerator.net/) (the `favicon.ico` made from Ping's SVG favicon)


## Testing

Testing made in separate file [TESTING.md](TESTING.md)


## Deployment

The app runs on **Azure App Service** (Free F1 plan, Windows, .NET 11) with an **Azure SQL
Database** (free offer, set to pause instead of charging when the monthly free amount runs out).
Everything is on free tiers, with no paid logging. The full click-by-click guide is in
[`docs/DEPLOYMENT.md`](docs/DEPLOYMENT.md). In short:

- Create a resource group, an App Service plan (F1) and a web app with the .NET 11 runtime
- Create the Azure SQL Database with the free offer
- In the web app's **Environment variables**, add the connection string `DefaultConnection` and
  the app settings `Seed__AdminEmail` and `Seed__AdminPassword` (names only, never the values in git).
  The app creates the admin on its next start; then remove both settings again
- Publish from Visual Studio and run the EF Core migrations against the Azure database
- My domain at Cloudflare redirects `orbit.niclashugdahl.dev` to the Azure address

The first visit after a quiet period can take 30–60 seconds while the app and database wake up.

Link to live website: [Orbit](https://orbit-h5g8baetb2dta8gq.swedencentral-01.azurewebsites.net/)
<!-- TODO: switch to orbit.niclashugdahl.dev if the Cloudflare redirect is set up -->

### Local development

#### Forking the project for local development

- Log in (or sign up) to GitHub.
- Go to the repository for this project, [link to repository](https://github.com/NiclO1337/csharp-final-project)
- Click the Fork button in the top right corner.

#### Cloning the project for local development

- Log in (or sign up) to GitHub.
- Go to the repository for this project, [link to repository](https://github.com/NiclO1337/csharp-final-project)
- Click on the code button, select whether you would like to clone with HTTPS, SSH, or GitHub CLI, and copy the link shown.
- Open the terminal in your code editor and change the current working directory to the location you want to use for the cloned directory.
- Type `git clone` into the terminal and then paste the link you copied in step 3.
- Press enter.

#### Running the project

Requires the **.NET 11 SDK** and **SQL Server LocalDB** (included with Visual Studio's
"ASP.NET and web development" workload). Open `Orbit.slnx` in Visual Studio and press F5, or
use the terminal:

```bash
cd Orbit
# Optional: an admin account (roles User + Admin) is created at startup if both are set (user secrets, never in git)
dotnet user-secrets set "Seed:AdminEmail" "admin@example.com"
dotnet user-secrets set "Seed:AdminPassword" "<a password of your own>"

dotnet tool restore                      # once: dotnet-ef 11.0.0 from Orbit/dotnet-tools.json
dotnet ef database update                # creates the local database
dotnet run                               # start the app
cd ..
dotnet test                              # run the tests
```
<!-- TODO: verify these steps on a fresh clone (step 40) -->


## Credits

### Content
- All text written for this project. The info page builds on the research summarised in
  [`docs/science-research.md`](docs/science-research.md), with its sources listed there.
- The demo cards (space facts and tips about Orbit) were written for this project.

### Media

#### Icons and fonts
- Logo, favicon and the Ping mascot: original SVGs made for this project (the `favicon.ico` converted from the SVG
  with [RealFaviconGenerator](https://realfavicongenerator.net/))
- Fonts: [Lexend](https://www.lexend.com/) and
  [Atkinson Hyperlegible](https://www.brailleinstitute.org/freefont/), both under the SIL Open Font License.
  The `.woff2` files come from [Fontsource](https://fontsource.org/) 5.3.0; the licence texts are in `Orbit/wwwroot/fonts/`
- Button icons "pencil" and "trash3": [Bootstrap Icons](https://icons.getbootstrap.com/) v1.13.2, MIT licence
  (the licence text is at the top of `Orbit/ViewModels/BootstrapIcons.cs`)

### Code
- [ASP.NET Core documentation](https://learn.microsoft.com/aspnet/core/) for Identity,
  localization, antiforgery and rate limiting
- [Entity Framework Core documentation](https://learn.microsoft.com/ef/core/) for the data model and migrations
- Took inspiration from Kera Cudmore's very comprehensive README guide: [Readme examples.](https://github.com/kera-cudmore/readme-examples)


## License

[MIT](LICENSE) © 2026 Niclas Hugdahl
