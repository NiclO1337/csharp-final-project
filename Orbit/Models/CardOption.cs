namespace Orbit.Models;

/// <summary>A wrong option of a multiple-choice card. The correct option is <see cref="Card.Answer"/>.</summary>
public class CardOption
{
    public const int TextMaxLength = 150;

    public int Id { get; set; }

    public int CardId { get; set; }

    public required string Text { get; set; }

    public int SortOrder { get; set; }
}
