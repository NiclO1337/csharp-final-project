using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Orbit.Tests;

// Reads the texts through the same localizer the app uses, so a wrong file name or path also fails here
public class SharedResourceTests
{
    private static Dictionary<string, string> Texts(string culture)
    {
        var factory = new ResourceManagerStringLocalizerFactory(
            Microsoft.Extensions.Options.Options.Create(new LocalizationOptions { ResourcesPath = SharedResource.ResourcesPath }),
            NullLoggerFactory.Instance);
        var localizer = factory.Create(typeof(SharedResource));

        var previous = CultureInfo.CurrentUICulture;
        try
        {
            // The English texts are the neutral (default) file
            CultureInfo.CurrentUICulture = culture == AppCultures.Default ? CultureInfo.InvariantCulture : new CultureInfo(culture);
            return localizer.GetAllStrings(includeParentCultures: false)
                .ToDictionary(text => text.Name, text => text.Value);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void English_Texts_ExistAndAreNotEmpty()
    {
        var english = Texts(AppCultures.Default);

        Assert.NotEmpty(english);
        Assert.All(english, text => Assert.False(string.IsNullOrWhiteSpace(text.Value), text.Key));
    }

    public static TheoryData<string> TranslatedCultures =>
        [.. AppCultures.Supported.Where(culture => culture != AppCultures.Default)];

    [Theory]
    [MemberData(nameof(TranslatedCultures))]
    public void Translation_EveryEnglishText_HasANonEmptyTranslationAndNoExtras(string culture)
    {
        var english = Texts(AppCultures.Default);
        var translated = Texts(culture);

        Assert.Equal(english.Keys.Order(), translated.Keys.Order());
        Assert.All(translated, text => Assert.False(string.IsNullOrWhiteSpace(text.Value), text.Key));
    }
}
