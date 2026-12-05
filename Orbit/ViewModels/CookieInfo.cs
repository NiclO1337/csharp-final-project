namespace Orbit.ViewModels;

/// <summary>One row of the privacy page's cookie list: the cookie's name and two texts in the page's language.</summary>
public sealed record CookieInfo(string Name, string Purpose, string Lifetime);
