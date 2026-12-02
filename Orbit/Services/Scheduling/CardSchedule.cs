namespace Orbit.Services.Scheduling;

/// <summary>
/// The scheduling part of a card: everything the Leitner rules read and change.
/// </summary>
/// <param name="Box">The orbit, 0 (Launch Pad) to the last box (Jupiter).</param>
/// <param name="IsRelearning">True after a wrong answer, until the card is answered correctly again.</param>
/// <param name="NextReviewDate">The app day the card is due. Null in the waiting room and when archived.</param>
/// <param name="IsArchived">True when the card is mastered and lives in the Constellation.</param>
public sealed record CardSchedule(int Box, bool IsRelearning, DateOnly? NextReviewDate, bool IsArchived);
