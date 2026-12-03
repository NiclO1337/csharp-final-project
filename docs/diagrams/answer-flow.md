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
    Note over JS: empty answer → button disabled, nothing sent (R20)
    JS->>API: POST /api/study/answer {cardId, mode, answer} + antiforgery token
    API->>API: [Authorize], validate model (400 if invalid)
    API->>S: SubmitAnswerAsync(userId from login, cardId, mode, answer)
    S->>DB: load card WHERE Id = cardId AND UserId = userId
    alt not found / not own card / not due in this mode
        S-->>API: NotFound
        API-->>JS: 404
    else
        S->>P: AnswerChecker.Check(answer, card)
        P-->>S: correct / wrong
        S->>P: LeitnerScheduler.Apply(state, correct, today, fuzzFactor)
        P-->>S: new orbit, relearning, next date, archived?
        Note over S,P: Practice mode skips Apply (R16)
        S->>DB: update card + add ReviewLog (AppDate snapshot, Source)
        S->>DB: SaveChangesAsync
        S-->>API: AnswerResult + progress
        API-->>JS: 200 {correct, correctAnswer, orbit, nextReviewDate, mastered, progress}
        JS-->>U: feedback, Ping mood, progress ring
    end
```

- `today` comes from `IClock.Today` and `fuzzFactor` from
  `IntervalFuzzer.FactorFrom(IRandomSource.NextDouble())`, both passed
  **into** the pure scheduler, so tests can fix them.
- Another user's card and a card that doesn't exist both return **404**, so the API
  never reveals which card ids exist.
