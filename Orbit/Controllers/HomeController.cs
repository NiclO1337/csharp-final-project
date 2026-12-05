using System.Diagnostics;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Orbit.Models;
using Orbit.Options;
using Orbit.ViewModels;

namespace Orbit.Controllers;

public class HomeController(
    IOptions<SchedulerOptions> schedulerOptions, IOptionsMonitor<CookieAuthenticationOptions> cookieOptions) : Controller
{
    // TODO (step 30): send logged-in users to the dashboard instead
    public IActionResult Index()
    {
        return View(LandingViewModel.FromSettings(schedulerOptions.Value));
    }

    // The text is a localized view: Privacy.cshtml (English) and Privacy.sv.cshtml (Swedish)
    public IActionResult Privacy()
    {
        var loginCookie = cookieOptions.Get(IdentityConstants.ApplicationScheme).ExpireTimeSpan;
        return View(PrivacyViewModel.FromLifetimes(loginCookie, AppCultures.CookieLifetime));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
