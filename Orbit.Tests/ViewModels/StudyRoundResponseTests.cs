using Orbit.Services;
using Orbit.Services.Scheduling;
using Orbit.ViewModels;

namespace Orbit.Tests.ViewModels;

public class StudyRoundResponseTests
{
    private static readonly StudyProgress _progress = new(Goal: 15, AnsweredToday: 3, Remaining: 12);

    // R12: back after 3 answers → "Round 1 · card 4 of 5"
    [Fact]
    public void From_TodaysRound_WritesWhereTheRoundIsInTheMission()
    {
        var round = new StudyRound([], _progress, new RoundPosition(RoundNumber: 1, CardNumber: 4, RoundSize: 5));

        var response = StudyRoundResponse.From(round, new FixedRandomSource(0.5));

        Assert.Equal(1, response.RoundNumber);
        Assert.Equal(4, response.FirstCardNumber);
        Assert.Equal(5, response.RoundSize);
    }

    // Bonus rounds have no fixed size, so no round number (it would restart at 1 after every visit)
    [Fact]
    public void From_BonusRound_HasNoRoundNumber()
    {
        var response = StudyRoundResponse.From(new StudyRound([], _progress), new FixedRandomSource(0.5));

        Assert.Null(response.RoundNumber);
        Assert.Null(response.FirstCardNumber);
        Assert.Null(response.RoundSize);
    }

    [Fact]
    public void FromPractice_Cards_HasNoProgressAndNoRoundNumber()
    {
        var response = StudyRoundResponse.FromPractice([], new FixedRandomSource(0.5));

        Assert.Null(response.Progress);
        Assert.Null(response.RoundNumber);
    }
}
