using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Orbit.Data;
using Orbit.Models;
using Orbit.Options;
using Orbit.Services.Scheduling;

namespace Orbit.Services;

/// <summary>
/// Studying (M4–M6): today's plan, the rounds of today's mission, bonus rounds and free practice, and the answers.
/// Loads and saves through the DbContext and leaves the rules to the pure classes in Services/Scheduling. Every
/// query filters on <c>userId</c>, which the caller takes from the logged-in user, never from the request (X1).
/// </summary>
public sealed class StudyService(
    ApplicationDbContext db,
    IClock clock,
    IRandomSource random,
    DailyGoalCalculator goalCalculator,
    ReviewQueue reviewQueue,
    LeitnerScheduler scheduler,
    IntervalFuzzer fuzzer,
    IOptions<SchedulerOptions> options)
{
    // Never null after startup validation; the throw only guards against skipping it
    private readonly int _practiceRoundSize = options.Value.PracticeRoundSize
        ?? throw new InvalidOperationException(
            $"{SchedulerOptions.SectionName}:{nameof(SchedulerOptions.PracticeRoundSize)} is not set.");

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
    /// urgent first, with the progress and where the round is in the mission. A round left halfway (the page was
    /// closed) is finished first, so "Round 2 · card 3 of 5" stays true across visits. Creates today's plan if needed.
    /// </summary>
    public async Task<StudyRound> GetTodayRoundAsync(string userId, CancellationToken cancellationToken)
    {
        var plan = await GetOrCreatePlanAsync(userId, cancellationToken);
        var today = plan.AppDate;

        var answeredToday = await CountAnsweredTodayAsync(userId, today, cancellationToken);
        var dueCards = await LoadDueCardsAsync(userId, today, cancellationToken);

        var remaining = ReviewQueue.RemainingToday(plan.Goal, answeredToday, dueCards.Count);
        var progress = new StudyProgress(plan.Goal, answeredToday, remaining);
        if (remaining == 0)
        {
            return new StudyRound([], progress);
        }

        var position = reviewQueue.PositionInMission(answeredToday + remaining, answeredToday);
        var roundIds = ReviewQueue.PickInPriorityOrder(dueCards, position.CardsLeft);

        var round = await LoadRoundAsync(userId, roundIds, cancellationToken);
        return new StudyRound(round, progress, position);
    }

    /// <summary>
    /// R15: the next bonus round, only after today's mission is complete: leftover due cards first (R13 order),
    /// then the oldest waiting cards while the day's limit on new bonus cards has room. Changes nothing: a waiting
    /// card is introduced when it is answered (§16 #65). Empty when nothing is left, and also while the mission
    /// isn't complete (the progress tells which).
    /// </summary>
    public async Task<StudyRound> GetExtraRoundAsync(string userId, CancellationToken cancellationToken)
    {
        var plan = await GetOrCreatePlanAsync(userId, cancellationToken);
        var progress = await GetProgressAsync(userId, plan, cancellationToken);
        if (!progress.IsMissionComplete)
        {
            return new StudyRound([], progress);
        }

        var dueCards = await LoadDueCardsAsync(userId, plan.AppDate, cancellationToken);
        var waitingCount = await WaitingRoom(userId).CountAsync(cancellationToken);
        var available = dueCards.Count + Math.Min(waitingCount, NewBonusCardsLeft(plan));
        var roundSize = reviewQueue.NextRoundSize(available);

        var dueIds = ReviewQueue.PickInPriorityOrder(dueCards, roundSize);
        var newIds = await WaitingRoom(userId)
            .OrderBy(card => card.CreatedAt)
            .ThenBy(card => card.Id)
            .Take(roundSize - dueIds.Count)
            .Select(card => card.Id)
            .ToListAsync(cancellationToken);

        var round = await LoadRoundAsync(userId, [.. dueIds, .. newIds], cancellationToken);
        return new StudyRound(round, progress);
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

        // Tracked, so the changes are saved
        var card = await DueCards(userId, plan.AppDate).SingleOrDefaultAsync(c => c.Id == cardId, cancellationToken);
        if (card is null)
        {
            return new AnswerOutcome.CardNotFound();
        }

        if ((await GetProgressAsync(userId, plan, cancellationToken)).IsMissionComplete)
        {
            return new AnswerOutcome.MissionComplete();
        }

        return await SaveAnswerAsync(card, answer, ReviewSource.Today, plan, cancellationToken);
    }

    /// <summary>
    /// Checks and saves an answer in a bonus round (R15; the normal rules R2–R6 apply). Only after the mission is
    /// complete (§16 #67). The card must be the user's and either due, or in the waiting room while the day's limit
    /// on new bonus cards has room; then it is introduced now and counted in the plan, in the same save (§16 #65).
    /// </summary>
    /// <param name="answer">Typed text, or the chosen option's text. Never empty: the API rejects that first (R20).</param>
    public async Task<AnswerOutcome> SubmitExtraAnswerAsync(
        string userId, int cardId, string answer, CancellationToken cancellationToken)
    {
        var plan = await GetOrCreatePlanAsync(userId, cancellationToken);
        var today = plan.AppDate;

        // Tracked, so the changes are saved
        var card = await db.Cards.SingleOrDefaultAsync(
            c => c.Id == cardId && c.UserId == userId && !c.IsArchived
                && (c.NextReviewDate == null || c.NextReviewDate <= today),
            cancellationToken);
        var isWaiting = card?.NextReviewDate is null;
        if (card is null || (isWaiting && NewBonusCardsLeft(plan) == 0))
        {
            return new AnswerOutcome.CardNotFound();
        }

        if (!(await GetProgressAsync(userId, plan, cancellationToken)).IsMissionComplete)
        {
            return new AnswerOutcome.MissionNotComplete();
        }

        if (isWaiting)
        {
            // R10 + R15: out of the waiting room into orbit 0, due today, counted toward the bonus limit
            card.NextReviewDate = today;
            card.IntroducedAt = clock.UtcNow.UtcDateTime;
            plan.ExtraNewIntroduced++;
        }

        return await SaveAnswerAsync(card, answer, ReviewSource.Extra, plan, cancellationToken);
    }

    /// <summary>
    /// R16: a free-practice round: random mastered cards from the Constellation, shuffled with the injected random
    /// source (§16 #69). Empty when the user has no mastered cards. Needs no daily plan and changes nothing.
    /// </summary>
    public async Task<IReadOnlyList<Card>> GetPracticeRoundAsync(string userId, CancellationToken cancellationToken)
    {
        var masteredIds = await db.Cards
            .Where(card => card.UserId == userId && card.IsArchived)
            // A fixed order in, so only the random source decides the order out
            .OrderBy(card => card.Id)
            .Select(card => card.Id)
            .ToListAsync(cancellationToken);

        int[] roundIds = [.. random.Shuffle(masteredIds).Take(_practiceRoundSize)];
        return await LoadRoundAsync(userId, roundIds, cancellationToken);
    }

    /// <summary>
    /// R16: checks and logs a free-practice answer (source <c>Practice</c>). The card must be the user's and mastered.
    /// Nothing about the card changes, so it can't be "answered twice" in a harmful way.
    /// </summary>
    /// <param name="answer">Typed text, or the chosen option's text. Never empty: the API rejects that first (R20).</param>
    public async Task<AnswerOutcome> SubmitPracticeAnswerAsync(
        string userId, int cardId, string answer, CancellationToken cancellationToken)
    {
        // Not tracked: the card is only read
        var card = await db.Cards.AsNoTracking().SingleOrDefaultAsync(
            c => c.Id == cardId && c.UserId == userId && c.IsArchived, cancellationToken);
        if (card is null)
        {
            return new AnswerOutcome.CardNotFound();
        }

        var isCorrect = IsCorrect(card, answer);
        db.ReviewLogs.Add(new ReviewLog
        {
            CardId = card.Id,
            AnsweredAt = clock.UtcNow.UtcDateTime,
            AppDate = clock.Today,
            WasCorrect = isCorrect,
            BoxBefore = card.Box,
            BoxAfter = card.Box,
            Source = ReviewSource.Practice,
        });
        await db.SaveChangesAsync(cancellationToken);

        return new AnswerOutcome.Practiced(isCorrect, card.Answer);
    }

    /// <summary>
    /// Today in numbers for the "Mission complete" page (DaySummary). Creates today's plan first if needed. Changes
    /// nothing else.
    /// </summary>
    public async Task<DaySummary> GetDaySummaryAsync(string userId, CancellationToken cancellationToken)
    {
        var plan = await GetOrCreatePlanAsync(userId, cancellationToken);
        var today = plan.AppDate;

        // Today's answers in the mission and bonus rounds (practice changes nothing, so it isn't counted)
        var answers = db.ReviewLogs.Where(log => log.AppDate == today
            && log.Source != ReviewSource.Practice
            && db.Cards.Any(card => card.Id == log.CardId && card.UserId == userId));
        var answered = await answers.CountAsync(cancellationToken);
        var movedUp = await answers.CountAsync(log => log.BoxAfter > log.BoxBefore, cancellationToken);

        // A card mastered in the last orbit keeps its box number, so stars are found by the day they were archived
        var startOfToday = clock.StartOf(today).UtcDateTime;
        var newStars = await db.Cards.AsNoTracking()
            .Where(card => card.UserId == userId && card.IsArchived && card.ArchivedAt >= startOfToday)
            .OrderBy(card => card.ArchivedAt)
            .ThenBy(card => card.Id)
            .Select(card => card.Question)
            .ToListAsync(cancellationToken);

        var dueCount = await DueCards(userId, today).CountAsync(cancellationToken);
        var hasNewBonusCards = NewBonusCardsLeft(plan) > 0
            && await WaitingRoom(userId).AnyAsync(cancellationToken);
        var hasStars = await db.Cards.AnyAsync(card => card.UserId == userId && card.IsArchived, cancellationToken);

        return new DaySummary(
            today,
            await GetProgressAsync(userId, plan, cancellationToken),
            answered,
            movedUp + newStars.Count,
            newStars,
            HasLeftovers: dueCount > 0,
            HasBonusCards: dueCount > 0 || hasNewBonusCards,
            hasStars);
    }

    // The answer check, the new schedule and the log, saved together. The card (and the plan, if changed) are tracked
    private async Task<AnswerOutcome> SaveAnswerAsync(
        Card card, string answer, ReviewSource source, DailyPlan plan, CancellationToken cancellationToken)
    {
        var isCorrect = IsCorrect(card, answer);
        var boxBefore = card.Box;
        ApplyAnswer(card, isCorrect, plan.AppDate);
        db.ReviewLogs.Add(new ReviewLog
        {
            CardId = card.Id,
            AnsweredAt = clock.UtcNow.UtcDateTime,
            AppDate = plan.AppDate,
            WasCorrect = isCorrect,
            BoxBefore = boxBefore,
            BoxAfter = card.Box,
            Source = source,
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

        var progress = await GetProgressAsync(card.UserId, plan, cancellationToken);
        return new AnswerOutcome.Answered(
            isCorrect, card.Answer, card.Box, card.NextReviewDate, card.IsArchived, progress);
    }

    // R20: multiple choice compares the chosen option exactly; typed answers are normalized first
    private static bool IsCorrect(Card card, string answer) =>
        card.Type == CardType.MultipleChoice
            ? AnswerChecker.IsCorrectChoice(answer, card.Answer)
            : AnswerChecker.IsCorrectTyped(answer, card.Answer);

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

    // R12: where the user is in today's mission
    private async Task<StudyProgress> GetProgressAsync(string userId, DailyPlan plan, CancellationToken cancellationToken)
    {
        var answeredToday = await CountAnsweredTodayAsync(userId, plan.AppDate, cancellationToken);
        var dueCount = await DueCards(userId, plan.AppDate).CountAsync(cancellationToken);
        return new StudyProgress(plan.Goal, answeredToday, ReviewQueue.RemainingToday(plan.Goal, answeredToday, dueCount));
    }

    // R15: how many more waiting cards bonus rounds may introduce today
    private int NewBonusCardsLeft(DailyPlan plan) =>
        Math.Max(0, goalCalculator.BonusNewCardLimit(plan.Goal) - plan.ExtraNewIntroduced);

    // Answers in Today mode on the user's cards; bonus rounds and practice don't count toward the mission (R12)
    private Task<int> CountAnsweredTodayAsync(string userId, DateOnly today, CancellationToken cancellationToken) =>
        db.ReviewLogs.CountAsync(
            log => log.AppDate == today
                && log.Source == ReviewSource.Today
                && db.Cards.Any(card => card.Id == log.CardId && card.UserId == userId),
            cancellationToken);

    // Only the columns the priority order needs (R13); rounds are picked in memory
    private Task<List<DueCard>> LoadDueCardsAsync(string userId, DateOnly today, CancellationToken cancellationToken) =>
        DueCards(userId, today)
            // Never null here: DueCards only takes cards that have a date
            .Select(card => new DueCard(card.Id, card.Box, card.IsRelearning, card.NextReviewDate!.Value))
            .ToListAsync(cancellationToken);

    // The round's cards with their options, in the order of the ids
    private async Task<Card[]> LoadRoundAsync(string userId, IReadOnlyList<int> ids, CancellationToken cancellationToken)
    {
        var cardsById = await db.Cards.AsNoTracking()
            .Include(card => card.Options.OrderBy(option => option.SortOrder))
            .Where(card => card.UserId == userId && ids.Contains(card.Id))
            .ToDictionaryAsync(card => card.Id, cancellationToken);

        // The database returns the cards in any order
        return [.. ids.Select(id => cardsById[id])];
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
