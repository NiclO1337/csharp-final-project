using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Orbit.Models;
using Orbit.Options;
using Orbit.Services;
using Orbit.ViewModels;

namespace Orbit.Controllers;

/// <summary>The user's own cards (M3). Every action works on the logged-in user's cards only (X1).</summary>
[Authorize]
public class CardsController(
    CardService cardService, UserManager<IdentityUser> userManager, IClock clock, IOptions<SchedulerOptions> schedulerOptions)
    : Controller
{
    // "/Cards": MVC drops the Async suffix from action names, so this is the "Index" action (links use asp-action="Index").
    // A search longer than any question or answer can't match anything; refusing it keeps junk out of the query
    public async Task<IActionResult> IndexAsync(
        [StringLength(Card.QuestionMaxLength)] string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        // A too-long search or a page that isn't a number
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var cards = await cardService.ListAsync(CurrentUserId, search, page, cancellationToken);
        return View(CardListViewModel.From(cards, search, clock.Today, schedulerOptions.Value));
    }

    [HttpGet]
    public IActionResult Create() => View(CardFormViewModel.Empty());

    // Same action name as above ("Create", the suffix is dropped): GET shows the form, POST saves it.
    // The antiforgery token is checked by the global filter (X3)
    [HttpPost]
    public async Task<IActionResult> CreateAsync(CardFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            model.AddEmptyOptionFields();
            return View(model);
        }

        await cardService.CreateAsync(CurrentUserId, model.Type, model.ToInput(), cancellationToken);
        // "Index", not nameof(IndexAsync): the action's name has no Async suffix
        return RedirectToAction("Index");
    }

    // From the login cookie, never from the request. [Authorize] guarantees a logged-in user, so it is always there
    private string CurrentUserId =>
        userManager.GetUserId(User) ?? throw new InvalidOperationException("A logged-in user has no user id.");
}
