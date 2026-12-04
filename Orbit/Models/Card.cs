namespace Orbit.Models;

/// <summary>A Learn-atunity: a question and its answer, owned by one user (§6).</summary>
public class Card
{
    public const int QuestionMaxLength = 300;
    public const int AnswerMaxLength = 150;

    public int Id { get; set; }

    /// <summary>The owner. Always set from the logged-in user, never from a request.</summary>
    public required string UserId { get; set; }

    public CardType Type { get; set; }

    public required string Question { get; set; }

    /// <summary>The correct answer. For multiple choice: the correct option.</summary>
    public required string Answer { get; set; }

    /// <summary>The orbit, 0 (Launch Pad) to 5 (Jupiter).</summary>
    public int Box { get; set; }

    public bool IsRelearning { get; set; }

    /// <summary>The app day the card is due. Null = in the waiting room (R10).</summary>
    public DateOnly? NextReviewDate { get; set; }

    /// <summary>UTC.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>UTC. When the card left the waiting room.</summary>
    public DateTime? IntroducedAt { get; set; }

    /// <summary>UTC.</summary>
    public DateTime? LastReviewedAt { get; set; }

    /// <summary>True when mastered: the card is a star in the Constellation.</summary>
    public bool IsArchived { get; set; }

    /// <summary>UTC.</summary>
    public DateTime? ArchivedAt { get; set; }

    /// <summary>The wrong options of a multiple-choice card. Empty for typed answers.</summary>
    public List<CardOption> Options { get; } = [];
}
