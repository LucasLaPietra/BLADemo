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
