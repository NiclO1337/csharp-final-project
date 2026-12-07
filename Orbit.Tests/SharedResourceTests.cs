using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Orbit.Models;
using Orbit.Options;
using Orbit.ViewModels;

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

    // Keys that views build from data (not written out), so the compiler can't catch a typo in them
    [Fact]
    public void BuiltKeys_IntervalsOrbitNamesCardTypesAndNextVisits_AllExist()
    {
        var english = Texts(AppCultures.Default);
        var settings = new SchedulerOptions();
        new ConfigurationBuilder().AddJsonFile("appsettings.json").Build()
            .GetSection(SchedulerOptions.SectionName).Bind(settings);

        IEnumerable<string> intervalKeys =
            from unit in Enum.GetValues<IntervalUnit>()
            from count in new[] { 1, 2 }
            select new OrbitInterval(count, unit).ResourceKey;
        var orbitNameKeys = Enumerable.Range(0, settings.IntervalsInDays.Length).Select(box => $"OrbitName{box}");
        var cardTypeKeys = Enum.GetValues<CardType>().Select(type => $"CardType{type}");
        var nextVisitKeys = Enum.GetValues<NextVisitKind>().Select(kind => $"NextVisit{kind}");

        Assert.All(
            intervalKeys.Concat(orbitNameKeys).Concat(cardTypeKeys).Concat(nextVisitKeys),
            key => Assert.Contains(key, english.Keys));
    }

    // Validation attributes name their message by key (data annotations localization); a typo would show the raw key
    [Fact]
    public void ValidationMessages_EveryErrorMessageKeyOnViewModels_Exists()
    {
        var english = Texts(AppCultures.Default);

        var keys = typeof(SharedResource).Assembly.GetTypes()
            .Where(type => type.Namespace == "Orbit.ViewModels")
            .SelectMany(type => type.GetProperties())
            .SelectMany(property => property.GetCustomAttributes(typeof(ValidationAttribute), inherit: true).Cast<ValidationAttribute>())
            .Select(attribute => attribute.ErrorMessage)
            .OfType<string>()
            .ToList();

        Assert.NotEmpty(keys);
        Assert.All(keys, key => Assert.Contains(key, english.Keys));
    }
}
