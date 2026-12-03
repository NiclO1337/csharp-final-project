using Orbit.Services.Scheduling;

namespace Orbit.Tests.Services.Scheduling;

public class AnswerCheckerTests
{
    [Theory]
    [InlineData("the SUN!", "The sun")]               // R20 example: case and punctuation
    [InlineData("  the   sun  ", "the sun")]          // extra spaces
    [InlineData("the\tsun\n", "the sun")]             // tabs and line breaks
    [InlineData("\"the sun\"", "the sun")]            // straight quotes
    [InlineData("'the sun'.", "the sun")]
    [InlineData("the sun ?!", "the sun")]             // punctuation after a space
    [InlineData("...the sun", "the sun")]             // punctuation before
    [InlineData("the sun", "The sun.")]               // the expected answer is normalized too
    [InlineData("St. Louis", "St. Louis")]            // punctuation inside is kept
    [InlineData("Får", "får")]                        // case also works for å/ä/ö
    [InlineData("ÅÄÖ", "åäö")]
    [InlineData("får", "får")]                  // "a" + combining ring = "å" (§16 #49)
    [InlineData("”Stockholm”", "Stockholm")] // Swedish typographic quotes (§16 #50)
    [InlineData("‘the sun’", "the sun")]
    public void IsCorrectTyped_SameAnswerAfterNormalizing_ReturnsTrue(string answer, string expected)
    {
        Assert.True(AnswerChecker.IsCorrectTyped(answer, expected));
    }

    [Theory]
    [InlineData("Ofc the SUUUUN!", "the sun")]  // R20 example (S0 will handle this)
    [InlineData("far", "får")]                  // R20 example: å ≠ a
    [InlineData("ar", "år")]
    [InlineData("the moon", "the sun")]
    [InlineData("thesun", "the sun")]           // a missing space is a different answer
    [InlineData("St Louis", "St. Louis")]       // punctuation inside counts
    [InlineData("!!!", "the sun")]              // only punctuation
    [InlineData("the sun\uD800", "the sun")]    // broken Unicode never matches, and doesn't crash
    public void IsCorrectTyped_DifferentAnswer_ReturnsFalse(string answer, string expected)
    {
        Assert.False(AnswerChecker.IsCorrectTyped(answer, expected));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void IsCorrectTyped_EmptyAnswer_IsRejectedNotWrong(string? answer)
    {
        // R20: an empty answer is a validation error, not a wrong answer.
        // "!" on purpose: the test checks that a null coming from outside is rejected
        Assert.ThrowsAny<ArgumentException>(() => AnswerChecker.IsCorrectTyped(answer!, "the sun"));
    }

    [Fact]
    public void IsCorrectChoice_ChosenOptionIsAnswer_ReturnsTrue()
    {
        Assert.True(AnswerChecker.IsCorrectChoice("Paris", "Paris"));
    }

    [Theory]
    [InlineData("Lyon", "Paris")]
    [InlineData("Paris!", "Paris")]  // a wrong option may differ only by punctuation
    [InlineData("paris", "Paris")]
    public void IsCorrectChoice_OtherOption_ReturnsFalse(string chosen, string expected)
    {
        Assert.False(AnswerChecker.IsCorrectChoice(chosen, expected));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void IsCorrectChoice_NoOptionChosen_IsRejectedNotWrong(string? chosen)
    {
        // "!" on purpose: the test checks that a null coming from outside is rejected
        Assert.ThrowsAny<ArgumentException>(() => AnswerChecker.IsCorrectChoice(chosen!, "Paris"));
    }
}
