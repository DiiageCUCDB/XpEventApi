using DatabaseExtensions.Domain.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DatabaseExtensions.Api.Filters;

/// <summary>Maps expected business failures to the same HTTP codes/body as the NestJS filter.</summary>
public sealed class DomainExceptionFilter(ILogger<DomainExceptionFilter> logger) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not DomainError error) return;

        var (status, slug) = error.Kind switch
        {
            DomainErrorKind.NotFound => (StatusCodes.Status404NotFound, "not_found"),
            DomainErrorKind.Conflict => (StatusCodes.Status409Conflict, "conflict"),
            DomainErrorKind.Invalid => (StatusCodes.Status422UnprocessableEntity, "invalid"),
            DomainErrorKind.Forbidden => (StatusCodes.Status403Forbidden, "forbidden"),
            DomainErrorKind.Unauthorized => (StatusCodes.Status401Unauthorized, "unauthorized"),
            _ => (StatusCodes.Status400BadRequest, "invalid"),
        };

        if (status >= 500) logger.LogError(context.Exception, "Domain error");
        context.Result = new ObjectResult(new { error = slug, message = error.Message }) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}
