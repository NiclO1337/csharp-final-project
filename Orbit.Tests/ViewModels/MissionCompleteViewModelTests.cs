using Orbit.Options;
using Orbit.Services;
using Orbit.ViewModels;

namespace Orbit.Tests.ViewModels;

public class MissionCompleteViewModelTests
{
    private static MissionCompleteViewModel From(int answered = 15, int movedOut = 9) =>
        MissionCompleteViewModel.From(
            new DaySummary(
                new DateOnly(2026, 12, 10),
                new StudyProgress(Goal: 15, AnsweredToday: 15, Remaining: 0),
                answered,
                movedOut,
                NewStars: [],
                HasLeftovers: false,
                HasBonusCards: true,
                HasStars: true),
            new SchedulerOptions { RoundSize = 5, PracticeRoundSize = 10 },
            new TimeOptions { TimeZoneId = "Europe/Stockholm", DayStartHour = 4 });

    // The numbers the choices mention come from the settings (R12, R16, the app day's start)
    [Fact]
    public void From_Settings_TakesTheNumbersTheChoicesMention()
    {
        var model = From();

        Assert.Equal(5, model.BonusRoundSize);
        Assert.Equal(10, model.PracticeRoundSize);
        Assert.Equal(new TimeOnly(4, 0), model.NextMissionAt);
    }

    [Theory]
    [InlineData(0, "MissionNothingDue")]
    [InlineData(1, "MissionAnsweredOne")]
    [InlineData(15, "MissionAnsweredMany")]
    public void AnsweredResourceKey_Count_PicksSentence(int answered, string expectedKey)
    {
        Assert.Equal(expectedKey, From(answered: answered).AnsweredResourceKey);
    }

    // Positive only (R18): when nothing moved out, the sentence is left out instead of saying "0"
    [Theory]
    [InlineData(0, null)]
    [InlineData(1, "MissionMovedOutOne")]
    [InlineData(9, "MissionMovedOutMany")]
    public void MovedOutResourceKey_Count_PicksSentenceOrNone(int movedOut, string? expectedKey)
    {
        Assert.Equal(expectedKey, From(movedOut: movedOut).MovedOutResourceKey);
    }
}
