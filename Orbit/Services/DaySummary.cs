namespace Orbit.Services;

/// <summary>
/// What the user did today, for the "Mission complete" page (step 29b). Positive only (like R18): what was done and
/// what moved out, never what went wrong. Practice answers are not counted: they change nothing (R16).
/// </summary>
/// <param name="AppDate">Today's app day, for the date on the page.</param>
/// <param name="Progress">Today's mission; the page is only shown when it is complete.</param>
/// <param name="Answered">Answers today in today's mission and in bonus rounds.</param>
/// <param name="MovedOut">Of those, the ones that sent the card to a wider orbit or made it a star.</param>
/// <param name="NewStars">The questions of the cards that became stars today (R3), in the order they did.</param>
/// <param name="HasLeftovers">Due cards are still waiting after the mission: show the catch-up nudge, never a number (R23).</param>
/// <param name="HasBonusCards">A bonus round would have cards (R15); if not, the page offers "Add new cards" instead.</param>
/// <param name="HasStars">The user has mastered cards, so free practice has something to show (R16).</param>
public sealed record DaySummary(
    DateOnly AppDate,
    StudyProgress Progress,
    int Answered,
    int MovedOut,
    IReadOnlyList<string> NewStars,
    bool HasLeftovers,
    bool HasBonusCards,
    bool HasStars);
