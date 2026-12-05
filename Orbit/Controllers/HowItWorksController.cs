using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Orbit.Options;
using Orbit.Services.Scheduling;
using Orbit.ViewModels;

namespace Orbit.Controllers;

/// <summary>The public info page (M9). The text is a localized view: Index.cshtml (English) and Index.sv.cshtml (Swedish).</summary>
public class HowItWorksController(
    IOptions<SchedulerOptions> schedulerOptions, IOptions<TimeOptions> timeOptions, DailyGoalCalculator goalCalculator) : Controller
{
    public IActionResult Index() =>
        View(HowItWorksViewModel.FromSettings(schedulerOptions.Value, timeOptions.Value, goalCalculator));
}
