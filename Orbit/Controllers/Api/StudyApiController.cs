using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Orbit.Services;
using Orbit.ViewModels;

namespace Orbit.Controllers.Api;

/// <summary>
/// The JSON endpoints the study page calls with <c>fetch()</c> (M6). Thin: the rules live in <see cref="StudyService"/>.
/// [ApiController] answers invalid input with 400 by itself, and (since .NET 10) answers a request without a login
/// with 401 instead of redirecting to the login page.
/// </summary>
[ApiController]
[Route("api/study")]
[Authorize]
public sealed class StudyApiController(
    StudyService studyService, UserManager<IdentityUser> userManager, IRandomSource random) : ControllerBase
{
    /// <summary>
    /// <c>GET /api/study/round?mode=today|extra|practice</c>: the next round. Today's round is empty when the mission
    /// is complete (the progress says so). A bonus round before the mission is complete → 409 (§16 #67).
    /// </summary>
    [HttpGet("round")]
    public async Task<ActionResult<StudyRoundResponse>> GetRoundAsync(
        [Required, AllowedValues(StudyModes.Today, StudyModes.Extra, StudyModes.Practice, ErrorMessage = "StudyModeUnknown")]
        string mode,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        switch (mode)
        {
            case StudyModes.Today:
                return StudyRoundResponse.From(await studyService.GetTodayRoundAsync(userId, cancellationToken), random);

            case StudyModes.Extra:
                var round = await studyService.GetExtraRoundAsync(userId, cancellationToken);
                return round.Progress.IsMissionComplete ? StudyRoundResponse.From(round, random) : Conflict();

            case StudyModes.Practice:
                var cards = await studyService.GetPracticeRoundAsync(userId, cancellationToken);
                return StudyRoundResponse.FromPractice(cards, random);

            default:
                throw new UnreachableException($"[AllowedValues] already refused the mode '{mode}' with 400.");
        }
    }

    /// <summary>
    /// <c>POST /api/study/answer</c> with <c>{ cardId, mode, answer }</c> and the antiforgery token in the
    /// <c>RequestVerificationToken</c> header (X3). 404: missing, someone else's or not answerable in this mode (X1).
    /// 409: the mission state doesn't fit the mode, or the card was already answered (double submit, §16 #66).
    /// </summary>
    [HttpPost("answer")]
    // Explicit, not only the global filter: Microsoft recommends that filter for non-API controllers
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<AnswerResponse>> AnswerAsync(AnswerRequest request, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        var outcome = request.Mode switch
        {
            StudyModes.Today => await studyService.SubmitTodayAnswerAsync(userId, request.CardId, request.Answer, cancellationToken),
            StudyModes.Extra => await studyService.SubmitExtraAnswerAsync(userId, request.CardId, request.Answer, cancellationToken),
            StudyModes.Practice => await studyService.SubmitPracticeAnswerAsync(userId, request.CardId, request.Answer, cancellationToken),
            _ => throw new UnreachableException($"[AllowedValues] already refused the mode '{request.Mode}' with 400."),
        };

        // AnswerOutcome is closed (C# 15): every case is handled, so no default arm is needed, and adding a case
        // gives a compiler warning here until it is handled
        return outcome switch
        {
            AnswerOutcome.Answered answered => AnswerResponse.From(answered),
            AnswerOutcome.Practiced practiced => AnswerResponse.From(practiced),
            AnswerOutcome.CardNotFound => NotFound(),
            AnswerOutcome.MissionComplete or AnswerOutcome.MissionNotComplete or AnswerOutcome.AlreadyAnswered => Conflict(),
        };
    }

    private string CurrentUserId =>
        userManager.GetUserId(User) ?? throw new InvalidOperationException("A logged-in user has no user id.");
}
