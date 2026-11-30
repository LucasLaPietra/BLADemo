using TaskManagement.Domain;
using Status = TaskManagement.Domain.TaskStatus;

namespace TaskManagement.Application;

public sealed record CreateTaskRequest(string? Title, string? Description, DateOnly? DueDate);
public sealed record UpdateTaskRequest(string? Title, string? Description, Status? Status, DateOnly? DueDate);
public sealed record TaskResponse(int Id, string Title, string? Description, Status Status, DateOnly? DueDate,
    Guid UserId, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
public sealed record TaskPage(IReadOnlyList<TaskItem> Items, int TotalCount);

public enum ResultKind { Success, Validation, NotFound }

public sealed class Result<T>
{
    private Result(ResultKind kind, T? value, IReadOnlyDictionary<string, string[]> errors)
        => (Kind, Value, Errors) = (kind, value, errors);
    public ResultKind Kind { get; }
    public T? Value { get; }
    public IReadOnlyDictionary<string, string[]> Errors { get; }
    public static Result<T> Success(T value) => new(ResultKind.Success, value, new Dictionary<string, string[]>());
    public static Result<T> Validation(IReadOnlyDictionary<string, string[]> errors) => new(ResultKind.Validation, default, errors);
    public static Result<T> NotFound() => new(ResultKind.NotFound, default, new Dictionary<string, string[]>());
}

public interface ICurrentUser { Guid UserId { get; } }
public interface IUserRepository
{
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
}
public interface ITaskRepository
{
    Task<TaskItem?> FindAsync(int id, Guid userId, CancellationToken cancellationToken);
    Task<TaskPage> ListAsync(Guid userId, Status? status, int page, int pageSize, CancellationToken cancellationToken);
    Task AddAsync(TaskItem task, CancellationToken cancellationToken);
    Task UpdateAsync(TaskItem task, CancellationToken cancellationToken);
    Task DeleteAsync(TaskItem task, CancellationToken cancellationToken);
}
public interface ITaskService
{
    Task<Result<TaskResponse>> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken);
    Task<Result<TaskResponse>> GetAsync(int id, CancellationToken cancellationToken);
    Task<Result<TaskResponse>> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken cancellationToken);
    Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken);
    Task<Result<PagedResponse<TaskResponse>>> ListAsync(Status? status, int page, int pageSize, CancellationToken cancellationToken);
}
