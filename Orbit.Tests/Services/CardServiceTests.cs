using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Orbit.Models;
using Orbit.Options;
using Orbit.Services;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace Orbit.Tests.Services;

// xUnit creates a new instance per test, so every test gets its own empty database
public sealed class CardServiceTests : IDisposable
{
    private static readonly DateTimeOffset _now = new(2026, 12, 7, 9, 0, 0, TimeSpan.Zero);
    private static readonly CardInput _typed = new("What is the closest star?", "The Sun", []);
    private static readonly CardInput _choice = new("Which planet is red?", "Mars", ["Venus", "Jupiter"]);

    private readonly TestDatabase _database = new();
    private readonly FakeTimeProvider _time = new(_now);

    public void Dispose() => _database.Dispose();

    private CardService CreateService() =>
        new(_database.CreateContext(), new AppClock(
            _time, OptionsFactory.Create(
                new TimeOptions { TimeZoneId = "Europe/Stockholm", DayStartHour = 4 })));

    private async Task<Card> LoadAsync(int cardId)
    {
        using var context = _database.CreateContext();
        return await context.Cards.Include(c => c.Options).SingleAsync(c => c.Id == cardId);
    }

    // Moves a card out of the waiting room, as studying would
    private async Task ScheduleAsync(int cardId, int box, bool isRelearning = false, bool isArchived = false)
    {
        using var context = _database.CreateContext();
        var card = await context.Cards.SingleAsync(c => c.Id == cardId);
        card.Box = box;
        card.IsRelearning = isRelearning;
        // A mastered card has no due date (§16 #46)
        card.NextReviewDate = isArchived ? null : new DateOnly(2026, 12, 20);
        card.IsArchived = isArchived;
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task CreateAsync_NewCard_GoesToWaitingRoomAsync()
    {
        var id = await CreateService().CreateAsync(TestDatabase.UserA, CardType.TypedAnswer, _typed, CancellationToken.None);

        var card = await LoadAsync(id);
        Assert.Equal(TestDatabase.UserA, card.UserId);
        Assert.Equal(0, card.Box);
        Assert.Null(card.NextReviewDate);
        Assert.Null(card.IntroducedAt);
        Assert.False(card.IsRelearning);
        Assert.False(card.IsArchived);
        Assert.Equal(_now.UtcDateTime, card.CreatedAt);
    }

    [Fact]
    public async Task CreateAsync_MultipleChoice_SavesWrongOptionsInOrderAsync()
    {
        var service = CreateService();
        var id = await service.CreateAsync(TestDatabase.UserA, CardType.MultipleChoice, _choice, CancellationToken.None);

        var card = await CreateService().GetAsync(TestDatabase.UserA, id, CancellationToken.None);

        Assert.NotNull(card);
        Assert.Equal(["Venus", "Jupiter"], card.Options.Select(o => o.Text));
    }

    [Theory]
    [InlineData(CardType.TypedAnswer, "Venus")]
    [InlineData(CardType.MultipleChoice)]
    public async Task CreateAsync_OptionsDontMatchType_ThrowsAndSavesNothingAsync(
        CardType type, params string[] wrongOptions)
    {
        var input = new CardInput("Question?", "Answer", wrongOptions);

        await Assert.ThrowsAsync<ArgumentException>(
            () => CreateService().CreateAsync(TestDatabase.UserA, type, input, CancellationToken.None));

        using var context = _database.CreateContext();
        Assert.Empty(context.Cards);
    }

    [Fact]
    public async Task GetAsync_OtherUsersCard_ReturnsNullAsync()
    {
        var id = await CreateService().CreateAsync(TestDatabase.UserB, CardType.TypedAnswer, _typed, CancellationToken.None);

        Assert.Null(await CreateService().GetAsync(TestDatabase.UserA, id, CancellationToken.None));
    }

    [Fact]
    public async Task ListAsync_CardsOfSeveralUsers_ReturnsOnlyOwnActiveCardsNewestFirstAsync()
    {
        var service = CreateService();
        var older = await service.CreateAsync(TestDatabase.UserA, CardType.TypedAnswer, _typed, CancellationToken.None);
        _time.Advance(TimeSpan.FromMinutes(1));
        var newer = await service.CreateAsync(TestDatabase.UserA, CardType.MultipleChoice, _choice, CancellationToken.None);
        var mastered = await service.CreateAsync(TestDatabase.UserA, CardType.TypedAnswer, _typed, CancellationToken.None);
        await ScheduleAsync(mastered, box: 5, isArchived: true);
        await service.CreateAsync(TestDatabase.UserB, CardType.TypedAnswer, _typed, CancellationToken.None);

        var page = await CreateService().ListAsync(TestDatabase.UserA, search: null, page: 1, CancellationToken.None);

        Assert.Equal([newer, older], page.Cards.Select(c => c.Id));
        Assert.Equal(2, page.TotalCount);
    }

    [Theory]
    [InlineData("planet", "Which planet is red?")]   // in the question
    [InlineData("Sun", "What is the closest star?")]  // in the answer
    [InlineData("  Mars  ", "Which planet is red?")]  // spaces around the term are ignored
    public async Task ListAsync_Search_MatchesQuestionOrAnswerAsync(string search, string expectedQuestion)
    {
        var service = CreateService();
        await service.CreateAsync(TestDatabase.UserA, CardType.TypedAnswer, _typed, CancellationToken.None);
        await service.CreateAsync(TestDatabase.UserA, CardType.MultipleChoice, _choice, CancellationToken.None);

        var page = await CreateService().ListAsync(TestDatabase.UserA, search, page: 1, CancellationToken.None);

        Assert.Equal([expectedQuestion], page.Cards.Select(c => c.Question));
    }

    [Theory]
    [InlineData("5%")]
    [InlineData("5_")]
    public async Task ListAsync_SearchWithWildcardCharacter_MatchesItAsPlainTextAsync(string search)
    {
        var service = CreateService();
        await service.CreateAsync(TestDatabase.UserA, CardType.TypedAnswer, new CardInput("How much is 500 / 100?", "5", []), CancellationToken.None);
        await service.CreateAsync(TestDatabase.UserA, CardType.TypedAnswer, new CardInput($"What does {search} mean?", "Nothing", []), CancellationToken.None);

        var page = await CreateService().ListAsync(TestDatabase.UserA, search, page: 1, CancellationToken.None);

        // "500" would match if the term were treated as a LIKE pattern ("5" + anything)
        Assert.Equal([$"What does {search} mean?"], page.Cards.Select(c => c.Question));
    }

    [Theory]
    [InlineData(1, 1, CardService.PageSize)]
    [InlineData(2, 2, 5)]
    [InlineData(0, 1, CardService.PageSize)]   // below the first page → first page
    [InlineData(-3, 1, CardService.PageSize)]
    [InlineData(9, 2, 5)]                      // past the last page → last page
    public async Task ListAsync_OnePageAndFiveCards_ReturnsRequestedPageAsync(int requestedPage, int expectedPage, int expectedCount)
    {
        var service = CreateService();
        for (var i = 0; i < CardService.PageSize + 5; i++)
        {
            await service.CreateAsync(TestDatabase.UserA, CardType.TypedAnswer, _typed, CancellationToken.None);
        }

        var page = await CreateService().ListAsync(TestDatabase.UserA, search: null, requestedPage, CancellationToken.None);

        Assert.Equal(expectedPage, page.Page);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal(CardService.PageSize + 5, page.TotalCount);
        Assert.Equal(expectedCount, page.Cards.Count);
    }

    [Fact]
    public async Task ListAsync_NoCards_ReturnsOneEmptyPageAsync()
    {
        var page = await CreateService().ListAsync(TestDatabase.UserA, search: null, page: 1, CancellationToken.None);

        Assert.Empty(page.Cards);
        Assert.Equal(1, page.Page);
        Assert.Equal(1, page.TotalPages);
    }

    [Fact]
    public async Task UpdateAsync_OwnCard_ChangesTextAndKeepsTypeAndScheduleAsync()
    {
        var id = await CreateService().CreateAsync(TestDatabase.UserA, CardType.MultipleChoice, _choice, CancellationToken.None);
        await ScheduleAsync(id, box: 3, isRelearning: true);

        var updated = await CreateService().UpdateAsync(
            TestDatabase.UserA, id, new CardInput("Which planet has rings?", "Saturn", ["Mars"]), CancellationToken.None);

        Assert.True(updated);
        var card = await LoadAsync(id);
        Assert.Equal("Which planet has rings?", card.Question);
        Assert.Equal("Saturn", card.Answer);
        Assert.Equal(["Mars"], card.Options.Select(o => o.Text));
        Assert.Equal(CardType.MultipleChoice, card.Type);
        Assert.Equal(3, card.Box);
        Assert.True(card.IsRelearning);
        Assert.Equal(new DateOnly(2026, 12, 20), card.NextReviewDate);
    }

    [Fact]
    public async Task UpdateAsync_RemovedOptions_AreDeletedAsync()
    {
        var id = await CreateService().CreateAsync(TestDatabase.UserA, CardType.MultipleChoice, _choice, CancellationToken.None);

        await CreateService().UpdateAsync(TestDatabase.UserA, id, _choice with { WrongOptions = ["Earth"] }, CancellationToken.None);

        using var context = _database.CreateContext();
        Assert.Equal(["Earth"], context.CardOptions.Select(o => o.Text));
    }

    [Fact]
    public async Task UpdateAsync_OtherUsersCard_ReturnsFalseAndChangesNothingAsync()
    {
        var id = await CreateService().CreateAsync(TestDatabase.UserB, CardType.TypedAnswer, _typed, CancellationToken.None);

        var updated = await CreateService().UpdateAsync(
            TestDatabase.UserA, id, new CardInput("Changed?", "Changed", []), CancellationToken.None);

        Assert.False(updated);
        Assert.Equal(_typed.Question, (await LoadAsync(id)).Question);
    }

    [Fact]
    public async Task DeleteAsync_OwnCard_DeletesCardOptionsAndHistoryAsync()
    {
        var id = await CreateService().CreateAsync(TestDatabase.UserA, CardType.MultipleChoice, _choice, CancellationToken.None);
        using (var context = _database.CreateContext())
        {
            context.ReviewLogs.Add(new ReviewLog { CardId = id, AnsweredAt = _now.UtcDateTime, AppDate = new DateOnly(2026, 12, 7) });
            await context.SaveChangesAsync();
        }

        var deleted = await CreateService().DeleteAsync(TestDatabase.UserA, id, CancellationToken.None);

        Assert.True(deleted);
        using var check = _database.CreateContext();
        Assert.Empty(check.Cards);
        Assert.Empty(check.CardOptions);
        Assert.Empty(check.ReviewLogs);
    }

    [Fact]
    public async Task DeleteAsync_OtherUsersCard_ReturnsFalseAndKeepsCardAsync()
    {
        var id = await CreateService().CreateAsync(TestDatabase.UserB, CardType.TypedAnswer, _typed, CancellationToken.None);

        var deleted = await CreateService().DeleteAsync(TestDatabase.UserA, id, CancellationToken.None);

        Assert.False(deleted);
        using var context = _database.CreateContext();
        Assert.Single(context.Cards);
    }
}
