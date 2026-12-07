using Orbit.Options;
using Orbit.Services;

namespace Orbit.ViewModels;

/// <summary>The "Your cards" page: one page of the user's active cards, the search and the paging.</summary>
/// <param name="Search">The search as typed, shown again in the search field. Null or empty = no search.</param>
/// <param name="TotalCount">All active cards (or all matches while searching), for "64 Learn-atunities in orbit".</param>
/// <param name="OrbitCount">How many orbit dots to draw: one per interval in the settings (R1).</param>
public sealed record CardListViewModel(
    IReadOnlyList<CardListItem> Cards, string? Search, int Page, int TotalPages, int TotalCount, int OrbitCount)
{
    public bool IsSearching => !string.IsNullOrWhiteSpace(Search);

    /// <summary>
    /// The count line is shown only for the full list: while searching it would look like the user's total.
    /// Revisit before the deadline: it also counts waiting-room cards (§16 still open).
    /// </summary>
    public bool ShowsCount => !IsSearching && TotalCount > 0;

    /// <summary>Singular or plural text for the count line.</summary>
    public string CountResourceKey => TotalCount == 1 ? "CardsCountOne" : "CardsCount";

    /// <param name="today">The current app day, to say when each card comes back.</param>
    public static CardListViewModel From(CardPage page, string? search, DateOnly today, SchedulerOptions settings) => new(
        [.. page.Cards.Select(card => new CardListItem(
            card.Id, card.Question, card.Type, card.Box, NextVisit.From(card.NextReviewDate, today)))],
        search,
        page.Page,
        page.TotalPages,
        page.TotalCount,
        settings.IntervalsInDays.Length);
}
