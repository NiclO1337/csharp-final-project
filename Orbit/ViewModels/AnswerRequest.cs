using System.ComponentModel.DataAnnotations;

namespace Orbit.ViewModels;

/// <summary>
/// The JSON body of <c>POST /api/study/answer</c>. Only what the client may decide (R21): which card, which mode and
/// the answer text. No user id, orbit, dates or "correct" (X4, X13): the server works those out.
/// </summary>
public sealed class AnswerRequest
{
    /// <summary>
    /// The longest answer the API accepts (§6, "Answer (study)"). Longer than a stored answer (150, <see cref="Models.Card.AnswerMaxLength"/>)
    /// on purpose: the typed text is only compared, never stored, so this limit just stops huge input. It leaves room for
    /// extra spaces and punctuation (R20 removes them) and for the AI answer check (S1), where a whole sentence can be right.
    /// </summary>
    public const int AnswerMaxLength = 300;

    /// <summary>A missing or someone else's card id gives 404, like a card that doesn't exist (X1).</summary>
    public int CardId { get; set; }

    [Required]
    [AllowedValues(StudyModes.Today, StudyModes.Extra, StudyModes.Practice, ErrorMessage = "StudyModeUnknown")]
    public string Mode { get; set; } = "";

    /// <summary>Typed text, or the chosen option's text. Empty or only spaces → 400, never counted as wrong (R20).</summary>
    [Required(ErrorMessage = "StudyAnswerRequired")]
    [StringLength(AnswerMaxLength, ErrorMessage = "CardAnswerTooLong")]
    public string Answer { get; set; } = "";
}
