# ERD: data model

Matches `docs/PROJECT_CONTEXT.md` §6. Identity tables are shown only with the columns we
use; the rest are ASP.NET Core Identity defaults. `ExactSpelling` arrives with S0.

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : "has roles"
    AspNetRoles ||--o{ AspNetUserRoles : "given to"
    AspNetUsers ||--o{ Cards : "owns"
    AspNetUsers ||--o{ DailyPlans : "one per app day"
    AspNetUsers ||--o| DemoAccounts : "marked as demo by"
    Cards ||--o{ CardOptions : "wrong options (MC)"
    Cards ||--o{ ReviewLogs : "answer history"

    AspNetUsers {
        string Id PK
        string Email "unique"
        string UserName
        string PasswordHash
        datetimeoffset LockoutEnd "nullable"
        int AccessFailedCount
        string SecurityStamp
    }
    AspNetRoles {
        string Id PK
        string Name "User, Admin, Trial"
    }
    AspNetUserRoles {
        string UserId PK, FK
        string RoleId PK, FK
    }
    Cards {
        int Id PK
        string UserId FK "required, cascade"
        int Type "CardType: 0 TypedAnswer, 1 MultipleChoice"
        string Question "nvarchar(300), required"
        string Answer "nvarchar(150), required"
        int Box "orbit 0-5"
        bool IsRelearning
        date NextReviewDate "DateOnly, null = waiting room"
        datetime2 CreatedAt "UTC"
        datetime2 IntroducedAt "UTC, nullable"
        datetime2 LastReviewedAt "UTC, nullable"
        bool IsArchived "true = star in the Constellation"
        datetime2 ArchivedAt "UTC, nullable"
        bool ExactSpelling "S0, default false"
    }
    CardOptions {
        int Id PK
        int CardId FK "cascade"
        string Text "nvarchar(150), required"
        int SortOrder
    }
    ReviewLogs {
        int Id PK
        int CardId FK "cascade"
        datetime2 AnsweredAt "UTC"
        date AppDate "snapshot of the app day"
        bool WasCorrect
        int BoxBefore
        int BoxAfter
        int Source "ReviewSource: 0 Today, 1 Extra, 2 Practice"
    }
    DailyPlans {
        int Id PK
        string UserId FK "cascade"
        date AppDate "unique with UserId"
        int Goal "10-50, multiple of 5"
        int NewCardsIntroduced
        int ExtraNewIntroduced "bonus-round limit R15"
    }
    DemoAccounts {
        string UserId PK, FK "cascade"
        datetime2 CreatedAt "UTC, for 24 h cleanup"
    }
```

## Notes

- **Indexes:** `Cards (UserId, IsArchived, NextReviewDate)` for "what is due today";
  `ReviewLogs (CardId)` and `(AppDate)`; unique `DailyPlans (UserId, AppDate)`;
  `DemoAccounts (CreatedAt)` for the cleanup.
- **Cascade delete** everywhere: deleting a user removes their cards, options, history,
  daily plans and demo marker; deleting a card removes its options and history (R22).
- **`ReviewLogs` has no `UserId`.** The owner is found through `Cards`. A second path from
  `AspNetUsers` would give SQL Server's "multiple cascade paths" error.
- **Derived values are never stored:** add rate, remaining today, forecast, weekly summary
  and orbit names are calculated. `DailyPlans.Goal` is a snapshot so the goal can't change
  during the day.
- **Dates:** instants are UTC `datetime2`; app days are `date` (`DateOnly`) in
  Europe/Stockholm, starting at 04:00.
