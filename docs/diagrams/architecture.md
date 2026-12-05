# Architecture

Matches `docs/PROJECT_CONTEXT.md` §7 (structure) and §13 (deployment). One ASP.NET Core
MVC project in simple layers: **Controllers → Services → DbContext**, with the pure
scheduling rules in their own folder. No Clean Architecture and no Repository pattern.

```mermaid
flowchart TB
    subgraph Browser["Browser"]
        Razor["Razor views<br/>(HTML + Bootstrap 5.3 + site.css)"]
        JS["study.js · theme.js<br/>(fetch + antiforgery header)"]
    end

    subgraph Azure["Azure App Service F1 (Windows) · .NET 11"]
        direction TB
        MW["Middleware<br/>HTTPS · localization (en/sv cookie) · auth cookie<br/>rate limiter (demo) · antiforgery"]
        subgraph Web["Controllers (thin: authorize, validate, call one service)"]
            MVC["MVC controllers<br/>Home · HowItWorks · Dashboard · Study · Cards<br/>Constellation · Admin · Demo · Culture"]
            API["Api/StudyApiController<br/>GET /api/study/round · POST /api/study/answer"]
            IdUI["Areas/Identity<br/>Login · Register · Logout · Reset · Manage"]
        end
        subgraph Svc["Services (database, Identity, orchestration)"]
            S1["CardService · StudyService · DashboardService<br/>ConstellationService · AdminUserService · DemoAccountService"]
            Clock["IClock / AppClock (TimeProvider)<br/>IRandomSource"]
        end
        subgraph Pure["Services/Scheduling (pure, unit-tested)"]
            P1["LeitnerScheduler · IntervalFuzzer · DailyGoalCalculator<br/>DailyPlanner · ReviewQueue · AnswerChecker · AppDay"]
        end
        Data["Data: ApplicationDbContext (EF Core 11)<br/>IdentitySeeder · demo-cards.en/sv.json"]
    end

    DB[("Azure SQL Database<br/>free offer, auto-pause<br/>(LocalDB in development)")]
    CF["Cloudflare<br/>orbit.niclashugdahl.dev → 302"]

    CF -. redirect .-> Azure
    Razor -- "GET/POST forms" --> MW
    JS -- "JSON" --> MW
    MW --> MVC & API & IdUI
    MVC --> S1
    MVC -. "rule numbers for the info page" .-> Pure
    API --> S1
    IdUI --> Data
    S1 --> Pure
    S1 --> Clock
    S1 --> Data
    Data -- "EnableRetryOnFailure" --> DB
```

## The rules behind the arrows

| Layer | Does | Never does |
|-------|------|------------|
| Views + `wwwroot/js` | Show data, collect input, render feedback | Decide orbits, dates, correctness or goals (R21) |
| Controllers | Authorize, validate the input model, call **one** service, return a view or JSON | Talk to `DbContext` directly, hold business rules |
| Services | Load and save with EF Core, always filtered by the logged-in `UserId`; call the pure rules; use `IClock` for "now" and "today" | Accept a `UserId` from the request |
| `Services/Scheduling` | Pure calculations (R1–R20, R24): input in, result out | Touch the database, the clock, I/O or hidden randomness |
| Data | `ApplicationDbContext`, migrations (also the three roles), seeding the first admin and demo cards | Contain business rules |

Arrows only point **downwards**: a lower layer never calls a higher one. This is what
makes the scheduling rules easy to unit-test (they need no database and no clock).

## Hosting (all free tier)

- **Azure App Service F1** (Windows): 60 CPU minutes/day, no custom domain binding, so
  `orbit.niclashugdahl.dev` is a Cloudflare 302 redirect to `*.azurewebsites.net`.
- **Azure SQL Database free offer** with "Auto-pause the database until next month".
  Nothing runs on a timer (demo cleanup is lazy), so the database can sleep.
  `EnableRetryOnFailure` covers the wake-up delay.
- **Logs:** App Service Log stream only. No Application Insights, no Log Analytics.
- Secrets: user secrets in development, App Service settings in production.

See [answer-flow.md](answer-flow.md) for one request traced through all layers.
