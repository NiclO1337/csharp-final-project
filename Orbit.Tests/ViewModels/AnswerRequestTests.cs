using System.ComponentModel.DataAnnotations;
using Orbit.ViewModels;

namespace Orbit.Tests.ViewModels;

// The same attribute checks [ApiController] runs before the action; a failure becomes 400
public class AnswerRequestTests
{
    private static bool IsValid(AnswerRequest request) =>
        Validator.TryValidateObject(request, new ValidationContext(request), validationResults: null, validateAllProperties: true);

    [Theory]
    [InlineData(StudyModes.Today)]
    [InlineData(StudyModes.Extra)]
    [InlineData(StudyModes.Practice)]
    public void Validate_KnownModeAndAnswer_Succeeds(string mode)
    {
        Assert.True(IsValid(new AnswerRequest { CardId = 1, Mode = mode, Answer = "Mars" }));
    }

    // R20 + §6: an empty answer is refused, never counted as wrong; at most 300 characters
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_EmptyAnswer_Fails(string answer)
    {
        Assert.False(IsValid(new AnswerRequest { CardId = 1, Mode = StudyModes.Today, Answer = answer }));
    }

    [Theory]
    [InlineData(300, true)]
    [InlineData(301, false)]
    public void Validate_AnswerLength_AllowsUpToMaximum(int length, bool expectedValid)
    {
        var request = new AnswerRequest { CardId = 1, Mode = StudyModes.Today, Answer = new string('a', length) };

        Assert.Equal(expectedValid, IsValid(request));
    }

    // §6: exactly today, extra or practice
    [Theory]
    [InlineData("")]
    [InlineData("Today")]
    [InlineData("bonus")]
    [InlineData("0")]
    public void Validate_UnknownMode_Fails(string mode)
    {
        Assert.False(IsValid(new AnswerRequest { CardId = 1, Mode = mode, Answer = "Mars" }));
    }
}
