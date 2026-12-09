using Orbit.Models;
using Orbit.Services;

namespace Orbit.ViewModels;

/// <summary>The JSON of <c>GET /api/study/round</c>: the cards in the order they are asked.</summary>
/// <param name="Cards">Empty when nothing is left in this mode.</param>
/// <param name="Progress">Today's mission; null in free practice, which has nothing to do with it.</param>
public sealed record StudyRoundResponse(IReadOnlyList<StudyCardResponse> Cards, StudyProgress? Progress)
{
    public static StudyRoundResponse From(StudyRound round, IRandomSource random) =>
        new([.. round.Cards.Select(card => StudyCardResponse.From(card, random))], round.Progress);

    public static StudyRoundResponse FromPractice(IReadOnlyList<Card> cards, IRandomSource random) =>
        new([.. cards.Select(card => StudyCardResponse.From(card, random))], Progress: null);
}
