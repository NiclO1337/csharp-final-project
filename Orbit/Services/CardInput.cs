namespace Orbit.Services;

/// <summary>
/// The text of a card as the user wrote it, for create and edit. Already validated by the form's
/// view model (§6 "Validation", step 23). Holds no owner, orbit or dates: those never come from a request (X4, X13).
/// </summary>
/// <param name="WrongOptions">The wrong options of a multiple-choice card, in display order. Empty for typed answers.</param>
public sealed record CardInput(string Question, string Answer, IReadOnlyList<string> WrongOptions);
