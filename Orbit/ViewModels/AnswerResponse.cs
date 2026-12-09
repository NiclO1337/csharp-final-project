using Orbit.Services;

namespace Orbit.ViewModels;

/// <summary>The JSON of <c>POST /api/study/answer</c>: the server's verdict and what it did with the card (R21).</summary>
/// <param name="CorrectAnswer">Always sent, so the feedback can show it.</param>
/// <param name="Orbit">The card's orbit (0–5) after the answer; null in free practice, where nothing changes.</param>
/// <param name="NextReviewDate">Null when the card was just mastered, and in free practice.</param>
/// <param name="Mastered">True only when this answer made the card a star (R3), for the celebration.</param>
/// <param name="Progress">Today's mission after the answer; null in free practice.</param>
public sealed record AnswerResponse(
    bool Correct,
    string CorrectAnswer,
    int? Orbit,
    DateOnly? NextReviewDate,
    bool Mastered,
    StudyProgress? Progress)
{
    public static AnswerResponse From(AnswerOutcome.Answered answered) =>
        new(
            answered.IsCorrect,
            answered.CorrectAnswer,
            answered.Box,
            answered.NextReviewDate,
            answered.IsMastered,
            answered.Progress);

    public static AnswerResponse From(AnswerOutcome.Practiced practiced) =>
        new(practiced.IsCorrect, practiced.CorrectAnswer, Orbit: null, NextReviewDate: null, Mastered: false, Progress: null);
}
