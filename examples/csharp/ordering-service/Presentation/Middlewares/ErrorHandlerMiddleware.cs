using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Ordering.Domain.Errors;

namespace Ordering.Presentation.Middlewares;

/// <summary>Maps domain exceptions to HTTP status codes.</summary>
public sealed class ErrorHandlerMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context).ConfigureAwait(false);
        }
        catch (Exception error)
        {
            var (status, code, message) = error switch
            {
                OrderNotFoundException notFound => (StatusCodes.Status404NotFound, notFound.Code, notFound.Message),
                DomainException domain => (StatusCodes.Status422UnprocessableEntity, domain.Code, domain.Message),
                _ => (StatusCodes.Status500InternalServerError, "INTERNAL", "Something went wrong."),
            };
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new { code, message }).ConfigureAwait(false);
        }
    }
}
