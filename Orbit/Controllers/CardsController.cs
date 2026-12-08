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

    // A missing card and someone else's card both give 404, so nobody can tell which ids exist (X1)
    [HttpGet]
    public async Task<IActionResult> EditAsync(int id, CancellationToken cancellationToken)
    {
        var card = await cardService.GetAsync(CurrentUserId, id, cancellationToken);
        return card is null ? NotFound() : View(CardFormViewModel.FromCard(card));
    }

    [HttpPost]
    public async Task<IActionResult> EditAsync(int id, CardFormViewModel model, CancellationToken cancellationToken)
    {
        var card = await cardService.GetAsync(CurrentUserId, id, cancellationToken);
        if (card is null)
        {
            return NotFound();
        }

        // The type can't change (R22) and the form doesn't send it, so take the stored one and validate again with it
        // (the option rules depend on the type). Never trust a type from the request
        model.Type = card.Type;
        ModelState.Clear();
        if (!TryValidateModel(model))
        {
            model.AddEmptyOptionFields();
            return View(model);
        }

        // False only if the card was deleted in the meantime
        var updated = await cardService.UpdateAsync(CurrentUserId, id, model.ToInput(), cancellationToken);
        return updated ? RedirectToAction("Index") : NotFound();
    }

    // The confirmation page (R22). GET only shows it: nothing is ever deleted by a GET (X3)
    [HttpGet]
    public async Task<IActionResult> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var card = await cardService.GetAsync(CurrentUserId, id, cancellationToken);
        return card is null ? NotFound() : View(new CardDeleteViewModel(card.Question, card.Answer));
    }

    // The GET and the POST take the same parameters, so C# needs two method names; [ActionName] keeps both "Delete".
    // Deletes the card with its options and answer history; a missing or foreign card is a 404 (X1)
    [HttpPost]
    [ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmedAsync(int id, CancellationToken cancellationToken)
    {
        var deleted = await cardService.DeleteAsync(CurrentUserId, id, cancellationToken);
        return deleted ? RedirectToAction("Index") : NotFound();
    }

    // From the login cookie, never from the request. [Authorize] guarantees a logged-in user, so it is always there
    private string CurrentUserId =>
        userManager.GetUserId(User) ?? throw new InvalidOperationException("A logged-in user has no user id.");
}
