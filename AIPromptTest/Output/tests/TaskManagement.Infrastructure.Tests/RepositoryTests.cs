using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Domain;
using TaskManagement.Infrastructure;
using Status = TaskManagement.Domain.TaskStatus;

namespace TaskManagement.Infrastructure.Tests;

public sealed class RepositoryTests
{
    [Fact]
    public async Task Repository_PersistenceOwnershipOrderingAndPaging_ReturnsExpectedTasks()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var user = new User { Id = Guid.NewGuid(), Email = "a@example.test", DisplayName = "A" };
        var other = new User { Id = Guid.NewGuid(), Email = "b@example.test", DisplayName = "B" };
        db.Users.AddRange(user, other);
        await db.SaveChangesAsync();
        var repository = new TaskRepository(db);
        var tasks = new[] {
            new TaskItem { Title = "No date", UserId = user.Id },
            new TaskItem { Title = "Later", UserId = user.Id, DueDate = new(2026, 12, 2) },
            new TaskItem { Title = "First", UserId = user.Id, DueDate = new(2026, 12, 1), Status = Status.Done },
            new TaskItem { Title = "Tie", UserId = user.Id, DueDate = new(2026, 12, 1) },
            new TaskItem { Title = "Other", UserId = other.Id }
        };
        foreach (var task in tasks) await repository.AddAsync(task, default);
        db.ChangeTracker.Clear();
        // Act
        var page = await repository.ListAsync(user.Id, null, 1, 2, default);
        var second = await repository.ListAsync(user.Id, null, 2, 2, default);
        var filtered = await repository.ListAsync(user.Id, Status.Done, 1, 20, default);
        var foreign = await repository.FindAsync(tasks[4].Id, user.Id, default);
        var own = await repository.FindAsync(tasks[0].Id, user.Id, default);
        // Assert
        Assert.Equal(4, page.TotalCount);
        Assert.Equal(new[] { "First", "Tie" }, page.Items.Select(x => x.Title));
        Assert.Equal(new[] { "Later", "No date" }, second.Items.Select(x => x.Title));
        Assert.Single(filtered.Items);
        Assert.Null(foreign);
        Assert.NotNull(own);
        Assert.Empty(db.ChangeTracker.Entries());
    }

    [Fact]
    public async Task Repository_UpdateDeleteAndCascade_PersistsChanges()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var user = new User { Id = Guid.NewGuid(), Email = "a@example.test", DisplayName = "A" };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var repository = new TaskRepository(db);
        var task = new TaskItem { Title = "Before", UserId = user.Id };
        await repository.AddAsync(task, default);
        // Act
        task.Title = "After";
        await repository.UpdateAsync(task, default);
        var updated = await repository.FindAsync(task.Id, user.Id, default);
        await repository.DeleteAsync(task, default);
        var deleted = await repository.FindAsync(task.Id, user.Id, default);
        await repository.AddAsync(new TaskItem { Title = "Cascade", UserId = user.Id }, default);
        db.Users.Remove(user);
        await db.SaveChangesAsync();
        // Assert
        Assert.Equal("After", updated!.Title);
        Assert.Null(deleted);
        Assert.Empty(await db.Tasks.ToListAsync());
    }
}
