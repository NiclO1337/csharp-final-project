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

    // The badge texts in the resources (§16 #81): English leaves 85 − 38 = 47 characters for the question, Swedish 85 − 34 = 51
    private const string EnglishBadge = "“{0}” became a star in your Constellation";
    private const string SwedishBadge = "”{0}” blev en stjärna i din stjärnbild";

    private const string LongQuestion =
        "Which German psychologist measured how fast he forgot nonsense syllables in the 1880s? (surname)";

    [Theory]
    [InlineData("What is the capital of Norway?")]
    [InlineData("This question is exactly forty-seven characters")]
    public void NewStarQuestion_FitsInEnglish_IsUnchanged(string question)
    {
        Assert.Equal(question, MissionCompleteViewModel.NewStarQuestion(question, EnglishBadge));
    }

    [Fact]
    public void NewStarQuestion_OneCharacterTooLong_IsCut()
    {
        var question = "This question is exactly forty-eight characters!";

        Assert.Equal("This question is exactly forty-eight…", MissionCompleteViewModel.NewStarQuestion(question, EnglishBadge));
    }

    // The cut falls between "he" and "forgot": whole words only, then "…"
    [Fact]
    public void NewStarQuestion_TooLong_IsCutAtLastWholeWord()
    {
        Assert.Equal(
            "Which German psychologist measured how fast he…",
            MissionCompleteViewModel.NewStarQuestion(LongQuestion, EnglishBadge));
    }

    [Theory]
    [InlineData(EnglishBadge)]
    [InlineData(SwedishBadge)]
    public void NewStarQuestion_TooLong_BadgeIsAtMost85Characters(string badge)
    {
        var shortened = MissionCompleteViewModel.NewStarQuestion(LongQuestion, badge);

        Assert.InRange(string.Format(badge, shortened).Length, 1, MissionCompleteViewModel.NewStarBadgeMaxLength);
    }

    [Fact]
    public void NewStarQuestion_NoSpaces_IsCutInsideTheWord()
    {
        var question = new string('x', 100);

        Assert.Equal(new string('x', 46) + "…", MissionCompleteViewModel.NewStarQuestion(question, EnglishBadge));
    }

    // An emoji is two chars in C#; cutting between them would leave a broken character
    [Fact]
    public void NewStarQuestion_CutInsideEmoji_KeepsTheEmojiWholeOrDropsIt()
    {
        var question = new string('x', 45) + "😀" + new string('x', 20);

        Assert.Equal(new string('x', 45) + "…", MissionCompleteViewModel.NewStarQuestion(question, EnglishBadge));
    }

    [Fact]
    public void NewStarQuestion_CutAfterComma_LeavesNoCommaBeforeEllipsis()
    {
        var question = new string('a', 44) + ", " + new string('b', 20);

        Assert.Equal(new string('a', 44) + "…", MissionCompleteViewModel.NewStarQuestion(question, EnglishBadge));
    }

    [Fact]
    public void NewStarQuestion_BadgeTextLeavesNoRoom_Throws()
    {
        var badge = new string('x', 90) + "{0}";

        Assert.Throws<ArgumentException>(() => MissionCompleteViewModel.NewStarQuestion("Question?", badge));
    }
}
