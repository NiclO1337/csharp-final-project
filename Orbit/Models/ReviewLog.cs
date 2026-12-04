namespace Orbit.Models;

/// <summary>
/// One answer to one card (§6). Has no <c>UserId</c>: the owner is found through the card,
/// which avoids SQL Server's "multiple cascade paths" error.
/// </summary>
public class ReviewLog
{
    public int Id { get; set; }

    public int CardId { get; set; }

    /// <summary>UTC.</summary>
    public DateTime AnsweredAt { get; set; }

    /// <summary>The app day the answer counted for. A snapshot, never recalculated.</summary>
    public DateOnly AppDate { get; set; }

    public bool WasCorrect { get; set; }

    public int BoxBefore { get; set; }

    public int BoxAfter { get; set; }

    public ReviewSource Source { get; set; }
}
