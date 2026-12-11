using Orbit.Models;
using Orbit.Services;

namespace Orbit.ViewModels;

/// <summary>The JSON of <c>GET /api/study/round</c>: the cards in the order they are asked.</summary>
/// <param name="Cards">Empty when nothing is left in this mode.</param>
/// <param name="Progress">Today's mission; null in free practice, which has nothing to do with it.</param>
/// <param name="RoundNumber">Today's mission only: the round in the day ("Round 2"); null in bonus rounds and practice.</param>
/// <param name="FirstCardNumber">Today's mission only: the first card's place in its round ("card 3 of 5").</param>
/// <param name="RoundSize">Today's mission only: cards in the whole round, also the ones answered before a break.</param>
public sealed record StudyRoundResponse(
    IReadOnlyList<StudyCardResponse> Cards,
    StudyProgress? Progress,
    int? RoundNumber,
    int? FirstCardNumber,
    int? RoundSize)
{
    public static StudyRoundResponse From(StudyRound round, IRandomSource random) =>
        new(
            [.. round.Cards.Select(card => StudyCardResponse.From(card, random))],
            round.Progress,
            round.Position?.RoundNumber,
            round.Position?.CardNumber,
            round.Position?.RoundSize);

    public static StudyRoundResponse FromPractice(IReadOnlyList<Card> cards, IRandomSource random) =>
        new([.. cards.Select(card => StudyCardResponse.From(card, random))], Progress: null, null, null, null);
}
