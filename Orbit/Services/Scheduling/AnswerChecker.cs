using System.Text;

namespace Orbit.Services.Scheduling;

/// <summary>R20: decides whether an answer is correct. Pure.</summary>
public static class AnswerChecker
{
    // Ignored at the start and end of an answer: R20's punctuation, the typographic quotes that
    // phone keyboards insert (§16 #50), and the space left between them and the words
    private static readonly char[] _ignoredAtEdges =
    [
        '.', ',', '!', '?', ';', ':', '"', '\'',
        '“', '”', // “ ”
        '‘', '’', // ‘ ’
        ' ',
    ];

    /// <summary>
    /// A typed answer is correct when it matches the expected answer after normalizing both:
    /// spaces, letter case and punctuation around the answer don't matter; letters with
    /// diacritics do (å ≠ a).
    /// </summary>
    /// <exception cref="ArgumentException">The answer is empty. Callers reject it before checking (R20).</exception>
    public static bool IsCorrectTyped(string answer, string expectedAnswer)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(answer);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedAnswer);

        return string.Equals(Normalize(answer), Normalize(expectedAnswer), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// A multiple-choice answer is correct when the chosen option is exactly the expected answer.
    /// No normalizing: a wrong option may differ from the answer only by punctuation ("Paris!").
    /// </summary>
    /// <exception cref="ArgumentException">No option was chosen. Callers reject it before checking (R20).</exception>
    public static bool IsCorrectChoice(string chosenOption, string expectedAnswer)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(chosenOption);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedAnswer);

        return string.Equals(chosenOption, expectedAnswer, StringComparison.Ordinal);
    }

    private static string Normalize(string text)
    {
        // Split on any whitespace (spaces, tabs, line breaks) and join with single spaces
        var singleSpaced = string.Join(' ', ToComposedForm(text).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        return singleSpaced.Trim(_ignoredAtEdges);
    }

    /// <summary>
    /// "å" can arrive as one character or as "a" + a combining ring (§16 #49). Composing makes both
    /// the same. Text with broken Unicode can't be composed; it is compared as it is and never matches.
    /// </summary>
    private static string ToComposedForm(string text)
    {
        try
        {
            return text.Normalize(NormalizationForm.FormC);
        }
        catch (ArgumentException)
        {
            return text;
        }
    }
}
