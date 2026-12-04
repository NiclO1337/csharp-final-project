using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Orbit.Models;
using Orbit.Options;
using Orbit.ViewModels;

namespace Orbit.Controllers;

public class HomeController(IOptions<SchedulerOptions> schedulerOptions) : Controller
{
    // TODO (step 30): send logged-in users to the dashboard instead
    public IActionResult Index()
    {
        return View(LandingViewModel.FromSettings(schedulerOptions.Value));
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
