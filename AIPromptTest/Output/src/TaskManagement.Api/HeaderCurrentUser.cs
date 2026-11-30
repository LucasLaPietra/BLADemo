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
