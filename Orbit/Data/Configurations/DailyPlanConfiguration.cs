using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbit.Models;

namespace Orbit.Data.Configurations;

/// <summary>Table mapping for <see cref="DailyPlan"/> (§6).</summary>
public class DailyPlanConfiguration : IEntityTypeConfiguration<DailyPlan>
{
    public void Configure(EntityTypeBuilder<DailyPlan> builder)
    {
        // Deleting a user deletes their plans
        builder.HasOne<IdentityUser>()
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // One plan per user and app day: a second plan for the same day can't be saved
        builder.HasIndex(p => new { p.UserId, p.AppDate }).IsUnique();
    }
}
