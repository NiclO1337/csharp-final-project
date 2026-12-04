using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbit.Models;

namespace Orbit.Data.Configurations;

/// <summary>Table mapping for <see cref="CardOption"/> (§6). The relation to its card is in <see cref="CardConfiguration"/>.</summary>
public class CardOptionConfiguration : IEntityTypeConfiguration<CardOption>
{
    public void Configure(EntityTypeBuilder<CardOption> builder)
    {
        builder.Property(o => o.Text).HasMaxLength(CardOption.TextMaxLength);
    }
}
