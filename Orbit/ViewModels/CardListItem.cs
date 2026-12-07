using Orbit.Models;

namespace Orbit.ViewModels;

/// <summary>One row of the card list. Only what the list shows: no answer, no options.</summary>
/// <param name="Box">The orbit, 0–5. Shown only when the card has left the waiting room.</param>
public sealed record CardListItem(int Id, string Question, CardType Type, int Box, NextVisit NextVisit)
{
    public bool IsWaiting => NextVisit.Kind == NextVisitKind.WaitingRoom;
}
