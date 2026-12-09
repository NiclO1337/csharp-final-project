using System.Text.Json;
using Orbit.Models;
using Orbit.ViewModels;

namespace Orbit.Tests.ViewModels;

public class StudyCardResponseTests
{
    private static Card NewCard(CardType type, params string[] wrongOptions)
    {
        var card = new Card
        {
            Id = 7,
            UserId = "user-a",
            Type = type,
            Question = "Which planet is red?",
            Answer = "Mars",
        };
        foreach (var option in wrongOptions)
        {
            card.Options.Add(new CardOption { Text = option });
        }

        return card;
    }

    // The JSON the browser receives, written the way ASP.NET Core writes it (camelCase)
    private static string Json(StudyCardResponse response) => JsonSerializer.Serialize(response, JsonSerializerOptions.Web);

    // X4: the round must not give the answer away
    [Fact]
    public void From_TypedCard_SendsNoOptionsAndNoAnswer()
    {
        var response = StudyCardResponse.From(NewCard(CardType.TypedAnswer), new FixedRandomSource(0.5));

        Assert.Empty(response.Options);
        Assert.DoesNotContain("Mars", Json(response));
    }

    // 0.999 keeps the order (see RandomSourceExtensionsTests): the answer first, then the wrong options
    [Fact]
    public void From_MultipleChoiceCard_MixesAnswerIntoOptions()
    {
        var response = StudyCardResponse.From(
            NewCard(CardType.MultipleChoice, "Venus", "Jupiter"), new FixedRandomSource(0.999));

        Assert.Equal(["Mars", "Venus", "Jupiter"], response.Options);
    }

    // 0 → [a, b, c] becomes [b, c, a]: the answer isn't always first
    [Fact]
    public void From_MultipleChoiceCard_ShufflesOptionsWithRandomSource()
    {
        var response = StudyCardResponse.From(
            NewCard(CardType.MultipleChoice, "Venus", "Jupiter"), new FixedRandomSource(0));

        Assert.Equal(["Venus", "Jupiter", "Mars"], response.Options);
    }

    [Fact]
    public void From_Card_WritesOnlyTheFieldsTheStudyPageNeeds()
    {
        var json = Json(StudyCardResponse.From(NewCard(CardType.MultipleChoice, "Venus"), new FixedRandomSource(0.5)));

        using var document = JsonDocument.Parse(json);
        Assert.Equal(
            ["id", "type", "orbit", "question", "options"],
            document.RootElement.EnumerateObject().Select(property => property.Name));
        Assert.Equal("MultipleChoice", document.RootElement.GetProperty("type").GetString());
    }
}
