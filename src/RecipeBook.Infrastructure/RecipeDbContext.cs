using Microsoft.EntityFrameworkCore;
using RecipeBook.Domain;

namespace RecipeBook.Infrastructure;

public sealed class RecipeDbContext(DbContextOptions<RecipeDbContext> options) : DbContext(options)
{
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<User> Users => Set<User>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>().HasKey(u => u.Id);
        model.Entity<User>().HasIndex(u => u.Email).IsUnique();
        model.Entity<User>().Property(u => u.Email).HasMaxLength(254);
        model.Entity<User>().Property(u => u.Name).HasMaxLength(80);
        model.Entity<Recipe>().HasKey(r => r.Id);
        model.Entity<Recipe>().Property(r => r.Title).HasMaxLength(100);
        model.Entity<Recipe>().HasOne<User>().WithMany().HasForeignKey(r => r.OwnerId).OnDelete(DeleteBehavior.Restrict);
    }
}
