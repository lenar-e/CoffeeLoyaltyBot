using CoffeeLoyaltyBot.Domain.Guests;
using Microsoft.EntityFrameworkCore;

namespace CoffeeLoyaltyBot.App.Data;

/// <summary>
/// The bot's database. Entity mappings live in <c>Data/Configurations</c> as
/// <see cref="IEntityTypeConfiguration{TEntity}"/> classes and are picked up automatically.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Guest> Guests => Set<Guest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
