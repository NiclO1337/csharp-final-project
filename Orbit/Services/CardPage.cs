using Orbit.Models;

namespace Orbit.Services;

/// <summary>One page of the user's card list.</summary>
/// <param name="Page">The page shown (1-based), after out-of-range numbers were moved to the nearest page.</param>
/// <param name="TotalPages">At least 1, also when there are no cards.</param>
/// <param name="TotalCount">All cards on all pages that the list (and search) includes.</param>
public sealed record CardPage(IReadOnlyList<Card> Cards, int Page, int TotalPages, int TotalCount);
