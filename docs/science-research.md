# Science Behind the Core Logic — Research Notes

Researched 2026-11-30. Source material for the scheduling algorithm and the "Science" info page. User-facing text for the info page is in `docs/info-page-content.md`. The binding rules are R1–R22 in `docs/PROJECT_CONTEXT.md` §5; this file explains *why*.

## 1. The research findings

| # | Finding | Key source | What it means for us |
|---|---------|-----------|----------------------|
| 1 | **Forgetting curve.** Memory drops steeply at first, then levels off. Ebbinghaus (1880/1885), successfully replicated in 2015 with relearning after 20 min, 1 h, 9 h, 1 day, 2 days and 31 days. Measured with the "method of savings": relearning something you once knew is faster than learning it the first time. | Murre & Dros (2015), *PLOS ONE* 10(7): e0120644 | Shows why the first review should come soon (about 1 day). "Savings" justifies re-activated cards *not* starting over from box 0. Good chart for the info page. |
| 2 | **Testing effect / retrieval practice.** Taking a test improves long-term retention more than restudying the same material. | Roediger & Karpicke (2006), *Psychological Science* 17(3) | This is the reason the app uses flashcards and quizzes rather than re-reading. |
| 3 | **Spacing effect.** In a study of more than 1,350 people, the best gap between reviews grows with how long you want to remember. It is about 20–40% of a 1-week target, falling to 5–10% of a 1-year target. | Cepeda, Vul, Rohrer, Wixted & Pashler (2008), *Psychological Science* 19(11) | Supports intervals that keep growing, up to months. |
| 4 | **Expanding vs equal spacing.** Waiting before the *first* test (so that retrieval takes some effort) is what matters for long-term retention. The exact expansion pattern made little difference. | Karpicke & Roediger (2007), *JEP:LMC* 33(4); Karpicke & Roediger (2010), *Memory & Cognition* 38(1) | We don't need a perfect schedule, so fuzz and a review that is a few days late are harmless. Easy, effortless reviews of well-known cards add little, which supports auto-archiving and not reviewing cards early. |
| 5 | **Answer format.** Short-answer (production) practice beats multiple choice for retention, and corrective feedback helps. | Kang, McDermott & Roediger (2007); McDaniel, Roediger & McDermott (2007); Butler & Roediger (2008) | Supports the typed-answer card type and showing the correct answer after a miss. |
| 6 | **Big-picture review.** Out of 10 common study techniques, *practice testing* and *distributed practice* were the only two rated "high utility". | Dunlosky et al. (2013), *Psychological Science in the Public Interest* 14(1) | Good headline for the info page: the app combines the two best-rated techniques. |

## 2. Candidate algorithms (the "real world" systems)

### A. Leitner system (1972): **chosen, in modified form**
- German science journalist Sebastian Leitner. Cards sit in numbered boxes. A correct answer moves a card up one box (longer interval). In the original, a wrong answer sends it back to box 1.
- Our variant is gentler (see section 3).

### B. Pimsleur graduated-interval recall (1967)
- Pimsleur *proposed* this fixed schedule; it was not an experimental result: 5 s, 25 s, 2 min, 10 min, 1 h, 5 h, 1 day, 5 days, 25 days, 4 months, 2 years.
- History and inspiration for the info page.

### C. SuperMemo SM-2 (Woźniak, 1987): **could-have / future feature**
- Intervals: I(1)=1 day, I(2)=6 days, then I(n)=I(n-1) × EF. The ease factor starts at 2.5 with a minimum of 1.3, adjusted by a 0–5 quality grade.
- Would plug in as a second scheduler; an `ISpacedRepetitionScheduler` interface is added only then (`PROJECT_CONTEXT.md` §16 #47).

### D. FSRS (Jarrett Ye, 2022): **future-improvement slide only**
- DSR model (Difficulty, Stability, Retrievability); built into Anki since 23.10. The C# ports on NuGet are small community packages with unverified .NET 11 compatibility.

## 3. Decided scheduling rules (MVP): a modified Leitner system

Implemented as `LeitnerScheduler` (no interface until a second scheduler exists, `PROJECT_CONTEXT.md` §16 #47). The interval table, fuzz percentage, daily-goal constants and round size live in configuration (`appsettings.json`), not hard-coded.

### Interval table
| Box | Wait after a correct answer |
|-----|-----------------------------|
| 0 | 1 day (new cards start here) |
| 1 | 3 days |
| 2 | 7 days |
| 3 | 14 days |
| 4 | 30 days |
| 5 | 90 days, the last box |
| — | Correct at the 90-day review → **auto-archived ("Mastered")** |

### Rules
1. **Correct answer (normal review):** move up one box; the next review is that box's interval (with fuzz). A correct answer in the last box → the card is **automatically archived**.
2. **Wrong answer:** show the correct answer, move **down one box** (never below 0), set `IsRelearning = true`, due **tomorrow**.
3. **Correct answer while relearning:** stay in the (already lowered) box, clear `IsRelearning`, wait that box's interval.
4. **Wrong answer while relearning:** drop one more box, due tomorrow again.
5. **Every card type counts the same** (typed, multiple choice, matching).
6. **Auto-archive:** archived cards never appear in "Today's" queue. They can be practised freely in the old-cards section, which does not change their schedule.
7. **Re-activate:** from the archive, the user can re-activate a card. It goes into **box 2 in relearning mode**, due tomorrow, then 7 days. It doesn't start at box 0, because relearning is faster than first-time learning (the method of savings).
8. **Fuzz (MVP):** for intervals of 7 days or more, multiply by a random factor of 0.9–1.1 (30 → 27–33 days). Intervals of 1 and 3 days are not fuzzed.
9. **New-card waiting room + dynamic daily goal (MVP, see section 4).**
10. **Free practice is only for archived (mastered) cards**, and never moves anything. It is logged in `ReviewLog` with source = Practice. Cards still in orbit can't be practised outside their schedule: an early review makes the next scheduled review too easy (finding 4) and could push a card to a wider orbit before it has proven itself at that gap.
11. **Cards are never reviewed early in scheduled mode.** Only cards due today or earlier can move between boxes. "Doing more" means learning *new* cards (see section 4), not pulling tomorrow's reviews forward.

### Example trace (fuzz ignored)
| Day | Event | Box after | Next review |
|-----|-------|-----------|-------------|
| 0 | Introduced from the waiting room | 0 | Day 1 |
| 1 | Correct | 1 (3 d) | Day 4 |
| 4 | Correct | 2 (7 d) | Day 11 |
| 11 | Correct | 3 (14 d) | Day 25 |
| 25 | **Wrong** | 2 (7 d), relearning | Day 26 |
| 26 | Correct (relearning) | 2 (7 d) | Day 33 |
| 33 | Correct | 3 (14 d) | Day 47 |
| 47 | Correct | 4 (30 d) | Day 77 |
| 77 | Correct | 5 (90 d) | Day 167 |
| 167 | Correct | **Archived (Mastered)** | — |

## 4. Workload and the dynamic daily goal

### The key number: each new card costs about 7–10 reviews in its lifetime
From a simulation of schedule 1-3-7-14-30-90 with auto-archive and fuzz:

| Answer accuracy | Reviews per day for every 1 new card per day |
|-----------------|----------------------------------------------|
| 95% | ~7 |
| 90% | ~8 |
| 85% | ~10 |
| 80% | ~12 |

The *intake of new cards* is what drives the workload, so it is also the best signal for how much a user can handle.

### Options considered
| Approach | Verdict |
|----------|---------|
| No limit | ❌ 10 new cards/day → ~97 reviews/day |
| Hard cap on reviews, overflow to tomorrow | ❌ If intake is higher than the cap, overdue reviews pile up without end (740+ overdue after ~13 months at only 2 new cards/day with a cap of 10) |
| Daily goal as a % of total cards | ❌ This happens naturally anyway: about 5–7% of active cards are due on any given day. But it can't decide how many *new* cards to introduce, and a new user with 0 cards would get a goal of 0 |
| Weekly goal | ❌ as the scheduling unit (cards in boxes 0–1 have 1–3 day intervals and can't wait a week). ✅ as a friendly *display* (weekly summary) |
| **Dynamic goal based on how fast the user adds cards + waiting room** | ✅ **Chosen** |

### The formula
```
addRate   = cards added in the last 14 days / 14            (always divide by 14, so one big first day doesn't spike the goal)
dailyGoal = clamp( 5 × round(2 × addRate), MinGoal = 10, MaxGoal = 50 )   // ≈ 10 × addRate, rounded to whole rounds of 5
```
- Cards added = cards created by the user + cards assigned by a teacher or added from a pre-made category.
- 10 = roughly the reviews each new card costs per day at about 85% accuracy (from the table above). Configurable.
- Examples: 1 card every 2 days → 10 (the minimum); 1.7/day → 15; 3/day → 30; 10/day → 50 (the maximum).
- Reasoning for the cap of 50: more than 50 a day is hard to actually learn, and anyone breezing through more than 50 is reviewing cards that are too easy to need it.

### Building Today's list (all invisible to the user)
1. Take due reviews in priority order: **relearning first → lowest box → most overdue**, up to `dailyGoal`.
2. If there is room left, top up with new cards from the waiting room (oldest first).
3. Due reviews that didn't fit simply roll over to tomorrow. While reviews fill the whole goal, **no new cards are introduced**, so any pile-up drains by itself. The waiting room acts as the shock absorber.
4. A review that is a few days late costs almost nothing (finding 4). Lower boxes go first because those memories are the most fragile.

### Study session flow: rounds of 5 (decided)
- The goal is always a whole number of rounds (a multiple of 5). A **shorter last round** happens only when there aren't enough cards, for example 7 cards = a round of 5 + a round of 2.
- A progress bar fills toward the daily goal, and after each round: **Next 5** / **Stop for now**. Stopping halfway is fine, because unfinished cards roll over invisibly.
- **Celebrations at three levels:** a small one for each correct answer, a medium one for each finished round, and the biggest one for reaching the daily goal. They should be satisfying but not over the top.
- When the goal is reached: **bonus round** (5 more), **practise your stars** (archived cards only, no box movement) or **done for today**. Extra *new* cards per day are limited to half the daily goal, in whole rounds, minimum 5 (goal 10: 5 · 20: 10 · 30: 15 · 50: 25).
- Why not let users pull *tomorrow's reviews* forward? Reviewing before a card is due makes retrieval easier and less effective (finding 4). It would also empty the coming days.

### Simulation results (85% accuracy, one simulated year)
| User type | Goal | Cards shown/day (avg) | 95% of reviews no later than | Waiting room at year end |
|-----------|------|-----------------------|------------------------------|--------------------------|
| Casual (1 card every 2 days) | 10 | ~5 | on time | 0 |
| Steady (3/day) | 30 | ~28 | on time (skipping 25% of days: ≤4 days late) | ~9 |
| Bursty (30 cards every 10 days) | ~30 | ~27 | ≤3 days late | 0 |
| Ambitious (10/day) | 50 (max) | 50 | ≤1 day late | grows (~1,600) |

- The ambitious user is limited by arithmetic: 10 new cards a day would need about 100 reviews a day. The cap keeps their days at 50, and the extra cards wait unharmed in the waiting room. Nothing is being forgotten, because these cards haven't been learned yet.
- Days with fewer cards than the goal (the casual user) are not a problem: there is simply nothing due. That is exactly when the "good day to add cards" hint makes sense.

### UX rules (no stress)
- **Never** show a backlog, overdue count or waiting-room count. The dashboard only shows "Today's mission: N" (N ≤ goal) and a friendly 7-day forecast.
- **Weekly summary** instead of streaks: "This week you reviewed 87 cards and mastered 3". It is positive only, and nothing can be "broken".
- "Today is a good day to add cards" → shown when the waiting room is empty and the next few days are below the goal.
- Teacher lesson plans drop cards into the student's waiting room, so they are balanced automatically and also raise the student's add rate.

## References
- Murre, J. M. J., & Dros, J. (2015). Replication and Analysis of Ebbinghaus' Forgetting Curve. *PLOS ONE*, 10(7). https://pmc.ncbi.nlm.nih.gov/articles/PMC4492928
- Roediger, H. L., & Karpicke, J. D. (2006). Test-Enhanced Learning. *Psychological Science*, 17(3), 249–255.
- Cepeda, N. J., Vul, E., Rohrer, D., Wixted, J. T., & Pashler, H. (2008). Spacing effects in learning: A temporal ridgeline of optimal retention. *Psychological Science*, 19(11), 1095–1102. https://pubmed.ncbi.nlm.nih.gov/19076480/
- Karpicke, J. D., & Roediger, H. L. (2007). Expanding retrieval practice promotes short-term retention, but equally spaced retrieval enhances long-term retention. *JEP: Learning, Memory, and Cognition*, 33(4), 704–719.
- Kang, S. H. K., McDermott, K. B., & Roediger, H. L. (2007). Test format and corrective feedback modify the effect of testing on long-term retention. *European Journal of Cognitive Psychology*, 19(4–5).
- Dunlosky, J., Rawson, K. A., Marsh, E. J., Nathan, M. J., & Willingham, D. T. (2013). Improving Students' Learning With Effective Learning Techniques. *PSPI*, 14(1), 4–58.
- Leitner, S. (1972). *So lernt man lernen*. https://en.wikipedia.org/wiki/Leitner_system
- Pimsleur, P. (1967). A Memory Schedule. *Modern Language Journal*, 51(2).
- Woźniak, P. (1990). Optimization of learning (SM-2). https://en.wikipedia.org/wiki/SuperMemo
- FSRS / Open Spaced Repetition. https://github.com/open-spaced-repetition
