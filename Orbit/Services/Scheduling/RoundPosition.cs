namespace Orbit.Services.Scheduling;

/// <summary>Where the next card of today's mission is in the mission's rounds (R12): "Round 2 · card 3 of 5".</summary>
/// <param name="RoundNumber">1 for the first round of the day.</param>
/// <param name="CardNumber">The next card's place in its round, from 1.</param>
/// <param name="RoundSize">Cards in this round: 5, or up to 7 for the last round.</param>
public sealed record RoundPosition(int RoundNumber, int CardNumber, int RoundSize)
{
    /// <summary>The cards still to answer in this round, the next one included.</summary>
    public int CardsLeft => RoundSize - CardNumber + 1;
}
