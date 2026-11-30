using Microsoft.EntityFrameworkCore;
using TaskManagement.Domain;

namespace TaskManagement.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<User>();
        user.HasKey(x => x.Id);
        user.Property(x => x.Email).IsRequired();
        user.HasIndex(x => x.Email).IsUnique();
        user.Property(x => x.DisplayName).IsRequired();
        var task = modelBuilder.Entity<TaskItem>();
        task.HasKey(x => x.Id);
        task.Property(x => x.Id).ValueGeneratedOnAdd();
        task.Property(x => x.Title).HasMaxLength(100).IsRequired();
        task.Property(x => x.Description).HasMaxLength(500);
        task.Property(x => x.Status).HasConversion<string>().IsRequired();
        task.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        task.HasIndex(x => new { x.UserId, x.Status, x.DueDate });
        // SQLite does not retain DateTime.Kind; the stored values are always UTC.
        task.Property(x => x.CreatedAtUtc).HasConversion(x => x, x => DateTime.SpecifyKind(x, DateTimeKind.Utc));
        task.Property(x => x.UpdatedAtUtc).HasConversion(x => x, x => DateTime.SpecifyKind(x, DateTimeKind.Utc));
    }
}
