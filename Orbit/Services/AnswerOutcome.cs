namespace Orbit.Services;

/// <summary>
/// What happened to an answer. <c>closed</c> (C# 15): the cases below are the only ones, so a <c>switch</c> that
/// handles them all needs no default arm, and the compiler warns wherever a new case isn't handled yet.
/// </summary>
public closed record AnswerOutcome
{
    /// <summary>The answer was checked and saved.</summary>
    /// <param name="CorrectAnswer">Always sent back, so the feedback can show it.</param>
    /// <param name="Box">The card's orbit after the answer.</param>
    /// <param name="NextReviewDate">Null when the card was mastered.</param>
    public sealed record Answered(
        bool IsCorrect,
        string CorrectAnswer,
        int Box,
        DateOnly? NextReviewDate,
        bool IsMastered,
        StudyProgress Progress) : AnswerOutcome;

    /// <summary>A free-practice answer (R16): checked and logged, but the card doesn't change.</summary>
    /// <param name="CorrectAnswer">Always sent back, so the feedback can show it.</param>
    public sealed record Practiced(bool IsCorrect, string CorrectAnswer) : AnswerOutcome;

    /// <summary>The card doesn't exist, isn't the user's, or can't be answered in this mode (X1: all look the same).</summary>
    public sealed record CardNotFound : AnswerOutcome;

    /// <summary>Today's mission is already complete, so the answer can't count for it (§16 #67).</summary>
    public sealed record MissionComplete : AnswerOutcome;

    /// <summary>Bonus rounds open only after today's mission is complete (R15, §16 #67).</summary>
    public sealed record MissionNotComplete : AnswerOutcome;

    /// <summary>Another request answered the card first, for example a double submit (§16 #66).</summary>
    public sealed record AlreadyAnswered : AnswerOutcome;
}
