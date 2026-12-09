using System.Text.Json.Serialization;
using Orbit.Models;
using Orbit.Services;

namespace Orbit.ViewModels;

/// <summary>
/// One card in a round, as the study page gets it. Never the answer on its own (X4): a typed card has no options,
/// and a multiple-choice card has the answer mixed in among the wrong options, in a random order.
/// </summary>
/// <param name="Type">Written as "TypedAnswer" or "MultipleChoice" in the JSON.</param>
/// <param name="Orbit">The card's orbit (0–5) before the answer: the study page shows it and compares it with the orbit
/// after the answer to choose its feedback sentence.</param>
/// <param name="Options">Empty for typed answers.</param>
public sealed record StudyCardResponse(
    int Id,
    [property: JsonConverter(typeof(JsonStringEnumConverter<CardType>))] CardType Type,
    int Orbit,
    string Question,
    IReadOnlyList<string> Options)
{
    public static StudyCardResponse From(Card card, IRandomSource random) =>
        new(
            card.Id,
            card.Type,
            card.Box,
            card.Question,
            card.Type == CardType.MultipleChoice
                ? random.Shuffle([card.Answer, .. card.Options.Select(option => option.Text)])
                : []);
}
