using Microsoft.EntityFrameworkCore;
using TaskManagement.Application;
using TaskManagement.Domain;
using Status = TaskManagement.Domain.TaskStatus;

namespace TaskManagement.Infrastructure;

public sealed class TaskRepository(AppDbContext db) : ITaskRepository
{
    public Task<TaskItem?> FindAsync(int id, Guid userId, CancellationToken cancellationToken) =>
        db.Tasks.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);

    public async Task<TaskPage> ListAsync(Guid userId, Status? status, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = db.Tasks.AsNoTracking().Where(x => x.UserId == userId);
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);
        var count = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(x => x.DueDate == null).ThenBy(x => x.DueDate).ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new(items, count);
    }

    public async Task AddAsync(TaskItem task, CancellationToken cancellationToken)
    {
        db.Tasks.Add(task);
        await db.SaveChangesAsync(cancellationToken);
        db.Entry(task).State = EntityState.Detached;
    }
    public async Task UpdateAsync(TaskItem task, CancellationToken cancellationToken)
    {
        db.Tasks.Update(task);
        await db.SaveChangesAsync(cancellationToken);
        db.Entry(task).State = EntityState.Detached;
    }
    public async Task DeleteAsync(TaskItem task, CancellationToken cancellationToken)
    {
        db.Tasks.Remove(task);
        await db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().AnyAsync(x => x.Id == id, cancellationToken);
}
