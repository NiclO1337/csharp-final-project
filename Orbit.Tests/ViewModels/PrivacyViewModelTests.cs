using Orbit.ViewModels;

namespace Orbit.Tests.ViewModels;

public class PrivacyViewModelTests
{
    [Fact]
    public void FromLifetimes_IdentityAndLanguageDefaults_AreShownInWords()
    {
        // 14 days is Identity's default login cookie; 365 days is our language cookie
        var model = PrivacyViewModel.FromLifetimes(TimeSpan.FromDays(14), TimeSpan.FromDays(365));

        Assert.Equal(new OrbitInterval(2, IntervalUnit.Week), model.LoginCookieLifetime);
        Assert.Equal(new OrbitInterval(1, IntervalUnit.Year), model.LanguageCookieLifetime);
    }

    [Fact]
    public void FromLifetimes_PartOfADay_ThrowsInsteadOfRounding()
    {
        // The page must never state a lifetime that differs from the real one
        Assert.Throws<ArgumentException>(
            () => PrivacyViewModel.FromLifetimes(TimeSpan.FromHours(36), TimeSpan.FromDays(365)));
    }
}
