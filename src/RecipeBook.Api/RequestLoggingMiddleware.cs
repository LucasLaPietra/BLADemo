using System.Diagnostics;
using Microsoft.AspNetCore.Routing;

namespace RecipeBook.Api;

public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        using var scope = logger.BeginScope(new Dictionary<string, object> { ["TraceId"] = context.TraceIdentifier });
        var start = Stopwatch.GetTimestamp();
        var unhandled = false;
        try { await next(context); }
        catch { unhandled = true; throw; }
        finally
        {
            var status = unhandled ? 500 : context.Response.StatusCode;
            var level = status >= 500 ? LogLevel.Error : status >= 400 ? LogLevel.Warning : LogLevel.Information;
            // Route templates avoid recording query strings, raw paths, headers or bodies.
            var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "(unmatched)";
            logger.Log(level, "HTTP {Method} {Route} returned {StatusCode} in {ElapsedMs} ms",
                context.Request.Method, route, status, Math.Round(Stopwatch.GetElapsedTime(start).TotalMilliseconds, 2));
        }
    }
}
