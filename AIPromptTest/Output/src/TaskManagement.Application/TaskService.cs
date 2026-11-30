using TaskManagement.Domain;
using Status = TaskManagement.Domain.TaskStatus;

namespace TaskManagement.Application;

public sealed class TaskService(ITaskRepository repository, ICurrentUser currentUser, TimeProvider clock) : ITaskService
{
    public async Task<Result<TaskResponse>> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var errors = ValidateText(request.Title, request.Description);
        if (request.DueDate < DateOnly.FromDateTime(now)) errors["dueDate"] = ["Due date cannot be earlier than today (UTC)."];
        if (errors.Count > 0) return Result<TaskResponse>.Validation(errors);
        var task = new TaskItem
        {
            Title = request.Title!.Trim(), Description = NormalizeDescription(request.Description),
            DueDate = request.DueDate, UserId = currentUser.UserId, Status = Status.Todo,
            CreatedAtUtc = now, UpdatedAtUtc = now
        };
        await repository.AddAsync(task, cancellationToken);
        return Result<TaskResponse>.Success(Map(task));
    }

    public async Task<Result<TaskResponse>> GetAsync(int id, CancellationToken cancellationToken)
    {
        var task = await repository.FindAsync(id, currentUser.UserId, cancellationToken);
        return task is null ? Result<TaskResponse>.NotFound() : Result<TaskResponse>.Success(Map(task));
    }

    public async Task<Result<TaskResponse>> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await repository.FindAsync(id, currentUser.UserId, cancellationToken);
        if (task is null) return Result<TaskResponse>.NotFound();
        var errors = ValidateText(request.Title, request.Description);
        if (request.Status is null || !Enum.IsDefined(request.Status.Value)) errors["status"] = ["A defined status is required."];
        if (errors.Count > 0) return Result<TaskResponse>.Validation(errors);
        task.Title = request.Title!.Trim();
        task.Description = NormalizeDescription(request.Description);
        task.Status = request.Status!.Value;
        task.DueDate = request.DueDate;
        task.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        await repository.UpdateAsync(task, cancellationToken);
        return Result<TaskResponse>.Success(Map(task));
    }

    public async Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var task = await repository.FindAsync(id, currentUser.UserId, cancellationToken);
        if (task is null) return Result<bool>.NotFound();
        await repository.DeleteAsync(task, cancellationToken);
        return Result<bool>.Success(true);
    }

    public async Task<Result<PagedResponse<TaskResponse>>> ListAsync(Status? status, int page, int pageSize, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (status.HasValue && !Enum.IsDefined(status.Value)) errors["status"] = ["Status must be a defined value."];
        if (page < 1 || (long)(page - 1) * pageSize > int.MaxValue) errors["page"] = ["Page must be positive and within the supported range."];
        if (pageSize is < 1 or > 100) errors["pageSize"] = ["Page size must be between 1 and 100."];
        if (errors.Count > 0) return Result<PagedResponse<TaskResponse>>.Validation(errors);
        var result = await repository.ListAsync(currentUser.UserId, status, page, pageSize, cancellationToken);
        return Result<PagedResponse<TaskResponse>>.Success(new(result.Items.Select(Map).ToArray(), page, pageSize, result.TotalCount));
    }

    private static Dictionary<string, string[]> ValidateText(string? title, string? description)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(title)) errors["title"] = ["Title is required."];
        else if (title.Trim().Length > 100) errors["title"] = ["Title cannot exceed 100 characters after trimming."];
        if (description?.Length > 500) errors["description"] = ["Description cannot exceed 500 characters."];
        return errors;
    }

    private static string? NormalizeDescription(string? description) => string.IsNullOrWhiteSpace(description) ? null : description;
    private static TaskResponse Map(TaskItem task) => new(task.Id, task.Title, task.Description, task.Status,
        task.DueDate, task.UserId, task.CreatedAtUtc, task.UpdatedAtUtc);
}
