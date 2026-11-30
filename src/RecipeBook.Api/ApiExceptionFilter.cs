using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using RecipeBook.Application;
using RecipeBook.Domain;

namespace RecipeBook.Api;

public sealed class ApiExceptionFilter(ILogger<ApiExceptionFilter> logger) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var status = context.Exception switch
        {
            RuleException => 400, CredentialsException => 401, ForbiddenException => 403,
            MissingException => 404, ConflictException => 409, _ => 0
        };
        if (status == 0) return;
        logger.LogWarning("Request rejected with {ErrorType} and status {StatusCode}", context.Exception.GetType().Name, status);
        context.Result = new ObjectResult(new ProblemDetails { Status = status, Title = context.Exception.Message }) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}
