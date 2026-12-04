namespace Orbit.Models;

/// <summary>How a card is answered. Stored as an int; can't change after the card is created (R22).</summary>
public enum CardType
{
    /// <summary>The user types the answer.</summary>
    TypedAnswer = 0,

    /// <summary>The user picks the answer among the card's options.</summary>
    MultipleChoice = 1,
}
