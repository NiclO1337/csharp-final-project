namespace Orbit.Models;

/// <summary>Which study mode an answer was given in. Stored as an int.</summary>
public enum ReviewSource
{
    /// <summary>Today's mission (R12).</summary>
    Today = 0,

    /// <summary>A bonus round after the mission (R15).</summary>
    Extra = 1,

    /// <summary>Free practice with mastered cards; changes nothing (R16).</summary>
    Practice = 2,
}
