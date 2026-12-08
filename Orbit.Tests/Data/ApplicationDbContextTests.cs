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

    private static IEntityType Entity(IModel model, Type type) =>
        model.FindEntityType(type) ?? throw new InvalidOperationException($"{type.Name} is not in the model.");

    [Theory]
    [InlineData(typeof(Card), nameof(Card.Question), 300)]
    [InlineData(typeof(Card), nameof(Card.Answer), 150)]
    [InlineData(typeof(CardOption), nameof(CardOption.Text), 150)]
    public void TextColumn_Spec_IsRequiredWithMaxLength(Type entity, string propertyName, int expectedMaxLength)
    {
        var property = Entity(BuildModel(), entity).FindProperty(propertyName);

        Assert.NotNull(property);
        Assert.False(property.IsNullable);
        Assert.Equal(expectedMaxLength, property.GetMaxLength());
    }

    [Theory]
    [InlineData(typeof(Card), typeof(IdentityUser), nameof(Card.UserId))]
    [InlineData(typeof(CardOption), typeof(Card), nameof(CardOption.CardId))]
    [InlineData(typeof(ReviewLog), typeof(Card), nameof(ReviewLog.CardId))]
    [InlineData(typeof(DailyPlan), typeof(IdentityUser), nameof(DailyPlan.UserId))]
    public void ForeignKey_DeletingOwner_DeletesDependents(Type dependent, Type owner, string foreignKeyName)
    {
        var foreignKey = Assert.Single(
            Entity(BuildModel(), dependent).GetForeignKeys(),
            fk => fk.PrincipalEntityType.ClrType == owner);

        Assert.Equal([foreignKeyName], foreignKey.Properties.Select(p => p.Name));
        Assert.True(foreignKey.IsRequired);
        Assert.Equal(DeleteBehavior.Cascade, foreignKey.DeleteBehavior);
    }

    // §16 #66: a double submit must not answer the same card twice
    [Fact]
    public void Card_LastReviewedAt_IsConcurrencyToken()
    {
        var property = Entity(BuildModel(), typeof(Card)).FindProperty(nameof(Card.LastReviewedAt));

        Assert.NotNull(property);
        Assert.True(property.IsConcurrencyToken);
    }

    // Two requests read the same card, both answer it; only the first save may go through
    [Fact]
    public async Task SaveChangesAsync_CardAnsweredByTwoRequestsAtOnce_SecondThrowsAsync()
    {
        using var database = new TestDatabase();
        using (var setup = database.CreateContext())
        {
            setup.Cards.Add(new Card { UserId = TestDatabase.UserA, Question = "Q?", Answer = "A" });
            await setup.SaveChangesAsync();
        }

        using var first = database.CreateContext();
        using var second = database.CreateContext();
        var firstCopy = await first.Cards.SingleAsync();
        var secondCopy = await second.Cards.SingleAsync();
        firstCopy.LastReviewedAt = new DateTime(2026, 12, 8, 9, 0, 0, DateTimeKind.Utc);
        secondCopy.LastReviewedAt = new DateTime(2026, 12, 8, 9, 0, 1, DateTimeKind.Utc);

        await first.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    [Fact]
    public void ReviewLog_Owner_IsOnlyReachedThroughTheCard()
    {
        var reviewLog = Entity(BuildModel(), typeof(ReviewLog));

        Assert.Single(reviewLog.GetForeignKeys());
        Assert.Null(reviewLog.FindProperty("UserId"));
    }

    [Fact]
    public void Card_NextReviewDate_IsNullableForTheWaitingRoom()
    {
        var property = Entity(BuildModel(), typeof(Card)).FindProperty(nameof(Card.NextReviewDate));

        Assert.NotNull(property);
        Assert.True(property.IsNullable);
    }

    [Fact]
    public void Roles_SeedData_AreUserAdminAndTrial()
    {
        var roles = Entity(BuildModel(), typeof(IdentityRole)).GetSeedData()
            .Select(role => $"{role[nameof(IdentityRole.Name)]}/{role[nameof(IdentityRole.NormalizedName)]}");

        Assert.Equal(["Admin/ADMIN", "Trial/TRIAL", "User/USER"], roles.Order());
    }

    [Theory]
    [InlineData(typeof(Card), false, nameof(Card.UserId), nameof(Card.IsArchived), nameof(Card.NextReviewDate))]
    [InlineData(typeof(ReviewLog), false, nameof(ReviewLog.CardId))]
    [InlineData(typeof(ReviewLog), false, nameof(ReviewLog.AppDate))]
    [InlineData(typeof(DailyPlan), true, nameof(DailyPlan.UserId), nameof(DailyPlan.AppDate))]
    public void Index_Spec_Exists(Type entity, bool isUnique, params string[] columns)
    {
        Assert.Contains(
            Entity(BuildModel(), entity).GetIndexes(),
            index => index.IsUnique == isUnique && index.Properties.Select(p => p.Name).SequenceEqual(columns));
    }
}
