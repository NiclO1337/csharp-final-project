using Orbit.Models;
using Orbit.Options;
using Orbit.Services;
using Orbit.ViewModels;

namespace Orbit.Tests.ViewModels;

public class CardListViewModelTests
{
    private static readonly DateOnly _today = new(2026, 12, 7);
    private static readonly SchedulerOptions _settings = new() { IntervalsInDays = [1, 3, 7, 14, 30, 90] };

    private static Card NewCard(int box, DateOnly? nextReviewDate) => new()
    {
        UserId = "user",
        Question = "Question?",
        Answer = "Answer",
        Box = box,
        NextReviewDate = nextReviewDate,
    };

    [Fact]
    public void From_CardsWithAndWithoutDueDate_SaysWhenEachComesBack()
    {
        var page = new CardPage(
            [NewCard(0, null), NewCard(3, _today.AddDays(5))],
            Page: 1, TotalPages: 1, TotalCount: 2);

        var model = CardListViewModel.From(page, search: null, _today, _settings);

        Assert.True(model.Cards[0].IsWaiting);
        Assert.False(model.Cards[1].IsWaiting);
        Assert.Equal(new NextVisit(NextVisitKind.InDays, 5), model.Cards[1].NextVisit);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("star", true)]
    public void IsSearching_Search_TrueOnlyWithText(string? search, bool expected)
    {
        var model = CardListViewModel.From(new CardPage([], 1, 1, 0), search, _today, _settings);

        Assert.Equal(expected, model.IsSearching);
    }

    [Theory]
    [InlineData(null, 64, true)]
    [InlineData(null, 1, true)]
    [InlineData(null, 0, false)]     // no cards: the "no Learn-atunities yet" text says it instead
    [InlineData("star", 3, false)]   // searching: the count of matches would look like the total
    public void ShowsCount_SearchAndCount_OnlyForTheFullList(string? search, int totalCount, bool expected)
    {
        var model = CardListViewModel.From(new CardPage([], 1, 1, totalCount), search, _today, _settings);

        Assert.Equal(expected, model.ShowsCount);
    }

    [Theory]
    [InlineData(1, "CardsCountOne")]
    [InlineData(2, "CardsCount")]
    [InlineData(64, "CardsCount")]
    public void CountResourceKey_Count_SingularOnlyForOne(int totalCount, string expected)
    {
        var model = CardListViewModel.From(new CardPage([], 1, 1, totalCount), search: null, _today, _settings);

        Assert.Equal(expected, model.CountResourceKey);
    }
}
