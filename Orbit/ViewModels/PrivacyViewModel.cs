namespace Orbit.ViewModels;

/// <summary>
/// The cookie lifetimes the privacy page states, taken from the real settings, so the page can never promise
/// something the app doesn't do.
/// </summary>
public sealed record PrivacyViewModel(OrbitInterval LoginCookieLifetime, OrbitInterval LanguageCookieLifetime)
{
    public static PrivacyViewModel FromLifetimes(TimeSpan loginCookie, TimeSpan languageCookie) => new(
        OrbitInterval.FromDays(WholeDays(loginCookie)),
        OrbitInterval.FromDays(WholeDays(languageCookie)));

    private static int WholeDays(TimeSpan lifetime) =>
        lifetime.Ticks % TimeSpan.TicksPerDay == 0
            ? (int)lifetime.TotalDays
            : throw new ArgumentException($"A cookie lifetime of {lifetime} is not a whole number of days.", nameof(lifetime));
}
