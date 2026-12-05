using System.Diagnostics.CodeAnalysis;

namespace Orbit;

/// <summary>The UI languages (M11). Each one except the default needs its own Resources/SharedResource.{culture}.resx.</summary>
public static class AppCultures
{
    public const string Default = "en";

    public static readonly IReadOnlyList<string> Supported = ["en", "sv"];

    /// <summary>How long the language cookie lasts after the flag is clicked (the privacy page shows this).</summary>
    public static readonly TimeSpan CookieLifetime = TimeSpan.FromDays(365);

    /// <summary>Exact match only: the culture comes from our own form, anything else is rejected.</summary>
    public static bool IsSupported([NotNullWhen(true)] string? culture) => culture is not null && Supported.Contains(culture);

    /// <summary>The language the flag button switches to.</summary>
    public static string SwitchTarget(string currentCulture) => currentCulture == "sv" ? "en" : "sv";

    /// <summary>The language's name in that language, as on the flag button: never translated.</summary>
    public static string NativeName(string culture) => culture switch
    {
        "en" => "English",
        "sv" => "Svenska",
        _ => throw new ArgumentOutOfRangeException(nameof(culture), culture, "Not a supported culture."),
    };
}
