using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Orbit.Models;
using Orbit.Options;

namespace Orbit.Data.Seed;

/// <summary>
/// Creates the first admin from the Seed settings (M2). Runs at startup, but only touches the database
/// while the settings are set: remove them once the admin exists, so cold starts don't wake the database.
/// </summary>
public sealed class IdentitySeeder(
    UserManager<IdentityUser> userManager, IOptions<SeedOptions> options, ILogger<IdentitySeeder> logger)
{
    public async Task SeedAdminAsync()
    {
        var seed = options.Value;
        if (!seed.IsAdminConfigured)
        {
            return;
        }

        var existing = await userManager.FindByEmailAsync(seed.AdminEmail);
        if (existing is not null)
        {
            // Never promote an existing account: someone could have registered the admin email first
            if (!await userManager.IsInRoleAsync(existing, AppRoles.Admin))
            {
                logger.LogWarning("Admin seed skipped: the seed email belongs to an account that is not an admin. It is never promoted automatically.");
            }

            return;
        }

        var admin = new IdentityUser { UserName = seed.AdminEmail, Email = seed.AdminEmail };
        var result = await userManager.CreateWithRolesAsync(admin, seed.AdminPassword, [AppRoles.User, AppRoles.Admin]);
        if (!result.Succeeded)
        {
            // Error codes only (for example PasswordTooShort): never the email or the password
            throw new InvalidOperationException(
                "Could not seed the admin account: " + string.Join(", ", result.Errors.Select(e => e.Code)));
        }

        logger.LogInformation("Seeded the first admin account. You can now delete the Seed:AdminEmail and Seed:AdminPassword settings (the code stays).");
    }
}
