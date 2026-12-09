namespace Orbit.ViewModels;

/// <summary>The study modes the API accepts (§6, "Mode (API)"): exactly these lowercase words, anything else is 400.</summary>
public static class StudyModes
{
    /// <summary>Today's mission (R12).</summary>
    public const string Today = "today";

    /// <summary>A bonus round after the mission (R15).</summary>
    public const string Extra = "extra";

    /// <summary>Free practice with mastered cards (R16).</summary>
    public const string Practice = "practice";
}
