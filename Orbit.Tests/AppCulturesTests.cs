namespace Orbit.Tests;

public class AppCulturesTests
{
    [Theory]
    [InlineData("en", true)]
    [InlineData("sv", true)]
    [InlineData("SV", false)]
    [InlineData("sv-SE", false)]
    [InlineData("de", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsSupported_Culture_OnlyExactSupportedCultures(string? culture, bool expected)
    {
        Assert.Equal(expected, AppCultures.IsSupported(culture));
    }

    [Theory]
    [InlineData("en", "sv")]
    [InlineData("sv", "en")]
    public void SwitchTarget_CurrentCulture_ReturnsTheOtherLanguage(string current, string expected)
    {
        Assert.Equal(expected, AppCultures.SwitchTarget(current));
    }

    [Theory]
    [InlineData("en", "English")]
    [InlineData("sv", "Svenska")]
    public void NativeName_SupportedCulture_ReturnsNameInThatLanguage(string culture, string expected)
    {
        Assert.Equal(expected, AppCultures.NativeName(culture));
    }
}
