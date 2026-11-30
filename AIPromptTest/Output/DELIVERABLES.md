# Task Management deliverables

## 1. Folder/project tree

```text
Output/
  .gitignore
  CREATE.md
  Directory.Build.props
  README.md
  src/TaskManagement.Api/appsettings.json
  src/TaskManagement.Api/HeaderCurrentUser.cs
  src/TaskManagement.Api/Program.cs
  src/TaskManagement.Api/TaskManagement.Api.csproj
  src/TaskManagement.Api/TasksController.cs
  src/TaskManagement.Application/Contracts.cs
  src/TaskManagement.Application/TaskManagement.Application.csproj
  src/TaskManagement.Application/TaskService.cs
  src/TaskManagement.Domain/Models.cs
  src/TaskManagement.Domain/TaskManagement.Domain.csproj
  src/TaskManagement.Infrastructure/AppDbContext.cs
  src/TaskManagement.Infrastructure/InfrastructureExtensions.cs
  src/TaskManagement.Infrastructure/TaskManagement.Infrastructure.csproj
  src/TaskManagement.Infrastructure/TaskRepository.cs
  TaskManagement.slnx
  tests/TaskManagement.Api.Tests/ApiTests.cs
  tests/TaskManagement.Api.Tests/TaskManagement.Api.Tests.csproj
  tests/TaskManagement.Application.Tests/TaskManagement.Application.Tests.csproj
  tests/TaskManagement.Application.Tests/TaskServiceTests.cs
  tests/TaskManagement.Infrastructure.Tests/RepositoryTests.cs
  tests/TaskManagement.Infrastructure.Tests/TaskManagement.Infrastructure.Tests.csproj
  DELIVERABLES.md
```

## 2. Exact dotnet CLI commands

# Exact recreation commands

Run these in a new, empty directory using the .NET 10 SDK. The delivered solution already contains these projects; do not recreate them over the delivered files. After scaffolding, replace template files with the complete files in `DELIVERABLES.md`, including `Directory.Build.props` and test project files (which enable `IsTestProject`, the global Xunit using, and private test runner assets). Delete template `Class1.cs` files. The API uses the empty web template to avoid additional OpenAPI packages.

```sh
dotnet new sln --name TaskManagement --format slnx
dotnet new classlib --name TaskManagement.Domain --output src/TaskManagement.Domain --framework net10.0 --no-restore
dotnet new classlib --name TaskManagement.Application --output src/TaskManagement.Application --framework net10.0 --no-restore
dotnet new classlib --name TaskManagement.Infrastructure --output src/TaskManagement.Infrastructure --framework net10.0 --no-restore
dotnet new web --name TaskManagement.Api --output src/TaskManagement.Api --framework net10.0 --no-restore
dotnet new classlib --name TaskManagement.Application.Tests --output tests/TaskManagement.Application.Tests --framework net10.0 --no-restore
dotnet new classlib --name TaskManagement.Infrastructure.Tests --output tests/TaskManagement.Infrastructure.Tests --framework net10.0 --no-restore
dotnet new classlib --name TaskManagement.Api.Tests --output tests/TaskManagement.Api.Tests --framework net10.0 --no-restore

dotnet sln TaskManagement.slnx add src/TaskManagement.Domain src/TaskManagement.Application src/TaskManagement.Infrastructure src/TaskManagement.Api tests/TaskManagement.Application.Tests tests/TaskManagement.Infrastructure.Tests tests/TaskManagement.Api.Tests

dotnet add src/TaskManagement.Application reference src/TaskManagement.Domain
dotnet add src/TaskManagement.Infrastructure reference src/TaskManagement.Application
dotnet add src/TaskManagement.Api reference src/TaskManagement.Infrastructure
dotnet add tests/TaskManagement.Application.Tests reference src/TaskManagement.Application
dotnet add tests/TaskManagement.Infrastructure.Tests reference src/TaskManagement.Infrastructure
dotnet add tests/TaskManagement.Api.Tests reference src/TaskManagement.Api

dotnet add src/TaskManagement.Infrastructure package Microsoft.EntityFrameworkCore.Sqlite --version 10.0.11 --no-restore
dotnet add tests/TaskManagement.Application.Tests package Microsoft.NET.Test.Sdk --version 17.14.1 --no-restore
dotnet add tests/TaskManagement.Application.Tests package xunit --version 2.9.3 --no-restore
dotnet add tests/TaskManagement.Application.Tests package xunit.runner.visualstudio --version 3.1.4 --no-restore
dotnet add tests/TaskManagement.Application.Tests package NSubstitute --version 5.3.0 --no-restore
dotnet add tests/TaskManagement.Infrastructure.Tests package Microsoft.NET.Test.Sdk --version 17.14.1 --no-restore
dotnet add tests/TaskManagement.Infrastructure.Tests package xunit --version 2.9.3 --no-restore
dotnet add tests/TaskManagement.Infrastructure.Tests package xunit.runner.visualstudio --version 3.1.4 --no-restore
dotnet add tests/TaskManagement.Infrastructure.Tests package NSubstitute --version 5.3.0 --no-restore
dotnet add tests/TaskManagement.Api.Tests package Microsoft.NET.Test.Sdk --version 17.14.1 --no-restore
dotnet add tests/TaskManagement.Api.Tests package xunit --version 2.9.3 --no-restore
dotnet add tests/TaskManagement.Api.Tests package xunit.runner.visualstudio --version 3.1.4 --no-restore
dotnet add tests/TaskManagement.Api.Tests package NSubstitute --version 5.3.0 --no-restore
dotnet add tests/TaskManagement.Api.Tests package Microsoft.AspNetCore.Mvc.Testing --version 10.0.11 --no-restore

dotnet restore TaskManagement.slnx
dotnet build TaskManagement.slnx
dotnet test TaskManagement.slnx
dotnet run --project src/TaskManagement.Api --urls http://localhost:5080
```

## 3. Every source and configuration file

### .gitignore

```text
**/bin/
**/obj/
**/TestResults/
*.db
*.db-shm
*.db-wal

```

### Directory.Build.props

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
</Project>

```

### src/TaskManagement.Api/appsettings.json

```json
{
  "ConnectionStrings": { "Tasks": "Data Source=tasks.db" },
  "Logging": { "LogLevel": { "Default": "Information", "Microsoft.AspNetCore": "Warning" } },
  "AllowedHosts": "*"
}

```

### src/TaskManagement.Api/HeaderCurrentUser.cs

```csharp
using TaskManagement.Application;

namespace TaskManagement.Api;

public sealed class HeaderCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid UserId
    {
        get
        {
            var values = accessor.HttpContext?.Request.Headers["X-User-Id"];
            return values is { Count: 1 } && Guid.TryParse(values.Value[0], out var id) ? id : Guid.Empty;
        }
    }
}

public sealed class CurrentUserMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ICurrentUser user, IUserRepository users)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>() is not null
            && (user.UserId == Guid.Empty || !await users.ExistsAsync(user.UserId, context.RequestAborted)))
        {
            await Results.Problem(statusCode: 401, title: "Unauthorized",
                detail: "A valid X-User-Id identifying an existing user is required.").ExecuteAsync(context);
            return;
        }
        await next(context);
    }
}

```

### src/TaskManagement.Api/Program.cs

```csharp
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Api;
using TaskManagement.Application;
using TaskManagement.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HeaderCurrentUser>();
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("Tasks")
    ?? throw new InvalidOperationException("ConnectionStrings:Tasks is required."));
builder.Services.AddProblemDetails();
builder.Services.AddControllers(options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)))
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState.Where(x => x.Value?.Errors.Count > 0)
            .GroupBy(x => ValidationField(x.Key))
            .ToDictionary(group => group.Key, group => group.SelectMany(x => x.Value!.Errors)
                .Select(_ => "The supplied value is invalid or could not be read.").Distinct().ToArray());
        var result = new BadRequestObjectResult(new ValidationProblemDetails(errors)
            { Status = 400, Title = "One or more validation errors occurred.", Instance = context.HttpContext.Request.Path });
        result.ContentTypes.Add("application/problem+json");
        return result;
    });

var app = builder.Build();
app.UseExceptionHandler(handler => handler.Run(context =>
    Results.Problem(statusCode: 500, title: "An unexpected error occurred.").ExecuteAsync(context)));
app.UseStatusCodePages(async context =>
    await Results.Problem(statusCode: context.HttpContext.Response.StatusCode).ExecuteAsync(context.HttpContext));
app.UseRouting();
app.UseMiddleware<CurrentUserMiddleware>();
app.MapControllers();
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().InitializeAsync(
        scope.ServiceProvider.GetRequiredService<TimeProvider>(), app.Lifetime.ApplicationStopping);
}
await app.RunAsync();

static string ValidationField(string key)
{
    var field = key.TrimStart('$', '.');
    return field.Length == 0 ? "body" : char.ToLowerInvariant(field[0]) + field[1..];
}

public partial class Program;

```

### src/TaskManagement.Api/TaskManagement.Api.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <ItemGroup>
    <ProjectReference Include="..\TaskManagement.Infrastructure\TaskManagement.Infrastructure.csproj" />
  </ItemGroup>
</Project>

```

### src/TaskManagement.Api/TasksController.cs

```csharp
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

```

### src/TaskManagement.Application/Contracts.cs

```csharp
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

```

### src/TaskManagement.Application/TaskManagement.Application.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <ProjectReference Include="..\TaskManagement.Domain\TaskManagement.Domain.csproj" />
  </ItemGroup>
</Project>

```

### src/TaskManagement.Application/TaskService.cs

```csharp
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

```

### src/TaskManagement.Domain/Models.cs

```csharp
namespace TaskManagement.Domain;

public enum TaskStatus { Todo, InProgress, Done }

public sealed class User
{
    public Guid Id { get; set; }
    public required string Email { get; set; }
    public required string DisplayName { get; set; }
}

public sealed class TaskItem
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public TaskStatus Status { get; set; } = TaskStatus.Todo;
    public DateOnly? DueDate { get; set; }
    public Guid UserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

```

### src/TaskManagement.Domain/TaskManagement.Domain.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk" />

```

### src/TaskManagement.Infrastructure/AppDbContext.cs

```csharp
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

```

### src/TaskManagement.Infrastructure/InfrastructureExtensions.cs

```csharp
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

```

### src/TaskManagement.Infrastructure/TaskManagement.Infrastructure.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <ProjectReference Include="..\TaskManagement.Application\TaskManagement.Application.csproj" />
  </ItemGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="10.0.11" />
  </ItemGroup>
</Project>

```

### src/TaskManagement.Infrastructure/TaskRepository.cs

```csharp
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

```

### TaskManagement.slnx

```xml
<Solution><Project Path="src/TaskManagement.Domain/TaskManagement.Domain.csproj" /><Project Path="src/TaskManagement.Application/TaskManagement.Application.csproj" /><Project Path="src/TaskManagement.Infrastructure/TaskManagement.Infrastructure.csproj" /><Project Path="src/TaskManagement.Api/TaskManagement.Api.csproj" /><Project Path="tests/TaskManagement.Application.Tests/TaskManagement.Application.Tests.csproj" /><Project Path="tests/TaskManagement.Infrastructure.Tests/TaskManagement.Infrastructure.Tests.csproj" /><Project Path="tests/TaskManagement.Api.Tests/TaskManagement.Api.Tests.csproj" /></Solution>

```

### tests/TaskManagement.Api.Tests/TaskManagement.Api.Tests.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><IsTestProject>true</IsTestProject><IsPackable>false</IsPackable></PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.11" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4"><PrivateAssets>all</PrivateAssets></PackageReference>
    <PackageReference Include="NSubstitute" Version="5.3.0" />
    <Using Include="Xunit" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\TaskManagement.Api\TaskManagement.Api.csproj" />
  </ItemGroup>
</Project>

```

### tests/TaskManagement.Application.Tests/TaskManagement.Application.Tests.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><IsTestProject>true</IsTestProject><IsPackable>false</IsPackable></PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4"><PrivateAssets>all</PrivateAssets></PackageReference>
    <PackageReference Include="NSubstitute" Version="5.3.0" />
    <Using Include="Xunit" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\TaskManagement.Application\TaskManagement.Application.csproj" />
  </ItemGroup>
</Project>

```

### tests/TaskManagement.Infrastructure.Tests/TaskManagement.Infrastructure.Tests.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><IsTestProject>true</IsTestProject><IsPackable>false</IsPackable></PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4"><PrivateAssets>all</PrivateAssets></PackageReference>
    <PackageReference Include="NSubstitute" Version="5.3.0" />
    <Using Include="Xunit" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\TaskManagement.Infrastructure\TaskManagement.Infrastructure.csproj" />
  </ItemGroup>
</Project>

```

## 4. Every test file

### tests/TaskManagement.Api.Tests/ApiTests.cs

```csharp
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using TaskManagement.Api;
using TaskManagement.Application;

namespace TaskManagement.Api.Tests;

public sealed class ApiTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory factory;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
    public ApiTests(ApiFactory factory) => this.factory = factory;
    private HttpClient Client(string? user = "11111111-1111-1111-1111-111111111111")
    {
        var client = factory.CreateClient();
        if (user is not null) client.DefaultRequestHeaders.Add("X-User-Id", user);
        return client;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("invalid")]
    [InlineData("33333333-3333-3333-3333-333333333333")]
    public async Task List_MissingInvalidOrUnknownUser_Returns401(string? user)
    {
        // Arrange
        using var client = Client(user);
        // Act
        var response = await client.GetAsync("/api/tasks");
        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Tasks_FullCrudLifecycle_ReturnsExpectedResponses()
    {
        // Arrange
        using var client = Client();
        var request = new { title = "  Lifecycle  ", description = " ", dueDate = "2099-01-01" };
        // Act
        var created = await client.PostAsJsonAsync("/api/tasks", request);
        var task = await created.Content.ReadFromJsonAsync<TaskResponse>(Json);
        var location = created.Headers.Location!;
        var fetched = await client.GetFromJsonAsync<TaskResponse>(location, Json);
        var updated = await client.PutAsJsonAsync(location, new { title = "Updated", status = "Done", dueDate = "2020-01-01" });
        var updatedTask = await updated.Content.ReadFromJsonAsync<TaskResponse>(Json);
        var deleted = await client.DeleteAsync(location);
        var missing = await client.GetAsync(location);
        // Assert
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal($"/api/tasks/{task!.Id}", location.AbsolutePath);
        Assert.Equal("Lifecycle", fetched!.Title);
        Assert.Null(fetched.Description);
        Assert.Equal(DateTimeKind.Utc, fetched.CreatedAtUtc.Kind);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal("Updated", updatedTask!.Title);
        Assert.Equal(new DateOnly(2020, 1, 1), updatedTask.DueDate);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Tasks_ForeignOwner_Returns404ForReadUpdateDelete()
    {
        // Arrange
        using var owner = Client();
        using var other = Client("22222222-2222-2222-2222-222222222222");
        var created = await owner.PostAsJsonAsync("/api/tasks", new { title = "Private" });
        var location = created.Headers.Location!;
        // Act
        var get = await other.GetAsync(location);
        var put = await other.PutAsJsonAsync(location, new { title = "Stolen", status = "Done" });
        var delete = await other.DeleteAsync(location);
        // Assert
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(location)).StatusCode);
    }

    [Theory]
    [InlineData("{\"title\":\"x\",\"status\":\"Unknown\"}")]
    [InlineData("{\"title\":\"x\",\"status\":99}")]
    [InlineData("{\"title\":\"x\",\"dueDate\":\"not-a-date\"}")]
    [InlineData("{broken")]
    public async Task Update_InvalidJson_ReturnsValidationProblem(string json)
    {
        // Arrange
        using var client = Client();
        // Act
        var response = await client.PutAsync("/api/tasks/1", new StringContent(json, Encoding.UTF8, "application/json"));
        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotEmpty(problem!.Errors);
    }

    [Fact]
    public async Task Create_MultipleInvalidFields_ReturnsAllValidationErrors()
    {
        // Arrange
        using var client = Client();
        // Act
        var response = await client.PostAsJsonAsync("/api/tasks", new { title = " ", description = new string('x', 501), dueDate = "2000-01-01" });
        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal(3, problem!.Errors.Count);
    }

    [Theory]
    [InlineData("?status=Unknown")]
    [InlineData("?status=99")]
    [InlineData("?page=0&pageSize=101")]
    public async Task List_InvalidQuery_Returns400(string query)
    {
        // Arrange
        using var client = Client();
        // Act
        var response = await client.GetAsync("/api/tasks" + query);
        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task List_StatusAndPagination_ReturnsFilteredPage()
    {
        // Arrange
        using var client = Client();
        // Act
        var page = await client.GetFromJsonAsync<PagedResponse<TaskResponse>>("/api/tasks?status=Todo&page=1&pageSize=1", Json);
        // Assert
        Assert.Single(page!.Items);
        Assert.True(page.TotalCount >= 1);
        Assert.Equal(1, page.PageSize);
        Assert.All(page.Items, item => Assert.Equal(Domain.TaskStatus.Todo, item.Status));
    }

    [Fact]
    public async Task List_UnhandledException_ReturnsGeneric500()
    {
        // Arrange
        using var failingFactory = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            var service = Substitute.For<ITaskService>();
            service.ListAsync(null, 1, 20, Arg.Any<CancellationToken>())
                .Returns(Task.FromException<Result<PagedResponse<TaskResponse>>>(new InvalidOperationException("Sensitive internal detail")));
            services.RemoveAll<ITaskService>();
            services.AddSingleton(service);
        }));
        using var client = failingFactory.CreateClient();
        client.DefaultRequestHeaders.Add("X-User-Id", "11111111-1111-1111-1111-111111111111");
        // Act
        var response = await client.GetAsync("/api/tasks");
        var content = await response.Content.ReadAsStringAsync();
        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.DoesNotContain("Sensitive internal detail", content);
        Assert.DoesNotContain("stack", content, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Get_ServiceNotFound_Maps404()
    {
        // Arrange
        var service = Substitute.For<ITaskService>();
        service.GetAsync(42, default).Returns(Result<TaskResponse>.NotFound());
        var controller = new TasksController(service);
        // Act
        var result = await controller.Get(42, default);
        // Assert
        var response = Assert.IsType<ObjectResult>(result);
        Assert.Equal(404, response.StatusCode);
        Assert.IsType<ProblemDetails>(response.Value);
    }
}

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string database = Path.Combine(Path.GetTempPath(), $"tasks-{Guid.NewGuid():N}.db");
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:Tasks"] = $"Data Source={database};Pooling=False" }));
    }
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            foreach (var path in new[] { database, database + "-wal", database + "-shm" })
                if (File.Exists(path)) File.Delete(path);
    }
}

```

### tests/TaskManagement.Application.Tests/TaskServiceTests.cs

```csharp
using NSubstitute;
using TaskManagement.Application;
using TaskManagement.Domain;
using Status = TaskManagement.Domain.TaskStatus;

namespace TaskManagement.Application.Tests;

public sealed class TaskServiceTests
{
    private readonly ITaskRepository repository = Substitute.For<ITaskRepository>();
    private readonly ICurrentUser user = Substitute.For<ICurrentUser>();
    private readonly DateTimeOffset now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private TaskService CreateService() => new(repository, user, new FixedClock(now));

    [Fact]
    public async Task Create_ValidRequest_NormalizesAndSetsServerFields()
    {
        // Arrange
        user.UserId.Returns(Guid.NewGuid());
        // Act
        var result = await CreateService().CreateAsync(new("  Test  ", "  ", new(2026, 11, 30)), default);
        // Assert
        Assert.Equal(ResultKind.Success, result.Kind);
        Assert.Equal("Test", result.Value!.Title);
        Assert.Null(result.Value.Description);
        Assert.Equal(Status.Todo, result.Value.Status);
        Assert.Equal(user.UserId, result.Value.UserId);
        Assert.Equal(now.UtcDateTime, result.Value.CreatedAtUtc);
        Assert.Equal(result.Value.CreatedAtUtc, result.Value.UpdatedAtUtc);
        await repository.Received(1).AddAsync(Arg.Any<TaskItem>(), default);
    }

    [Theory]
    [InlineData("", 0, false, "title")]
    [InlineData("   ", 0, false, "title")]
    [InlineData(null, 0, false, "title")]
    [InlineData("LONG", 0, false, "title")]
    [InlineData("Valid", 501, false, "description")]
    [InlineData("Valid", 0, true, "dueDate")]
    public async Task Create_InvalidField_ReturnsValidation(string? title, int length, bool past, string field)
    {
        // Arrange
        var request = new CreateTaskRequest(title == "LONG" ? new string('x', 101) : title, new string('x', length), past ? new(2026, 11, 29) : null);
        // Act
        var result = await CreateService().CreateAsync(request, default);
        // Assert
        Assert.Equal(ResultKind.Validation, result.Kind);
        Assert.Contains(field, result.Errors.Keys);
        await repository.DidNotReceive().AddAsync(Arg.Any<TaskItem>(), default);
    }

    [Fact]
    public async Task Create_MultipleInvalidFields_ReturnsAllErrors()
    {
        // Arrange
        var request = new CreateTaskRequest(" ", new string('x', 501), new(2026, 11, 29));
        // Act
        var result = await CreateService().CreateAsync(request, default);
        // Assert
        Assert.Equal(3, result.Errors.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Operations_OwnOrForeignTask_RespectOwnership(bool own)
    {
        // Arrange
        user.UserId.Returns(Guid.NewGuid());
        var task = new TaskItem { Id = 1, Title = "Existing", UserId = own ? user.UserId : Guid.NewGuid(), CreatedAtUtc = now.UtcDateTime.AddDays(-1) };
        repository.FindAsync(1, user.UserId, default).Returns(own ? task : null);
        var service = CreateService();
        // Act
        var get = await service.GetAsync(1, default);
        var update = await service.UpdateAsync(1, new("Updated", null, Status.Done, new(2020, 1, 1)), default);
        var delete = await service.DeleteAsync(1, default);
        // Assert
        var expected = own ? ResultKind.Success : ResultKind.NotFound;
        Assert.Equal(expected, get.Kind);
        Assert.Equal(expected, update.Kind);
        Assert.Equal(expected, delete.Kind);
        if (own)
        {
            Assert.Equal(Status.Done, update.Value!.Status);
            Assert.Equal(now.UtcDateTime, update.Value.UpdatedAtUtc);
            await repository.Received(1).DeleteAsync(task, default);
        }
        else
        {
            await repository.DidNotReceive().UpdateAsync(Arg.Any<TaskItem>(), default);
            await repository.DidNotReceive().DeleteAsync(Arg.Any<TaskItem>(), default);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData(99)]
    public async Task Update_InvalidStatus_ReturnsValidation(int? status)
    {
        // Arrange
        repository.FindAsync(1, user.UserId, default).Returns(new TaskItem { Title = "Existing" });
        // Act
        var result = await CreateService().UpdateAsync(1, new("Valid", null, (Status?)status, null), default);
        // Assert
        Assert.Contains("status", result.Errors.Keys);
    }

    [Fact]
    public async Task Update_MultipleInvalidFields_ReturnsAllErrorsWithoutSaving()
    {
        // Arrange
        repository.FindAsync(1, user.UserId, default).Returns(new TaskItem { Title = "Existing" });
        // Act
        var result = await CreateService().UpdateAsync(1, new(new string('x', 101), new string('x', 501), (Status)99, null), default);
        // Assert
        Assert.Equal(3, result.Errors.Count);
        await repository.DidNotReceive().UpdateAsync(Arg.Any<TaskItem>(), default);
    }

    [Theory]
    [InlineData(0, 20, null)]
    [InlineData(1, 0, null)]
    [InlineData(1, 101, null)]
    [InlineData(1, 20, 99)]
    public async Task List_InvalidQuery_ReturnsValidation(int page, int pageSize, int? status)
    {
        // Arrange
        var service = CreateService();
        // Act
        var result = await service.ListAsync((Status?)status, page, pageSize, default);
        // Assert
        Assert.Equal(ResultKind.Validation, result.Kind);
    }

    [Fact]
    public async Task List_ValidQuery_PassesUserFilterAndPagination()
    {
        // Arrange
        user.UserId.Returns(Guid.NewGuid());
        repository.ListAsync(user.UserId, Status.Done, 2, 3, default).Returns(new TaskPage([], 4));
        // Act
        var result = await CreateService().ListAsync(Status.Done, 2, 3, default);
        // Assert
        Assert.Equal(4, result.Value!.TotalCount);
        Assert.Equal(2, result.Value.Page);
        Assert.Equal(3, result.Value.PageSize);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

```

### tests/TaskManagement.Infrastructure.Tests/RepositoryTests.cs

```csharp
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

```

## 5. README.md

````markdown
# Task Management API

A .NET 10 controller-based API with EF Core 10 SQLite storage, Clean Architecture, and xUnit tests.

## Setup and run

Install the .NET 10 SDK. From this `Output` directory:

```sh
dotnet restore TaskManagement.slnx
dotnet build TaskManagement.slnx
dotnet run --project src/TaskManagement.Api --urls http://localhost:5080
```

The application creates `tasks.db` in the API working directory automatically and seeds it on first startup. Configure `ConnectionStrings:Tasks` in `src/TaskManagement.Api/appsettings.json`, or override it with the `ConnectionStrings__Tasks` environment variable. `EnsureCreated` is intended for this demo's fresh database; schema evolution requires migrations or a new database.

## Demo users

| User | Email | X-User-Id |
| --- | --- | --- |
| Alex Demo | alex@example.test | 11111111-1111-1111-1111-111111111111 |
| Sam Demo | sam@example.test | 22222222-2222-2222-2222-222222222222 |

Alex receives three sample tasks; Sam starts with none. Restarting preserves changes and does not recreate deleted tasks. Header identification is a demo convention; anyone who knows a user ID can impersonate that user. Replace `ICurrentUser` and the identification middleware when introducing authentication.

## Endpoint examples

These commands use Bash syntax. On Windows, run them in Git Bash/WSL, or use `curl.exe` with the equivalent PowerShell quoting. Replace `4` with the ID returned by POST. Requests and responses use camelCase; statuses are `Todo`, `InProgress`, or `Done` strings.

```sh
# List (status is optional; page defaults to 1, pageSize to 20, maximum 100)
curl -i 'http://localhost:5080/api/tasks?status=Todo&page=1&pageSize=20' -H 'X-User-Id: 11111111-1111-1111-1111-111111111111'

# Create; response includes Location and the generated ID
curl -i http://localhost:5080/api/tasks -H 'X-User-Id: 11111111-1111-1111-1111-111111111111' -H 'Content-Type: application/json' -d '{"title":"Prepare demo","description":"Walk through the API","dueDate":"2099-01-01"}'

# Get
curl -i http://localhost:5080/api/tasks/4 -H 'X-User-Id: 11111111-1111-1111-1111-111111111111'

# Replace editable fields
curl -i -X PUT http://localhost:5080/api/tasks/4 -H 'X-User-Id: 11111111-1111-1111-1111-111111111111' -H 'Content-Type: application/json' -d '{"title":"Prepare demo","description":null,"status":"Done","dueDate":null}'

# Delete
curl -i -X DELETE http://localhost:5080/api/tasks/4 -H 'X-User-Id: 11111111-1111-1111-1111-111111111111'
```

Lists return `{ "items": [...], "page": 1, "pageSize": 20, "totalCount": 3 }`, ordered by due date (null last), then ID. A task contains `id`, `title`, `description`, `status`, `dueDate`, `userId`, `createdAtUtc`, and `updatedAtUtc`.

Missing, malformed, multiple, or nonexistent user identifiers return 401. Other users' tasks and missing IDs return 404. Invalid inputs return 400 with a field-keyed `errors` map. All error bodies use ProblemDetails, and unexpected errors return a generic 500 without internal exception details.

## Tests

```sh
dotnet test TaskManagement.slnx
```

Tests were written before implementation. The first application test compilation failed because its service and domain types did not yet exist. Tests use explicit Arrange/Act/Assert comments, NSubstitute repositories and services, and a fixed TimeProvider. Repository tests keep an in-memory SQLite connection open; the API test class creates an isolated temporary file database and removes it and its journal files on disposal. HTTP tests cover authorization, ownership, JSON errors, validation, pagination/filtering, generic 500 responses, and a complete CRUD lifecycle.

Nullable reference types and warnings-as-errors are enabled for every project. Packages are pinned; EF Core and MVC.Testing use .NET 10.0.11. No additional application libraries are used beyond the requested stack and its transitive dependencies.

## Design decisions

- Domain contains only entities/enums; Application depends only on Domain. Infrastructure implements persistence interfaces, and API is the composition root.
- Application services enforce all business validation and pass the current user ID into every task lookup; SQL applies the ownership filter before materializing results.
- A request-scoped `ICurrentUser` reads the header in its API adapter. Middleware checks user existence before MVC model binding, keeping controllers and services independent of headers.
- Title length is measured after trimming. Description length is measured as supplied; nonblank descriptions retain their spacing, and blank descriptions become null.
- PUT replaces editable fields, requires status, and permits any past due date on existing tasks. Missing optional fields clear their values. Unknown JSON fields are ignored, so client-supplied IDs/timestamps never affect persistence.
- All business errors are accumulated for successfully bound requests; malformed JSON/type errors are reported by MVC before the business layer runs. Validation keys use camelCase and root JSON errors use `body`.
- Missing/foreign tasks take precedence over business validation on PUT. Both produce identical 404 responses for syntactically valid bodies.
- UTC comes from TimeProvider. SQLite reads explicitly restore DateTimeKind.Utc; DateOnly uses System.Text.Json's ISO date support. New-task validation includes today's UTC date.
- Pagination is bounded to 100 items and rejects offsets beyond Int32 capacity. Count and page queries are separate, so concurrent writes may change totals between queries; writes use last-writer-wins semantics.
- Transactional initial seeding accompanies user creation, avoiding resurrection of deleted sample tasks. EnsureCreated and header identity suit the requested demo scope; production deployment needs schema migration and real authentication.

## Deliverables

`DELIVERABLES.md` contains the project tree, exact recreation commands, every source file, every test file, this README, and design decisions in the requested order. `CREATE.md` contains the CLI commands separately. The actual solution and all editable source files are alongside these documents.

````

## 6. Design decisions

- Domain contains only entities/enums; Application depends only on Domain. Infrastructure implements persistence interfaces, and API is the composition root.
- Application services enforce all business validation and pass the current user ID into every task lookup; SQL applies the ownership filter before materializing results.
- A request-scoped `ICurrentUser` reads the header in its API adapter. Middleware checks user existence before MVC model binding, keeping controllers and services independent of headers.
- Title length is measured after trimming. Description length is measured as supplied; nonblank descriptions retain their spacing, and blank descriptions become null.
- PUT replaces editable fields, requires status, and permits any past due date on existing tasks. Missing optional fields clear their values. Unknown JSON fields are ignored, so client-supplied IDs/timestamps never affect persistence.
- All business errors are accumulated for successfully bound requests; malformed JSON/type errors are reported by MVC before the business layer runs. Validation keys use camelCase and root JSON errors use `body`.
- Missing/foreign tasks take precedence over business validation on PUT. Both produce identical 404 responses for syntactically valid bodies.
- UTC comes from TimeProvider. SQLite reads explicitly restore DateTimeKind.Utc; DateOnly uses System.Text.Json's ISO date support. New-task validation includes today's UTC date.
- Pagination is bounded to 100 items and rejects offsets beyond Int32 capacity. Count and page queries are separate, so concurrent writes may change totals between queries; writes use last-writer-wins semantics.
- Transactional initial seeding accompanies user creation, avoiding resurrection of deleted sample tasks. EnsureCreated and header identity suit the requested demo scope; production deployment needs schema migration and real authentication.
