using Orbit.Models;

namespace Orbit.Services;

/// <summary>
/// The next round of today's mission: the cards in the order they are asked (R13), with their wrong options,
/// and the progress. The cards include the answer, so the API must map them to a DTO that leaves it out (step 27).
/// </summary>
/// <param name="Cards">Empty when the mission is complete.</param>
public sealed record StudyRound(IReadOnlyList<Card> Cards, StudyProgress Progress);
