using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbit.Models;

namespace Orbit.Data.Configurations;

/// <summary>Table mapping for <see cref="ReviewLog"/> (§6).</summary>
public class ReviewLogConfiguration : IEntityTypeConfiguration<ReviewLog>
{
    public void Configure(EntityTypeBuilder<ReviewLog> builder)
    {
        // Deleting a card deletes its history (R22); deleting a user reaches it through the card
        builder.HasOne<Card>()
            .WithMany()
            .HasForeignKey(r => r.CardId)
            .OnDelete(DeleteBehavior.Cascade);

        // "Answered today" and the weekly summary filter on the app day
        builder.HasIndex(r => r.AppDate);
    }
}
