using Microsoft.EntityFrameworkCore;
using Orbit.Data;
using Orbit.Models;
using Orbit.Services.Scheduling;

namespace Orbit.Services;

/// <summary>
/// Studying (M4–M6): today's plan and the rounds of today's mission. Loads and saves through the DbContext and
/// leaves the rules to the pure classes in Services/Scheduling. Every query filters on <c>userId</c>, which the
/// caller takes from the logged-in user, never from the request (X1).
/// </summary>
public sealed class StudyService(
    ApplicationDbContext db, IClock clock, DailyGoalCalculator goalCalculator, ReviewQueue reviewQueue)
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

        var answeredToday = await db.ReviewLogs.CountAsync(
            log => log.AppDate == today
                && log.Source == ReviewSource.Today
                && db.Cards.Any(card => card.Id == log.CardId && card.UserId == userId),
            cancellationToken);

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
