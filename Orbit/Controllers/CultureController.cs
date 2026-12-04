using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace Orbit.Controllers;

/// <summary>The flag button: saves the chosen language in a cookie and goes back to the same page.</summary>
public class CultureController : Controller
{
    private static readonly TimeSpan _cookieLifetime = TimeSpan.FromDays(365);

    // POST only, antiforgery checked by the global filter (X3)
    [HttpPost]
    public IActionResult Set(string? culture, string? returnUrl)
    {
        if (!AppCultures.IsSupported(culture))
        {
            return BadRequest();
        }

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions
            {
                MaxAge = _cookieLifetime,
                HttpOnly = true,                 // only the server reads it
                Secure = true,
                SameSite = SameSiteMode.Lax,
                IsEssential = true,              // a setting the user asked for: no consent needed (privacy page lists it)
            });

        // Only back to a page on this site (X8). LocalRedirect alone would throw (500) on a foreign URL
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/"));
    }
}
