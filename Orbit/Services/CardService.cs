using Microsoft.EntityFrameworkCore;
using Orbit.Data;
using Orbit.Models;

namespace Orbit.Services;

/// <summary>
/// Create, list, read, edit and delete the current user's cards (M3).
/// Every query filters on <c>userId</c>, which the caller takes from the logged-in user, never from the request (X1).
/// Someone else's card is treated exactly like a card that doesn't exist.
/// </summary>
public sealed class CardService(ApplicationDbContext db, IClock clock)
{
    public const int PageSize = 20;

    /// <summary>Saves a new card in the waiting room (R10): orbit 0, no due date. Returns its id.</summary>
    public async Task<int> CreateAsync(string userId, CardType type, CardInput input, CancellationToken cancellationToken)
    {
        EnsureOptionsMatchType(type, input);

        var card = new Card
        {
            UserId = userId,
            Type = type,
            Question = input.Question,
            Answer = input.Answer,
            CreatedAt = clock.UtcNow.UtcDateTime,
        };
        AddOptions(card, input.WrongOptions);

        db.Cards.Add(card);
        await db.SaveChangesAsync(cancellationToken);
        return card.Id;
    }

    /// <summary>
    /// The user's cards still in orbit or in the waiting room, newest first. Mastered cards are listed in the
    /// Constellation instead. <paramref name="search"/> matches the question or the answer.
    /// </summary>
    public async Task<CardPage> ListAsync(string userId, string? search, int page, CancellationToken cancellationToken)
    {
        var query = db.Cards.AsNoTracking().Where(c => c.UserId == userId && !c.IsArchived);

        var term = search?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            // Contains is sent as a parameter, and EF escapes % and _ in it, so they are matched as plain text
            query = query.Where(c => c.Question.Contains(term) || c.Answer.Contains(term));
        }

        var count = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (count + PageSize - 1) / PageSize);
        var shownPage = Math.Clamp(page, 1, totalPages);

        var cards = await query
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Skip((shownPage - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        return new CardPage(cards, shownPage, totalPages, count);
    }

    /// <summary>The card with its wrong options in order, or null when it doesn't exist or isn't the user's.</summary>
    public Task<Card?> GetAsync(string userId, int cardId, CancellationToken cancellationToken) =>
        db.Cards.AsNoTracking()
            .Include(c => c.Options.OrderBy(o => o.SortOrder))
            .SingleOrDefaultAsync(c => c.Id == cardId && c.UserId == userId, cancellationToken);

    /// <summary>
    /// Changes the text and the wrong options. The type, orbit and dates stay as they are (R22).
    /// Returns false when the card doesn't exist or isn't the user's.
    /// </summary>
    public async Task<bool> UpdateAsync(string userId, int cardId, CardInput input, CancellationToken cancellationToken)
    {
        var card = await db.Cards
            .Include(c => c.Options)
            .SingleOrDefaultAsync(c => c.Id == cardId && c.UserId == userId, cancellationToken);
        if (card is null)
        {
            return false;
        }

        EnsureOptionsMatchType(card.Type, input);

        card.Question = input.Question;
        card.Answer = input.Answer;
        // An option can't exist without its card, so EF deletes the removed ones
        card.Options.Clear();
        AddOptions(card, input.WrongOptions);

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>
    /// Deletes the card permanently; the database deletes its options and answer history with it (R22).
    /// Returns false when the card doesn't exist or isn't the user's.
    /// </summary>
    public async Task<bool> DeleteAsync(string userId, int cardId, CancellationToken cancellationToken)
    {
        var deleted = await db.Cards
            .Where(c => c.Id == cardId && c.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
        return deleted == 1;
    }

    // The form validates this (step 23); reaching here with the wrong mix is a bug, not a user error
    private static void EnsureOptionsMatchType(CardType type, CardInput input)
    {
        if (type == CardType.TypedAnswer && input.WrongOptions.Count > 0)
        {
            throw new ArgumentException("A typed-answer card has no options.", nameof(input));
        }

        if (type == CardType.MultipleChoice && input.WrongOptions.Count == 0)
        {
            throw new ArgumentException("A multiple-choice card needs at least one wrong option.", nameof(input));
        }
    }

    private static void AddOptions(Card card, IReadOnlyList<string> wrongOptions)
    {
        for (var i = 0; i < wrongOptions.Count; i++)
        {
            card.Options.Add(new CardOption { Text = wrongOptions[i], SortOrder = i });
        }
    }
}
