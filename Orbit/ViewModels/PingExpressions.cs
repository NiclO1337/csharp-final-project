namespace Orbit.ViewModels;

/// <summary>
/// Ping's three expressions (§8), the model of the <c>_Ping</c> partial. The value is written to the SVG's
/// <c>data-expression</c> attribute, which the CSS uses to show the matching face (and study.js changes).
/// </summary>
public static class PingExpressions
{
    /// <summary>Happy <c>^ ^</c> eyes: the logo, and after a right answer.</summary>
    public const string Happy = "happy";

    /// <summary>Calm dot eyes: after a wrong answer.</summary>
    public const string Encouraging = "encouraging";

    /// <summary>Star eyes and gold sparkles: a new star, Mission complete.</summary>
    public const string Celebrating = "celebrating";
}
