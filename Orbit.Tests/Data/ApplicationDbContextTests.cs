using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Orbit.Data;
using Orbit.Models;

namespace Orbit.Tests.Data;

// Checks the EF model against the data model in PROJECT_CONTEXT.md §6.
// Building the model never opens a connection, so no database is needed.
public class ApplicationDbContextTests
{
    private static IModel BuildModel()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=unused")
            .Options;
        using var context = new ApplicationDbContext(options);
        return context.GetService<IDesignTimeModel>().Model;
    }

    private static IEntityType Entity<T>(IModel model) =>
        model.FindEntityType(typeof(T)) ?? throw new InvalidOperationException($"{typeof(T).Name} is not in the model.");

    [Theory]
    [InlineData(typeof(Card), nameof(Card.Question), 300)]
    [InlineData(typeof(Card), nameof(Card.Answer), 150)]
    [InlineData(typeof(CardOption), nameof(CardOption.Text), 150)]
    public void TextColumn_Spec_IsRequiredWithMaxLength(Type entity, string propertyName, int expectedMaxLength)
    {
        var property = BuildModel().FindEntityType(entity)?.FindProperty(propertyName);

        Assert.NotNull(property);
        Assert.False(property.IsNullable);
        Assert.Equal(expectedMaxLength, property.GetMaxLength());
    }

    [Fact]
    public void Card_DeletingUser_DeletesCards()
    {
        var foreignKey = Assert.Single(
            Entity<Card>(BuildModel()).GetForeignKeys(),
            fk => fk.PrincipalEntityType.ClrType == typeof(IdentityUser));

        Assert.Equal([nameof(Card.UserId)], foreignKey.Properties.Select(p => p.Name));
        Assert.True(foreignKey.IsRequired);
        Assert.Equal(DeleteBehavior.Cascade, foreignKey.DeleteBehavior);
    }

    [Fact]
    public void CardOption_DeletingCard_DeletesOptions()
    {
        var foreignKey = Assert.Single(Entity<CardOption>(BuildModel()).GetForeignKeys());

        Assert.Equal(typeof(Card), foreignKey.PrincipalEntityType.ClrType);
        Assert.Equal(DeleteBehavior.Cascade, foreignKey.DeleteBehavior);
    }

    [Fact]
    public void Card_NextReviewDate_IsNullableForTheWaitingRoom()
    {
        var property = Entity<Card>(BuildModel()).FindProperty(nameof(Card.NextReviewDate));

        Assert.NotNull(property);
        Assert.True(property.IsNullable);
    }

    [Fact]
    public void Card_DueCardsIndex_CoversUserArchivedAndDueDate()
    {
        string[] expected = [nameof(Card.UserId), nameof(Card.IsArchived), nameof(Card.NextReviewDate)];

        Assert.Contains(
            Entity<Card>(BuildModel()).GetIndexes(),
            index => index.Properties.Select(p => p.Name).SequenceEqual(expected));
    }
}
