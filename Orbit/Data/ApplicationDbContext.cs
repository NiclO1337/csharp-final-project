using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Orbit.Models;

namespace Orbit.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
{
    public DbSet<Card> Cards => Set<Card>();

    public DbSet<CardOption> CardOptions => Set<CardOption>();

    public DbSet<ReviewLog> ReviewLogs => Set<ReviewLog>();

    public DbSet<DailyPlan> DailyPlans => Set<DailyPlan>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity's tables first, then ours from Data/Configurations
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
