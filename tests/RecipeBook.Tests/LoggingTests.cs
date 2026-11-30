using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.Logging;
using RecipeBook.Api;

namespace RecipeBook.Tests;

public class LoggingTests
{
    [Theory]
    [InlineData(200, LogLevel.Information)]
    [InlineData(401, LogLevel.Warning)]
    [InlineData(500, LogLevel.Error)]
    public async Task Request_logs_include_status_timing_and_correlation_without_sensitive_data(int status, LogLevel level)
    {
        var logger = new CaptureLogger<RequestLoggingMiddleware>();
        var context = new DefaultHttpContext();
        context.TraceIdentifier = "test-trace";
        context.Request.Method = "POST";
        context.Request.Path = "/api/auth/login";
        context.Request.QueryString = new QueryString("?password=secret-query");
        context.Request.Headers.Cookie = "session=secret-cookie";
        context.Request.Headers.Authorization = "Bearer secret-token";
        context.Request.Body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("secret-body"));
        context.SetEndpoint(new RouteEndpoint(_ => Task.CompletedTask,
            RoutePatternFactory.Parse("api/auth/login"), 0, EndpointMetadataCollection.Empty, "Login"));
        var middleware = new RequestLoggingMiddleware(c => { c.Response.StatusCode = status; return Task.CompletedTask; }, logger);

        await middleware.InvokeAsync(context);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(level, entry.Level);
        Assert.Equal(status, entry.Fields["StatusCode"]);
        Assert.Equal("POST", entry.Fields["Method"]);
        Assert.Equal("api/auth/login", entry.Fields["Route"]);
        Assert.IsType<double>(entry.Fields["ElapsedMs"]);
        Assert.Equal("test-trace", logger.Scope["TraceId"]);
        Assert.DoesNotContain("secret", entry.Message);
    }

    [Fact]
    public async Task Unexpected_exception_is_logged_as_500_and_rethrown()
    {
        var logger = new CaptureLogger<RequestLoggingMiddleware>();
        var middleware = new RequestLoggingMiddleware(_ => throw new InvalidOperationException("private failure details"), logger);
        await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(new DefaultHttpContext()));
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(500, entry.Fields["StatusCode"]);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.DoesNotContain("private failure details", entry.Message);
    }

    private sealed class CaptureLogger<T> : ILogger<T>
    {
        public record Entry(LogLevel Level, string Message, Dictionary<string, object?> Fields);
        public List<Entry> Entries { get; } = [];
        public Dictionary<string, object?> Scope { get; private set; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            Scope = ((IEnumerable<KeyValuePair<string, object?>>)state).ToDictionary(pair => pair.Key, pair => pair.Value);
            return null;
        }
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel level, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add(new Entry(level, formatter(state, exception),
                ((IEnumerable<KeyValuePair<string, object?>>)state!).ToDictionary(pair => pair.Key, pair => pair.Value)));
    }
}
