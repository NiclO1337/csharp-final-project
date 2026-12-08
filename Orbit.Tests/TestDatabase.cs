using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Orbit.Data;

namespace Orbit.Tests;

/// <summary>
/// A fresh in-memory SQLite database per test, with the app's real model and two users.
/// The database lives as long as the open connection, so each <see cref="CreateContext"/> sees the same data;
/// use a new context to check what was really saved (not what the first context still remembers).
/// </summary>
public sealed class TestDatabase : IDisposable
{
    public const string UserA = "user-a";
    public const string UserB = "user-b";

    // Foreign keys on, so cascade deletes work as on SQL Server
    private readonly SqliteConnection _connection = new("DataSource=:memory:;Foreign Keys=True");

    public TestDatabase()
    {
        _connection.Open();
        using var context = CreateContext();
        context.Database.EnsureCreated();
        context.Users.AddRange(
            new IdentityUser { Id = UserA, UserName = "a@example.test" },
            new IdentityUser { Id = UserB, UserName = "b@example.test" });
        context.SaveChanges();
    }

    /// <param name="interceptors">Hooks into the context's work, for example to save something just before it does.</param>
    public ApplicationDbContext CreateContext(params IInterceptor[] interceptors) =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(interceptors)
            .Options);

    public void Dispose() => _connection.Dispose();
}
