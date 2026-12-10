# Card lifecycle (state diagram)

How one Learn-atunity moves through Orbit. Matches the rules R2–R16 in
`docs/PROJECT_CONTEXT.md` §5. Orbits are `Box` 0–5 (Launch Pad → Jupiter).

```mermaid
stateDiagram-v2
    direction LR
    [*] --> WaitingRoom : card created
    WaitingRoom --> Due : introduced by the daily plan, or when answered in a bonus round (orbit 0, due today) R11 R15
    Scheduled --> Due : NextReviewDate reached
    Due --> Scheduled : correct, up one orbit R2
    Due --> Mastered : correct in orbit 5 R3
    Due --> Relearning : wrong, down one orbit, due tomorrow R4
    Relearning --> Scheduled : correct, stays in its orbit R5
    Relearning --> Relearning : wrong, down one more orbit R6
    Mastered --> Relearning : re-activate, orbit 2, due tomorrow R7
    Mastered --> Mastered : free practice, no change R16

    WaitingRoom : Waiting room
    WaitingRoom : NextReviewDate = null
    Scheduled : In orbit
    Scheduled : waiting for its date (interval + fuzz)
    Due : Due
    Due : NextReviewDate ≤ today, leftovers roll over R14
    Relearning : Relearning
    Relearning : IsRelearning = true, due tomorrow
    Mastered : Mastered (star)
    Mastered : IsArchived = true, NextReviewDate = null, in the Constellation
```

- A card can be **deleted** from any state (R22); that removes it and its history.
- Orbit never goes below 0. Intervals after a correct answer: 1, 3, 7, 14, 30, 90 days
  (R1); fuzz ±10% only for 7 days or more (R8).
- Only cards in the Constellation can be practised freely. Cards in orbit wait for their
  date, because reviewing early makes the next review too easy (R16).
