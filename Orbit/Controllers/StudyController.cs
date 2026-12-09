using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Orbit.Options;
using Orbit.ViewModels;

namespace Orbit.Controllers;

/// <summary>
/// The study page (M6): <c>/Study?mode=today|extra|practice</c> (today when left out). The page is a shell: study.js
/// gets the rounds from the study API and posts the answers there (Controllers/Api/StudyApiController).
/// </summary>
[Authorize]
public class StudyController(IOptions<SchedulerOptions> schedulerOptions) : Controller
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
}
