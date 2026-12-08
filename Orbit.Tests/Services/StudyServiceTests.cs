using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Time.Testing;
using Orbit.Data;
using Orbit.Models;
using Orbit.Options;
using Orbit.Services;
using Orbit.Services.Scheduling;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace Orbit.Tests.Services;

// xUnit creates a new instance per test, so every test gets its own empty database
public sealed class StudyServiceTests : IDisposable
{
    // 10:00 in Stockholm, so the app day is 8 Dec
    private static readonly DateTimeOffset _now = new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly _today = new(2026, 12, 8);
    // Long before the 14-day add-rate window, so these cards don't raise the goal above 10
    private static readonly DateTime _longAgo = new(2026, 10, 1, 12, 0, 0, DateTimeKind.Utc);

    private static readonly IntervalFuzzer _fuzzer = new(fuzzPercent: 10, minIntervalDays: 7);

    private readonly TestDatabase _database = new();
    private readonly FakeTimeProvider _time = new(_now);

    // 0.5 → fuzz factor 1.0, so intervals are exactly the configured days unless a test changes it
    private FixedRandomSource _random = new(0.5);

    public void Dispose() => _database.Dispose();

    // The settings from appsettings.json: goal 10–50 over 14 days, rounds of 5 (up to 7), orbits 1-3-7-14-30-90 days
    private StudyService CreateService(params IInterceptor[] interceptors) =>
        new(
            _database.CreateContext(interceptors),
            new AppClock(_time, OptionsFactory.Create(new TimeOptions { TimeZoneId = "Europe/Stockholm", DayStartHour = 4 })),
            _random,
            new DailyGoalCalculator(minGoal: 10, maxGoal: 50, addRateWindowDays: 14, roundSize: 5, reviewsPerNewCard: 10),
            new ReviewQueue(roundSize: 5, mergeRemainderUpTo: 2),
            new LeitnerScheduler([1, 3, 7, 14, 30, 90], reactivateBox: 2, _fuzzer),
            _fuzzer);

    private static Card NewCard(
        string userId = TestDatabase.UserA,
        DateOnly? due = null,
        int box = 0,
        bool isRelearning = false,
        bool isArchived = false,
        DateTime? createdAt = null) =>
        new()
        {
            UserId = userId,
            Question = "Question?",
            Answer = "Answer",
            NextReviewDate = due,
            Box = box,
            IsRelearning = isRelearning,
            IsArchived = isArchived,
            CreatedAt = createdAt ?? _longAgo,
        };

    // Cards created one minute apart, oldest first
    private static Card[] WaitingCards(int count, string userId = TestDatabase.UserA) =>
        [.. Enumerable.Range(0, count).Select(i => NewCard(userId, createdAt: _longAgo.AddMinutes(i)))];

    private static Card[] DueCards(int count) => [.. Enumerable.Range(0, count).Select(_ => NewCard(due: _today))];

    private static ReviewLog Log(Card card, DateOnly appDate, ReviewSource source = ReviewSource.Today) =>
        new() { CardId = card.Id, AppDate = appDate, Source = source, AnsweredAt = _now.UtcDateTime };

    // Saves through its own context; the ids are filled in on the given objects
    private async Task SaveAsync(params object[] entities)
    {
        using var context = _database.CreateContext();
        context.AddRange(entities);
        await context.SaveChangesAsync();
    }

    private async Task<Card> LoadAsync(Card card)
    {
        using var context = _database.CreateContext();
        return await context.Cards.SingleAsync(c => c.Id == card.Id);
    }

    private async Task<List<ReviewLog>> LoadLogsAsync()
    {
        using var context = _database.CreateContext();
        return await context.ReviewLogs.ToListAsync();
    }

    private Task<AnswerOutcome> AnswerAsync(Card card, string answer, params IInterceptor[] interceptors) =>
        CreateService(interceptors).SubmitTodayAnswerAsync(TestDatabase.UserA, card.Id, answer, CancellationToken.None);

    private async Task<List<DailyPlan>> LoadPlansAsync()
    {
        using var context = _database.CreateContext();
        return await context.DailyPlans.ToListAsync();
    }

    [Fact]
    public async Task GetOrCreatePlanAsync_FirstCallOfDay_SavesPlanForTodayAsync()
    {
        var plan = await CreateService().GetOrCreatePlanAsync(TestDatabase.UserA, CancellationToken.None);

        var saved = Assert.Single(await LoadPlansAsync());
        Assert.Equal(plan.Id, saved.Id);
        Assert.Equal(TestDatabase.UserA, saved.UserId);
        Assert.Equal(_today, saved.AppDate);
        Assert.Equal(10, saved.Goal);
        Assert.Equal(0, saved.NewCardsIntroduced);
        Assert.Equal(0, saved.ExtraNewIntroduced);
    }

    // R9: 18 cards in 14 days → 1.29 a day → 5 × round(2.57) = 15; 17 cards → 5 × round(2.43) = 10.
    // The window starts when app day 25 Nov starts: 04:00 Stockholm = 03:00 UTC
    [Theory]
    [InlineData("2026-11-25T03:00:00Z", 15)]
    [InlineData("2026-11-25T02:59:59Z", 10)]
    public async Task GetOrCreatePlanAsync_CardsAddedInLastFourteenAppDays_SetGoalAsync(
        string boundaryCardCreatedAt, int expectedGoal)
    {
        var recent = Enumerable.Range(0, 17).Select(i => NewCard(createdAt: _now.UtcDateTime.AddHours(-i)));
        var boundary = NewCard(
            createdAt: DateTimeOffset.Parse(boundaryCardCreatedAt, CultureInfo.InvariantCulture).UtcDateTime);
        await SaveAsync([.. recent, boundary]);

        var plan = await CreateService().GetOrCreatePlanAsync(TestDatabase.UserA, CancellationToken.None);

        Assert.Equal(expectedGoal, plan.Goal);
    }

    // R11: goal 10, 3 due → room for 7, taken from the waiting room oldest first
    [Fact]
    public async Task GetOrCreatePlanAsync_RoomUnderGoal_IntroducesOldestWaitingCardsAsync()
    {
        var waiting = WaitingCards(12);
        await SaveAsync([.. DueCards(3), .. waiting.Reverse()]);

        var plan = await CreateService().GetOrCreatePlanAsync(TestDatabase.UserA, CancellationToken.None);

        Assert.Equal(7, plan.NewCardsIntroduced);
        foreach (var card in waiting[..7])
        {
            var saved = await LoadAsync(card);
            Assert.Equal(_today, saved.NextReviewDate);
            Assert.Equal(_now.UtcDateTime, saved.IntroducedAt);
            Assert.Equal(0, saved.Box);
        }

        foreach (var card in waiting[7..])
        {
            var saved = await LoadAsync(card);
            Assert.Null(saved.NextReviewDate);
            Assert.Null(saved.IntroducedAt);
        }
    }

    // R11 + R14: due reviews fill the goal, so nothing new is added to the pile
    [Fact]
    public async Task GetOrCreatePlanAsync_DueCardsFillGoal_IntroducesNothingAsync()
    {
        var waiting = WaitingCards(5);
        await SaveAsync([.. DueCards(10), .. waiting]);

        var plan = await CreateService().GetOrCreatePlanAsync(TestDatabase.UserA, CancellationToken.None);

        Assert.Equal(0, plan.NewCardsIntroduced);
        Assert.Null((await LoadAsync(waiting[0])).NextReviewDate);
    }

    [Fact]
    public async Task GetOrCreatePlanAsync_FewerWaitingCardsThanRoom_IntroducesAllOfThemAsync()
    {
        await SaveAsync(WaitingCards(4));

        var plan = await CreateService().GetOrCreatePlanAsync(TestDatabase.UserA, CancellationToken.None);

        Assert.Equal(4, plan.NewCardsIntroduced);
    }

    // A card created after today's plan waits for tomorrow's plan (or a bonus round)
    [Fact]
    public async Task GetOrCreatePlanAsync_SecondCallSameDay_ReturnsSamePlanAndIntroducesNothingMoreAsync()
    {
        var first = await CreateService().GetOrCreatePlanAsync(TestDatabase.UserA, CancellationToken.None);
        var later = NewCard();
        await SaveAsync(later);

        var second = await CreateService().GetOrCreatePlanAsync(TestDatabase.UserA, CancellationToken.None);

        Assert.Equal(first.Id, second.Id);
        Assert.Single(await LoadPlansAsync());
        Assert.Null((await LoadAsync(later)).NextReviewDate);
    }

    [Fact]
    public async Task GetOrCreatePlanAsync_NextAppDay_CreatesNewPlanAsync()
    {
        await CreateService().GetOrCreatePlanAsync(TestDatabase.UserA, CancellationToken.None);
        // 10:00 → 04:00 the next morning, when the next app day starts
        _time.Advance(TimeSpan.FromHours(18));

        var plan = await CreateService().GetOrCreatePlanAsync(TestDatabase.UserA, CancellationToken.None);

        Assert.Equal(_today.AddDays(1), plan.AppDate);
        Assert.Equal(2, (await LoadPlansAsync()).Count);
    }

    // Another user's cards, and mastered cards (no date, §16 #46), are neither due nor waiting
    [Fact]
    public async Task GetOrCreatePlanAsync_OtherUsersAndMasteredCards_AreLeftAloneAsync()
    {
        var othersWaiting = NewCard(TestDatabase.UserB);
        var mastered = NewCard(isArchived: true);
        await SaveAsync([.. Enumerable.Range(0, 10).Select(_ => NewCard(TestDatabase.UserB, due: _today)), othersWaiting, mastered]);

        var plan = await CreateService().GetOrCreatePlanAsync(TestDatabase.UserA, CancellationToken.None);

        Assert.Equal(0, plan.NewCardsIntroduced);
        Assert.Null((await LoadAsync(othersWaiting)).NextReviewDate);
        Assert.Null((await LoadAsync(mastered)).NextReviewDate);
    }

    // Two requests on the first visit of the day (a second tab, a double click): both find no plan, one saves
    // first. The other must use that plan, and its own introduced cards must not be saved
    [Fact]
    public async Task GetOrCreatePlanAsync_OtherRequestSavesPlanFirst_ReturnsThatPlanAsync()
    {
        var waiting = WaitingCards(3);
        await SaveAsync(waiting);
        var otherRequest = new OtherRequestSavesFirst(_database, other =>
            other.DailyPlans.Add(new DailyPlan { UserId = TestDatabase.UserA, AppDate = _today, Goal = 25 }));

        var plan = await CreateService(otherRequest).GetOrCreatePlanAsync(TestDatabase.UserA, CancellationToken.None);

        Assert.Equal(25, plan.Goal);
        Assert.Equal(0, plan.NewCardsIntroduced);
        Assert.Single(await LoadPlansAsync());
        Assert.Null((await LoadAsync(waiting[0])).NextReviewDate);
    }

    // R13: relearning → lowest orbit → oldest date → lowest id. R12: 8 left → a round of 5
    [Fact]
    public async Task GetTodayRoundAsync_DueCards_ServesRoundInPriorityOrderAsync()
    {
        var box1 = NewCard(due: _today, box: 1);
        var box0Today = NewCard(due: _today);
        var relearning = NewCard(due: _today, box: 2, isRelearning: true);
        var box0Older = NewCard(due: _today.AddDays(-3));
        var box0TodayLaterId = NewCard(due: _today);
        var box3 = NewCard(due: _today, box: 3);
        var box4 = NewCard(due: _today, box: 4);
        var box5 = NewCard(due: _today, box: 5);
        var notDueYet = NewCard(due: _today.AddDays(1));
        await SaveAsync(box1, box0Today, relearning, box0Older, box0TodayLaterId, box3, box4, box5, notDueYet);

        var round = await CreateService().GetTodayRoundAsync(TestDatabase.UserA, CancellationToken.None);

        Assert.Equal(
            [relearning.Id, box0Older.Id, box0Today.Id, box0TodayLaterId.Id, box1.Id],
            round.Cards.Select(c => c.Id));
        Assert.Equal(new StudyProgress(Goal: 10, AnsweredToday: 0, Remaining: 8), round.Progress);
    }

    // R12: 7 or fewer left come in one round
    [Fact]
    public async Task GetTodayRoundAsync_SevenLeft_ServesThemAllAsync()
    {
        await SaveAsync(DueCards(7));

        var round = await CreateService().GetTodayRoundAsync(TestDatabase.UserA, CancellationToken.None);

        Assert.Equal(7, round.Cards.Count);
    }

    // Only today's answers in Today mode count; bonus rounds, practice, yesterday and other users don't
    [Fact]
    public async Task GetTodayRoundAsync_AnsweredToday_CountsOnlyTodayModeAsync()
    {
        var answered = Enumerable.Range(0, 6).Select(_ => NewCard(due: _today.AddDays(3), box: 1)).ToArray();
        var othersCard = NewCard(TestDatabase.UserB, due: _today.AddDays(3));
        await SaveAsync([.. DueCards(12), .. answered, othersCard]);
        await SaveAsync(
        [
            .. answered.Select(card => Log(card, _today)),
            Log(answered[0], _today, ReviewSource.Extra),
            Log(answered[0], _today, ReviewSource.Practice),
            Log(answered[0], _today.AddDays(-1)),
            Log(othersCard, _today),
        ]);

        var round = await CreateService().GetTodayRoundAsync(TestDatabase.UserA, CancellationToken.None);

        Assert.Equal(new StudyProgress(Goal: 10, AnsweredToday: 6, Remaining: 4), round.Progress);
        Assert.Equal(4, round.Cards.Count);
    }

    // R12 + R14: due cards left over after the goal wait for a bonus round or tomorrow
    [Fact]
    public async Task GetTodayRoundAsync_GoalReached_ReturnsEmptyRoundAsync()
    {
        var due = DueCards(15);
        await SaveAsync(due);
        await SaveAsync([.. due.Take(10).Select(card => Log(card, _today))]);

        var round = await CreateService().GetTodayRoundAsync(TestDatabase.UserA, CancellationToken.None);

        Assert.Empty(round.Cards);
        Assert.True(round.Progress.IsMissionComplete);
    }

    [Fact]
    public async Task GetTodayRoundAsync_NoPlanYet_IntroducesNewCardsIntoRoundAsync()
    {
        await SaveAsync(WaitingCards(3));

        var round = await CreateService().GetTodayRoundAsync(TestDatabase.UserA, CancellationToken.None);

        Assert.Equal(3, round.Cards.Count);
        Assert.Single(await LoadPlansAsync());
    }

    [Fact]
    public async Task GetTodayRoundAsync_MultipleChoiceCard_IncludesOptionsInOrderAsync()
    {
        var card = NewCard(due: _today);
        card.Type = CardType.MultipleChoice;
        card.Options.Add(new CardOption { Text = "Second", SortOrder = 1 });
        card.Options.Add(new CardOption { Text = "First", SortOrder = 0 });
        await SaveAsync(card);

        var round = await CreateService().GetTodayRoundAsync(TestDatabase.UserA, CancellationToken.None);

        Assert.Equal(["First", "Second"], Assert.Single(round.Cards).Options.Select(o => o.Text));
    }

    [Fact]
    public async Task GetTodayRoundAsync_OtherUsersDueCards_AreNotServedAsync()
    {
        await SaveAsync(NewCard(TestDatabase.UserB, due: _today));

        var round = await CreateService().GetTodayRoundAsync(TestDatabase.UserA, CancellationToken.None);

        Assert.Empty(round.Cards);
    }

    // R2 + R20: "  the SUN! " is the same answer as "The Sun"; orbit 1 → 2, back in 7 days
    [Fact]
    public async Task SubmitTodayAnswerAsync_CorrectTypedAnswer_MovesUpOneOrbitAndLogsAsync()
    {
        var card = NewCard(due: _today, box: 1);
        card.Answer = "The Sun";
        await SaveAsync(card);

        var outcome = await AnswerAsync(card, "  the SUN! ");

        var answered = Assert.IsType<AnswerOutcome.Answered>(outcome);
        Assert.True(answered.IsCorrect);
        Assert.Equal("The Sun", answered.CorrectAnswer);
        Assert.Equal(2, answered.Box);
        Assert.Equal(_today.AddDays(7), answered.NextReviewDate);
        Assert.False(answered.IsMastered);

        var saved = await LoadAsync(card);
        Assert.Equal(2, saved.Box);
        Assert.Equal(_today.AddDays(7), saved.NextReviewDate);
        Assert.Equal(_now.UtcDateTime, saved.LastReviewedAt);

        var log = Assert.Single(await LoadLogsAsync());
        Assert.Equal(card.Id, log.CardId);
        Assert.True(log.WasCorrect);
        Assert.Equal(1, log.BoxBefore);
        Assert.Equal(2, log.BoxAfter);
        Assert.Equal(ReviewSource.Today, log.Source);
        Assert.Equal(_today, log.AppDate);
        Assert.Equal(_now.UtcDateTime, log.AnsweredAt);
    }

    // R8: random 0 → factor 0.9; orbit 2 → 3 waits 14 × 0.9 = 12.6 → 13 days
    [Fact]
    public async Task SubmitTodayAnswerAsync_CorrectIntoLongOrbit_FuzzesIntervalAsync()
    {
        _random = new FixedRandomSource(0);
        var card = NewCard(due: _today, box: 2);
        await SaveAsync(card);

        var outcome = await AnswerAsync(card, "Answer");

        Assert.Equal(_today.AddDays(13), Assert.IsType<AnswerOutcome.Answered>(outcome).NextReviewDate);
    }

    // R4: orbit 4 → 3, relearning, back tomorrow; the feedback still gets the right answer
    [Fact]
    public async Task SubmitTodayAnswerAsync_WrongAnswer_MovesDownAndComesBackTomorrowAsync()
    {
        var card = NewCard(due: _today, box: 4);
        await SaveAsync(card);

        var outcome = await AnswerAsync(card, "Something else");

        var answered = Assert.IsType<AnswerOutcome.Answered>(outcome);
        Assert.False(answered.IsCorrect);
        Assert.Equal("Answer", answered.CorrectAnswer);
        var saved = await LoadAsync(card);
        Assert.Equal(3, saved.Box);
        Assert.True(saved.IsRelearning);
        Assert.Equal(_today.AddDays(1), saved.NextReviewDate);
        Assert.False(Assert.Single(await LoadLogsAsync()).WasCorrect);
    }

    // R3: correct in the last orbit → a star in the Constellation, with no due date (§16 #46)
    [Fact]
    public async Task SubmitTodayAnswerAsync_CorrectInLastOrbit_MastersCardAsync()
    {
        var card = NewCard(due: _today, box: 5);
        await SaveAsync(card);

        var outcome = await AnswerAsync(card, "Answer");

        var answered = Assert.IsType<AnswerOutcome.Answered>(outcome);
        Assert.True(answered.IsMastered);
        Assert.Null(answered.NextReviewDate);
        var saved = await LoadAsync(card);
        Assert.True(saved.IsArchived);
        Assert.Equal(_now.UtcDateTime, saved.ArchivedAt);
        Assert.Null(saved.NextReviewDate);
    }

    // R20: multiple choice compares the chosen option exactly
    [Theory]
    [InlineData("Mars", true)]
    [InlineData("Venus", false)]
    [InlineData("mars", false)]
    public async Task SubmitTodayAnswerAsync_MultipleChoice_ChecksChosenOptionAsync(string chosen, bool expectedCorrect)
    {
        var card = NewCard(due: _today);
        card.Type = CardType.MultipleChoice;
        card.Answer = "Mars";
        card.Options.Add(new CardOption { Text = "Venus" });
        await SaveAsync(card);

        var outcome = await AnswerAsync(card, chosen);

        Assert.Equal(expectedCorrect, Assert.IsType<AnswerOutcome.Answered>(outcome).IsCorrect);
    }

    // 3 due, nothing answered → after one answer: 1 answered, 2 left
    [Fact]
    public async Task SubmitTodayAnswerAsync_Answered_ReturnsProgressAfterAnswerAsync()
    {
        var due = DueCards(3);
        await SaveAsync(due);

        var outcome = await AnswerAsync(due[0], "Answer");

        Assert.Equal(
            new StudyProgress(Goal: 10, AnsweredToday: 1, Remaining: 2),
            Assert.IsType<AnswerOutcome.Answered>(outcome).Progress);
    }

    public static TheoryData<string, Card> NotAnswerableToday => new()
    {
        { "someone else's card", NewCard(TestDatabase.UserB, due: _today) },
        { "due tomorrow", NewCard(due: _today.AddDays(1)) },
        { "in the waiting room", NewCard() },
        { "mastered", NewCard(isArchived: true) },
    };

    // X1 + §16 #67: all look like a missing card, and nothing is changed or logged.
    // Today's plan already exists, so the waiting card isn't introduced by the answer's plan check (R11)
    [Theory]
    [MemberData(nameof(NotAnswerableToday))]
    public async Task SubmitTodayAnswerAsync_CardNotAnswerableToday_ReturnsNotFoundAsync(string reason, Card card)
    {
        await SaveAsync(card, new DailyPlan { UserId = TestDatabase.UserA, AppDate = _today, Goal = 10 });

        var outcome = await AnswerAsync(card, "Answer");

        Assert.True(outcome is AnswerOutcome.CardNotFound, reason);
        var saved = await LoadAsync(card);
        Assert.Equal(card.Box, saved.Box);
        Assert.Equal(card.NextReviewDate, saved.NextReviewDate);
        Assert.Null(saved.LastReviewedAt);
        Assert.Empty(await LoadLogsAsync());
    }

    [Fact]
    public async Task SubmitTodayAnswerAsync_CardDoesNotExist_ReturnsNotFoundAsync()
    {
        var outcome = await CreateService().SubmitTodayAnswerAsync(
            TestDatabase.UserA, cardId: 999, "Answer", CancellationToken.None);

        Assert.IsType<AnswerOutcome.CardNotFound>(outcome);
    }

    // §16 #67: a leftover due card after the goal belongs to a bonus round, not to today's mission
    [Fact]
    public async Task SubmitTodayAnswerAsync_MissionComplete_ChangesNothingAsync()
    {
        var due = DueCards(11);
        await SaveAsync(due);
        await SaveAsync([.. due.Take(10).Select(card => Log(card, _today))]);
        var leftover = due[10];

        var outcome = await AnswerAsync(leftover, "Answer");

        Assert.IsType<AnswerOutcome.MissionComplete>(outcome);
        Assert.Null((await LoadAsync(leftover)).LastReviewedAt);
        Assert.Equal(10, (await LoadLogsAsync()).Count);
    }

    // §16 #66: a double submit. Both requests read the card as due; the other one saves first
    [Fact]
    public async Task SubmitTodayAnswerAsync_OtherRequestAnsweredFirst_ReturnsAlreadyAnsweredAsync()
    {
        var card = NewCard(due: _today, box: 1);
        // The plan exists, so the answer is the service's first save
        await SaveAsync(card, new DailyPlan { UserId = TestDatabase.UserA, AppDate = _today, Goal = 10 });
        var otherRequest = new OtherRequestSavesFirst(_database, other =>
        {
            var copy = other.Cards.Single(c => c.Id == card.Id);
            copy.Box = 2;
            copy.LastReviewedAt = _now.UtcDateTime.AddSeconds(-1);
        });

        var outcome = await AnswerAsync(card, "Answer", otherRequest);

        Assert.IsType<AnswerOutcome.AlreadyAnswered>(outcome);
        Assert.Equal(2, (await LoadAsync(card)).Box);
        Assert.Empty(await LoadLogsAsync());
    }

    /// <summary>
    /// Plays another request that saves just before the service does (once): <c>otherRequest</c> changes a
    /// second context, which is then saved.
    /// </summary>
    private sealed class OtherRequestSavesFirst(TestDatabase database, Action<ApplicationDbContext> otherRequest)
        : SaveChangesInterceptor
    {
        private bool _done;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!_done)
            {
                _done = true;
                using var other = database.CreateContext();
                otherRequest(other);
                await other.SaveChangesAsync(cancellationToken);
            }

            return result;
        }
    }
}
