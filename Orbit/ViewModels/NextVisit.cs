namespace Orbit.ViewModels;

/// <summary>
/// When a card comes back, in the words the card list uses: "When there is room", "Today", "Tomorrow" or
/// "In 5 days". An overdue card says "Today", so no backlog is ever shown (no-stress rule, R14).
/// </summary>
/// <param name="Days">Days from today. Only meaningful for <see cref="NextVisitKind.InDays"/>.</param>
public sealed record NextVisit(NextVisitKind Kind, int Days = 0)
{
    /// <param name="nextReviewDate">The card's due date; null = in the waiting room (R10).</param>
    /// <param name="today">The current app day.</param>
    public static NextVisit From(DateOnly? nextReviewDate, DateOnly today)
    {
        if (nextReviewDate is not { } due)
        {
            return new(NextVisitKind.WaitingRoom);
        }

        var days = due.DayNumber - today.DayNumber;
        return days switch
        {
            <= 0 => new(NextVisitKind.Today),
            1 => new(NextVisitKind.Tomorrow),
            _ => new(NextVisitKind.InDays, days),
        };
    }
}
