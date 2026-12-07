using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Orbit.Models;
using Orbit.Services;

namespace Orbit.ViewModels;

/// <summary>
/// The card form (create and edit). The form binds to this class, never to the <see cref="Card"/> entity,
/// so a request can't set the owner, orbit or dates (X13). Validated on the server with the rules in §6;
/// error messages are resource keys (SharedResource), translated by MVC's data annotations localization.
/// </summary>
public sealed class CardFormViewModel : IValidatableObject
{
    /// <summary>The form has this many wrong-option fields; empty ones are skipped.</summary>
    public const int MaxWrongOptions = 5;

    public CardType Type { get; set; } = CardType.TypedAnswer;

    [Required(ErrorMessage = "CardQuestionRequired")]
    [StringLength(Card.QuestionMaxLength, ErrorMessage = "CardQuestionTooLong")]
    public string Question { get; set; } = "";

    [Required(ErrorMessage = "CardAnswerRequired")]
    [StringLength(Card.AnswerMaxLength, ErrorMessage = "CardAnswerTooLong")]
    public string Answer { get; set; } = "";

    /// <summary>One entry per field in the form, in order. Empty fields arrive as null.</summary>
    public List<string?> WrongOptions { get; set; } = [];

    /// <summary>A new, empty form.</summary>
    public static CardFormViewModel Empty()
    {
        var model = new CardFormViewModel();
        model.AddEmptyOptionFields();
        return model;
    }

    /// <summary>The form for editing a saved card: its text, its options in order, then empty fields up to the maximum.</summary>
    public static CardFormViewModel FromCard(Card card)
    {
        var model = new CardFormViewModel
        {
            Type = card.Type,
            Question = card.Question,
            Answer = card.Answer,
            WrongOptions = [.. card.Options.OrderBy(option => option.SortOrder).Select(option => option.Text)],
        };
        model.AddEmptyOptionFields();
        return model;
    }

    /// <summary>Fills up to <see cref="MaxWrongOptions"/> fields, so the form always shows all of them.</summary>
    public void AddEmptyOptionFields()
    {
        while (WrongOptions.Count < MaxWrongOptions)
        {
            WrongOptions.Add(null);
        }
    }

    /// <summary>The filled-in wrong options, trimmed, in the order of the fields.</summary>
    public IReadOnlyList<string> FilledWrongOptions() =>
        [.. WrongOptions.OfType<string>().Where(option => !string.IsNullOrWhiteSpace(option)).Select(option => option.Trim())];

    /// <summary>
    /// The text to save, trimmed. A typed-answer card has no options, so any filled in before switching type are dropped.
    /// Call only after validation passed.
    /// </summary>
    public CardInput ToInput() =>
        new(Question.Trim(), Answer.Trim(), Type == CardType.MultipleChoice ? FilledWrongOptions() : []);

    /// <summary>The rules that involve more than one field (§6). Runs after the attribute rules above.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

        // An enum binds any number, also one that isn't a card type
        if (!Enum.IsDefined(Type))
        {
            yield return new(localizer["CardTypeInvalid"], [nameof(Type)]);
            yield break;
        }

        if (Type != CardType.MultipleChoice)
        {
            yield break;
        }

        // More fields than the form has: only possible by changing the request
        if (WrongOptions.Count > MaxWrongOptions)
        {
            yield return new(localizer["CardOptionsTooMany", MaxWrongOptions], [nameof(WrongOptions)]);
            yield break;
        }

        if (FilledWrongOptions().Count == 0)
        {
            yield return new(localizer["CardOptionsRequired"], [nameof(WrongOptions)]);
            yield break;
        }

        // Each error is put on its own field, so the form can mark the right one
        var answer = Answer.Trim();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < WrongOptions.Count; i++)
        {
            var option = WrongOptions[i]?.Trim();
            if (string.IsNullOrEmpty(option))
            {
                continue;
            }

            var field = $"{nameof(WrongOptions)}[{i}]";
            if (option.Length > CardOption.TextMaxLength)
            {
                yield return new(localizer["CardOptionTooLong", CardOption.TextMaxLength], [field]);
            }
            else if (string.Equals(option, answer, StringComparison.OrdinalIgnoreCase))
            {
                yield return new(localizer["CardOptionSameAsAnswer"], [field]);
            }
            else if (!seen.Add(option))
            {
                yield return new(localizer["CardOptionDuplicate"], [field]);
            }
        }
    }
}
