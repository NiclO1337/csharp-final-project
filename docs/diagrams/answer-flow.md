# Answer flow (sequence diagram)

One request traced through every layer: the user answers a card in a study round.
Covers R20 (answer check, empty answers), R21 (the server decides), R16 (practice changes
nothing) and the ownership check from §9.

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant JS as study.js
    participant API as StudyApiController
    participant S as StudyService
    participant P as Scheduling (pure)
    participant DB as ApplicationDbContext

    U->>JS: types answer, presses Enter
    Note over JS: empty answer → button disabled, nothing sent (R20)<br/>button also disabled while sending
    JS->>API: POST /api/study/answer {cardId, mode, answer}<br/>+ RequestVerificationToken header
    API->>API: [Authorize] (401), [ValidateAntiForgeryToken] (400),<br/>validate mode + answer (400)
    API->>S: Submit{Today|Extra|Practice}AnswerAsync(userId from login, cardId, answer)
    S->>DB: load card WHERE Id = cardId AND UserId = userId<br/>AND answerable in this mode
    alt not found / not own card / not answerable in this mode
        S-->>API: CardNotFound
        API-->>JS: 404
    else mission state doesn't fit the mode
        S-->>API: MissionComplete / MissionNotComplete
        API-->>JS: 409
    else
        S->>P: AnswerChecker (R20)
        P-->>S: correct / wrong
        alt Today or Extra
            S->>P: LeitnerScheduler.ApplyAnswer(schedule, correct, today, fuzzFactor)
            P-->>S: new orbit, relearning, next date, archived?
            S->>DB: update card (+ introduce a waiting card in Extra) + add ReviewLog
        else Practice (R16)
            S->>DB: add ReviewLog only, the card doesn't change
        end
        S->>DB: SaveChangesAsync (one save)
        alt another request answered the card first (LastReviewedAt changed)
            DB-->>S: DbUpdateConcurrencyException
            S-->>API: AlreadyAnswered
            API-->>JS: 409
        else
            S-->>API: Answered / Practiced (+ progress)
            API-->>JS: 200 {correct, correctAnswer, orbit, nextReviewDate, newlyMastered, progress}
            JS-->>U: feedback, Ping mood, progress ring
        end
    end
```

- `today` comes from `IClock.Today` and `fuzzFactor` from
  `IntervalFuzzer.FactorFrom(IRandomSource.NextDouble())`, both passed
  **into** the pure scheduler, so tests can fix them.
- Another user's card and a card that doesn't exist both return **404**, so the API
  never reveals which card ids exist.
- `AnswerOutcome` is a C# 15 `closed` record: the API's `switch` over it has no default arm, and
  the compiler warns if a new case isn't mapped to a status code.
- A 409 tells `study.js` to load the next round (§16 #66, #67).
