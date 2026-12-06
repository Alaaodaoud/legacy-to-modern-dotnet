using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using WorkshopDesk.Domain;

namespace WorkshopDesk.Api.Infrastructure;

/// <summary>
/// Turns domain exceptions into RFC 7807 problem responses, in one place.
/// Controllers stay free of try/catch and every error has the same shape.
/// A filter is used instead of IExceptionHandler because expected business errors
/// should not be logged as "unhandled exceptions" by the exception middleware.
/// Anything that is not a DomainException still reaches that middleware and becomes a 500.
/// </summary>
public sealed class DomainExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not DomainException domain)
        {
            return;
        }

        var (status, title) = domain switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status422UnprocessableEntity, "Business rule violated")
        };

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = domain.Message,
            Instance = context.HttpContext.Request.Path
        };

        context.Result = new ObjectResult(problem)
        {
            StatusCode = status,
            ContentTypes = { "application/problem+json" }
        };
        context.ExceptionHandled = true;
    }
}
