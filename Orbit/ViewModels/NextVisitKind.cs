namespace Orbit.ViewModels;

/// <summary>The kinds of <see cref="NextVisit"/>. Each has a text "NextVisit{Kind}" in the resources.</summary>
public enum NextVisitKind
{
    WaitingRoom,
    Today,
    Tomorrow,
    InDays,
}
