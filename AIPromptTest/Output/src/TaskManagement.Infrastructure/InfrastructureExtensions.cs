using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Application;
using TaskManagement.Domain;
using Status = TaskManagement.Domain.TaskStatus;

namespace TaskManagement.Infrastructure;

public static class InfrastructureExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        return services;
    }

    public static async Task InitializeAsync(this AppDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var first = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var second = Guid.Parse("22222222-2222-2222-2222-222222222222");
        if (!await db.Users.AnyAsync(x => x.Id == first, cancellationToken))
        {
            db.Users.Add(new User { Id = first, Email = "alex@example.test", DisplayName = "Alex Demo" });
            var now = clock.GetUtcNow().UtcDateTime;
            db.Tasks.AddRange(
                new TaskItem { Title = "Try the API", UserId = first, DueDate = DateOnly.FromDateTime(now), CreatedAtUtc = now, UpdatedAtUtc = now },
                new TaskItem { Title = "Read the README", UserId = first, Status = Status.InProgress, CreatedAtUtc = now, UpdatedAtUtc = now },
                new TaskItem { Title = "Create a task", UserId = first, Status = Status.Done, DueDate = DateOnly.FromDateTime(now).AddDays(1), CreatedAtUtc = now, UpdatedAtUtc = now });
        }
        if (!await db.Users.AnyAsync(x => x.Id == second, cancellationToken))
            db.Users.Add(new User { Id = second, Email = "sam@example.test", DisplayName = "Sam Demo" });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
