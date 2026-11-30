using Microsoft.AspNetCore.Mvc;
using TaskManagement.Application;
using Status = TaskManagement.Domain.TaskStatus;

namespace TaskManagement.Api;

[ApiController]
[Route("api/tasks")]
public sealed class TasksController(ITaskService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken, [FromQuery] Status? status = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Map(await service.ListAsync(status, page, pageSize, cancellationToken), value => Ok(value));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken) =>
        Map(await service.GetAsync(id, cancellationToken), value => Ok(value));

    [HttpPost]
    public async Task<IActionResult> Create(CreateTaskRequest request, CancellationToken cancellationToken) =>
        Map(await service.CreateAsync(request, cancellationToken), value => CreatedAtAction(nameof(Get), new { id = value.Id }, value));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateTaskRequest request, CancellationToken cancellationToken) =>
        Map(await service.UpdateAsync(id, request, cancellationToken), value => Ok(value));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        Map(await service.DeleteAsync(id, cancellationToken), _ => NoContent());

    private IActionResult Map<T>(Result<T> result, Func<T, IActionResult> success) => result.Kind switch
    {
        ResultKind.Success => success(result.Value!),
        ResultKind.Validation => ValidationProblem(new ValidationProblemDetails(result.Errors.ToDictionary())
            { Status = 400, Title = "One or more validation errors occurred." }),
        ResultKind.NotFound => Problem(statusCode: 404, title: "Task not found"),
        _ => throw new InvalidOperationException("Unexpected result kind.")
    };
}
