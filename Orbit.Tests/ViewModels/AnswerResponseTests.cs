using System.Text.Json;
using Orbit.Services;
using Orbit.ViewModels;

namespace Orbit.Tests.ViewModels;

public class AnswerResponseTests
{
    [Fact]
    public void From_Answered_CopiesVerdictScheduleAndProgress()
    {
        var progress = new StudyProgress(Goal: 10, AnsweredToday: 4, Remaining: 6);
        var answered = new AnswerOutcome.Answered(
            IsCorrect: true, CorrectAnswer: "Mars", Box: 3, NextReviewDate: new DateOnly(2026, 12, 23), IsMastered: false, progress);

        var response = AnswerResponse.From(answered);

        Assert.Equal(
            new AnswerResponse(true, "Mars", Orbit: 3, new DateOnly(2026, 12, 23), NewlyMastered: false, progress),
            response);
    }

    // R3: the study page celebrates a new star when it reads "newlyMastered": true
    [Fact]
    public void From_AnsweredIntoConstellation_WritesNewlyMasteredInJson()
    {
        var answered = new AnswerOutcome.Answered(
            IsCorrect: true, CorrectAnswer: "Mars", Box: 5, NextReviewDate: null, IsMastered: true,
            new StudyProgress(Goal: 10, AnsweredToday: 1, Remaining: 9));

        var json = JsonSerializer.Serialize(AnswerResponse.From(answered), JsonSerializerOptions.Web);

        using var document = JsonDocument.Parse(json);
        Assert.True(document.RootElement.GetProperty("newlyMastered").GetBoolean());
    }

    // R16: practice changes nothing, so there is no orbit, date, new star or mission progress to report
    [Fact]
    public void From_Practiced_HasOnlyVerdictAndCorrectAnswer()
    {
        var response = AnswerResponse.From(new AnswerOutcome.Practiced(IsCorrect: false, CorrectAnswer: "Mars"));

        Assert.Equal(
            new AnswerResponse(false, "Mars", Orbit: null, NextReviewDate: null, NewlyMastered: false, Progress: null),
            response);
    }
}
