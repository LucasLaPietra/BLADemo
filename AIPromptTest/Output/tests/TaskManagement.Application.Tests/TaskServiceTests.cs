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
