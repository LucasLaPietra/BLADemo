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
