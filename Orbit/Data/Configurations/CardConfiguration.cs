using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbit.Models;

namespace Orbit.Data.Configurations;

/// <summary>Table mapping for <see cref="Card"/> and its options (§6).</summary>
public class CardConfiguration : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> builder)
    {
        builder.Property(c => c.Question).HasMaxLength(Card.QuestionMaxLength);
        builder.Property(c => c.Answer).HasMaxLength(Card.AnswerMaxLength);

        // Every answer changes LastReviewedAt, so EF saves a card only if it still has the value EF read.
        // Two answers to the same card at once (a double submit): the second save fails instead of moving it twice
        builder.Property(c => c.LastReviewedAt).IsConcurrencyToken();

        // Deleting a user deletes their cards. No navigation property: cards never need to load the user.
        builder.HasOne<IdentityUser>()
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Deleting a card deletes its options (R22)
        builder.HasMany(c => c.Options)
            .WithOne()
            .HasForeignKey(o => o.CardId)
            .OnDelete(DeleteBehavior.Cascade);

        // "What is due today" for one user: active cards by due date
        builder.HasIndex(c => new { c.UserId, c.IsArchived, c.NextReviewDate });
    }
}
