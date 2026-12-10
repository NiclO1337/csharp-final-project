using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Orbit.Options;
using Orbit.Services;
using Orbit.ViewModels;

namespace Orbit.Controllers;

/// <summary>
/// The study page (M6): <c>/Study?mode=today|extra|practice</c> (today when left out). The page is a shell: study.js
/// gets the rounds from the study API and posts the answers there (Controllers/Api/StudyApiController).
/// <c>/Study/Complete</c> is the "Mission complete" page, rendered here from today's summary.
/// </summary>
[Authorize]
public class StudyController(
    StudyService studyService,
    UserManager<IdentityUser> userManager,
    IOptions<SchedulerOptions> schedulerOptions,
    IOptions<TimeOptions> timeOptions) : Controller
{
    public IActionResult Index(
        [AllowedValues(StudyModes.Today, StudyModes.Extra, StudyModes.Practice, ErrorMessage = "StudyModeUnknown")]
        string mode = StudyModes.Today)
    {
        // An unknown mode (a typed or changed address)
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        return View(StudyPageViewModel.From(mode, schedulerOptions.Value));
    }

    // "/Study/Complete": the Async suffix is dropped from the action name
    public async Task<IActionResult> CompleteAsync(CancellationToken cancellationToken)
    {
        var summary = await studyService.GetDaySummaryAsync(CurrentUserId, cancellationToken);

        // Opened too early (a bookmark, the back button): the mission isn't done yet, so back to it
        if (!summary.Progress.IsMissionComplete)
        {
            return RedirectToAction("Index");
        }

        return View("Complete", MissionCompleteViewModel.From(summary, schedulerOptions.Value, timeOptions.Value));
    }

    private string CurrentUserId =>
        userManager.GetUserId(User) ?? throw new InvalidOperationException("A logged-in user has no user id.");
}
