using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbit.Models;

namespace Orbit.Data.Configurations;

/// <summary>
/// The roles are fixed data, so a migration creates them (decided in step 17). Then the app never has to
/// check or create them at startup, which would wake the free Azure database on every cold start.
/// </summary>
public class RoleConfiguration : IEntityTypeConfiguration<IdentityRole>
{
    public void Configure(EntityTypeBuilder<IdentityRole> builder)
    {
        builder.HasData(
            Role("95f2fa88-03b8-41dd-be92-d2076f1e0052", AppRoles.User),
            Role("ac5879ee-e874-448d-8625-1050852a7da9", AppRoles.Admin),
            Role("69d3f416-9a78-428b-9167-8da35bb821ab", AppRoles.Trial));
    }

    // Fixed id and stamp: generated values would differ on every build, so EF would see a "changed"
    // model and want a new migration each time. NormalizedName is how Identity looks roles up (upper case).
    private static IdentityRole Role(string id, string name) => new()
    {
        Id = id,
        Name = name,
        NormalizedName = name.ToUpperInvariant(),
        ConcurrencyStamp = id,
    };
}
