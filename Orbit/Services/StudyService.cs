using Microsoft.EntityFrameworkCore;
using Orbit.Data;
using Orbit.Models;
using Orbit.Services.Scheduling;

namespace Orbit.Services;

/// <summary>
/// Studying (M4–M6): today's plan, the rounds of today's mission and the answers to them. Loads and saves through the DbContext and
/// leaves the rules to the pure classes in Services/Scheduling. Every query filters on <c>userId</c>, which the
/// caller takes from the logged-in user, never from the request (X1).
/// </summary>
public sealed class StudyService(
    ApplicationDbContext db,
    IClock clock,
    IRandomSource random,
    DailyGoalCalculator goalCalculator,
    ReviewQueue reviewQueue,
    LeitnerScheduler scheduler,
    IntervalFuzzer fuzzer)
{
    /// <summary>
    /// R11: today's plan. The first call on an app day fixes the goal and moves new cards out of the waiting
    /// room; every later call that day returns the same plan.
    /// </summary>
    public async Task<DailyPlan> GetOrCreatePlanAsync(string userId, CancellationToken cancellationToken)
    {
        var today = clock.Today;
        var existing = await FindPlanAsync(userId, today, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        try
        {
            return await CreatePlanAsync(userId, today, cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another request (a second tab, a double click) saved today's plan between our check and our save.
            // The unique index on (UserId, AppDate) refused ours, and the database rolled back the whole save,
            // so no extra cards were introduced. Forget our unsaved changes and use the plan that won.
            db.ChangeTracker.Clear();
            var winner = await FindPlanAsync(userId, today, cancellationToken);
            if (winner is null)
            {
                // Not the race: some other save error. Let it surface instead of hiding it
                throw;
            }

            return winner;
        }
    }

    /// <summary>
    /// R12–R13: the next round of today's mission (5 cards, or up to 7 when that empties the mission), most
    /// urgent first, with the progress. Creates today's plan first if needed.
    /// </summary>
    public async Task<StudyRound> GetTodayRoundAsync(string userId, CancellationToken cancellationToken)
    {
        var plan = await GetOrCreatePlanAsync(userId, cancellationToken);
        var today = plan.AppDate;

        var answeredToday = await CountAnsweredTodayAsync(userId, today, cancellationToken);

        // Only the columns the priority order needs (R13); the round is picked in memory
        var dueCards = await DueCards(userId, today)
            // Never null here: DueCards only takes cards that have a date
            .Select(card => new DueCard(card.Id, card.Box, card.IsRelearning, card.NextReviewDate!.Value))
            .ToListAsync(cancellationToken);

        var remaining = ReviewQueue.RemainingToday(plan.Goal, answeredToday, dueCards.Count);
        var roundIds = ReviewQueue.PickInPriorityOrder(dueCards, reviewQueue.NextRoundSize(remaining));

        var cardsById = await db.Cards.AsNoTracking()
            .Include(card => card.Options.OrderBy(option => option.SortOrder))
            .Where(card => card.UserId == userId && roundIds.Contains(card.Id))
            .ToDictionaryAsync(card => card.Id, cancellationToken);

        // The database returns the cards in any order; the round keeps the priority order
        Card[] round = [.. roundIds.Select(id => cardsById[id])];

        return new StudyRound(round, new StudyProgress(plan.Goal, answeredToday, remaining));
    }

    /// <summary>
    /// Checks and saves an answer to a card in today's mission (R2–R6, R20, R21). The card must be the user's and
    /// due, and the mission not complete yet (§16 #67). The card, its new schedule and the log are one save (X11).
    /// </summary>
    /// <param name="answer">Typed text, or the chosen option's text. Never empty: the API rejects that first (R20).</param>
    public async Task<AnswerOutcome> SubmitTodayAnswerAsync(
        string userId, int cardId, string answer, CancellationToken cancellationToken)
    {
        var plan = await GetOrCreatePlanAsync(userId, cancellationToken);
        var today = plan.AppDate;

        // Tracked, so the changes below are saved
        var card = await DueCards(userId, today).SingleOrDefaultAsync(c => c.Id == cardId, cancellationToken);
        if (card is null)
        {
            return new AnswerOutcome.CardNotFound();
        }

        var answeredBefore = await CountAnsweredTodayAsync(userId, today, cancellationToken);
        var dueBefore = await DueCards(userId, today).CountAsync(cancellationToken);
        if (ReviewQueue.RemainingToday(plan.Goal, answeredBefore, dueBefore) == 0)
        {
            return new AnswerOutcome.MissionComplete();
        }

        var isCorrect = card.Type == CardType.MultipleChoice
            ? AnswerChecker.IsCorrectChoice(answer, card.Answer)
            : AnswerChecker.IsCorrectTyped(answer, card.Answer);
        var boxBefore = card.Box;
        ApplyAnswer(card, isCorrect, today);
        db.ReviewLogs.Add(new ReviewLog
        {
            CardId = card.Id,
            AnsweredAt = clock.UtcNow.UtcDateTime,
            AppDate = today,
            WasCorrect = isCorrect,
            BoxBefore = boxBefore,
            BoxAfter = card.Box,
            Source = ReviewSource.Today,
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // LastReviewedAt changed since we read the card: another request answered it first. Nothing of ours
            // was saved; forget it so a later save in this request doesn't try again
            db.ChangeTracker.Clear();
            return new AnswerOutcome.AlreadyAnswered();
        }

        var answeredAfter = await CountAnsweredTodayAsync(userId, today, cancellationToken);
        var dueAfter = await DueCards(userId, today).CountAsync(cancellationToken);
        var progress = new StudyProgress(
            plan.Goal, answeredAfter, ReviewQueue.RemainingToday(plan.Goal, answeredAfter, dueAfter));

        return new AnswerOutcome.Answered(
            isCorrect, card.Answer, card.Box, card.NextReviewDate, card.IsArchived, progress);
    }

    // The Leitner rules decide the new schedule; the clock gives the timestamps (§7: LeitnerScheduler)
    private void ApplyAnswer(Card card, bool isCorrect, DateOnly today)
    {
        var next = scheduler.ApplyAnswer(
            new CardSchedule(card.Box, card.IsRelearning, card.NextReviewDate, card.IsArchived),
            isCorrect,
            today,
            fuzzer.FactorFrom(random.NextDouble()));

        var now = clock.UtcNow.UtcDateTime;
        card.Box = next.Box;
        card.IsRelearning = next.IsRelearning;
        card.NextReviewDate = next.NextReviewDate;
        card.LastReviewedAt = now;
        if (next.IsArchived)
        {
            card.IsArchived = true;
            card.ArchivedAt = now;
        }
    }

    // Answers in Today mode on the user's cards; bonus rounds and practice don't count toward the mission (R12)
    private Task<int> CountAnsweredTodayAsync(string userId, DateOnly today, CancellationToken cancellationToken) =>
        db.ReviewLogs.CountAsync(
            log => log.AppDate == today
                && log.Source == ReviewSource.Today
                && db.Cards.Any(card => card.Id == log.CardId && card.UserId == userId),
            cancellationToken);

    private Task<DailyPlan?> FindPlanAsync(string userId, DateOnly today, CancellationToken cancellationToken) =>
        db.DailyPlans.SingleOrDefaultAsync(plan => plan.UserId == userId && plan.AppDate == today, cancellationToken);

    private async Task<DailyPlan> CreatePlanAsync(string userId, DateOnly today, CancellationToken cancellationToken)
    {
        // R9: cards added during the window's app days, today included
        var windowStart = clock.StartOf(today.AddDays(1 - goalCalculator.AddRateWindowDays)).UtcDateTime;
        var addedInWindow = await db.Cards.CountAsync(
            card => card.UserId == userId && card.CreatedAt >= windowStart, cancellationToken);
        var goal = goalCalculator.CalculateGoal(addedInWindow);

        var dueCount = await DueCards(userId, today).CountAsync(cancellationToken);
        var waitingCount = await WaitingRoom(userId).CountAsync(cancellationToken);
        var toIntroduce = DailyPlanner.NewCardsToIntroduce(goal, dueCount, waitingCount);

        // R10: oldest first. Tracked, so the changes below are saved together with the plan
        var newCards = await WaitingRoom(userId)
            .OrderBy(card => card.CreatedAt)
            .ThenBy(card => card.Id)
            .Take(toIntroduce)
            .ToListAsync(cancellationToken);

        var now = clock.UtcNow.UtcDateTime;
        foreach (var card in newCards)
        {
            // Waiting cards are already in orbit 0
            card.NextReviewDate = today;
            card.IntroducedAt = now;
        }

        var plan = new DailyPlan
        {
            UserId = userId,
            AppDate = today,
            Goal = goal,
            NewCardsIntroduced = newCards.Count,
        };
        db.DailyPlans.Add(plan);

        // One save = one transaction: the plan and the introduced cards are saved together or not at all
        await db.SaveChangesAsync(cancellationToken);
        return plan;
    }

    private IQueryable<Card> DueCards(string userId, DateOnly today) =>
        db.Cards.Where(card => card.UserId == userId
            && !card.IsArchived
            && card.NextReviewDate != null
            && card.NextReviewDate <= today);

    // Mastered cards have no date either (§16 #46), so they are filtered out explicitly
    private IQueryable<Card> WaitingRoom(string userId) =>
        db.Cards.Where(card => card.UserId == userId && !card.IsArchived && card.NextReviewDate == null);
}
