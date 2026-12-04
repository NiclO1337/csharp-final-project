using Microsoft.AspNetCore.Identity;

namespace Orbit.Data;

public static class UserManagerExtensions
{
    /// <summary>
    /// Creates the user and gives them the roles. Identity saves these in two steps, so if the roles
    /// can't be added, the new user is deleted again: there is never an account without a role.
    /// </summary>
    public static async Task<IdentityResult> CreateWithRolesAsync(
        this UserManager<IdentityUser> userManager, IdentityUser user, string password, IEnumerable<string> roles)
    {
        var created = await userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            return created;
        }

        var rolesAdded = await userManager.AddToRolesAsync(user, roles);
        if (rolesAdded.Succeeded)
        {
            return rolesAdded;
        }

        var deleted = await userManager.DeleteAsync(user);
        if (!deleted.Succeeded)
        {
            throw new InvalidOperationException(
                "A new account got no roles and could not be deleted again: " +
                string.Join(", ", deleted.Errors.Select(e => e.Code)));
        }

        return rolesAdded;
    }
}
