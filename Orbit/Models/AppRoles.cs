namespace Orbit.Models;

/// <summary>The role names (M2). Use these constants, for example in <c>[Authorize(Roles = AppRoles.Admin)]</c>.</summary>
public static class AppRoles
{
    /// <summary>Every registered account. Own cards only.</summary>
    public const string User = "User";

    /// <summary>User management. An admin also has <see cref="User"/>, so removing Admin leaves a normal account.</summary>
    public const string Admin = "Admin";

    /// <summary>Temporary demo accounts (M16): can study, can't change cards or the account.</summary>
    public const string Trial = "Trial";
}
