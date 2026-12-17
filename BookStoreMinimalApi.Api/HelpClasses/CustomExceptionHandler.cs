using BookStoreMinimalApi.Application.Exceptions;
using BookStoreMinimalApi.Domain.Exceptions;
using BookStoreMinimalApi.Domain.Exceptions.Users;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Serilog.Context;

namespace BookStoreMinimalApi.Api
{
    public class CustomExceptionHandler(ILogger<CustomExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            var (statusCode, message, scopeValues) = exception switch
            {
                EntityNotFoundException ex => (StatusCodes.Status404NotFound, "Entity Not Found.", ex.Scope),
                UserCredentialsValidationException ex => (StatusCodes.Status400BadRequest, "Register validation data invalid.", ex.Scope),
                UserNotFoundException ex => (StatusCodes.Status404NotFound, "Requested user wasn't found.", ex.Scope),
                _ => (StatusCodes.Status500InternalServerError, "Interal Server Error", null)
            };

            ProblemDetails details = new ProblemDetails
            {
                Title = message,
                Status = statusCode,
                Detail = exception.Message
            };

            using (logger.BeginScope(scopeValues!))
            {
                logger.LogError(exception, "{ErrorMessage}", message);
            }

            httpContext.Response.StatusCode = statusCode;
            await httpContext.Response.WriteAsJsonAsync(details, cancellationToken);
            return true;

        }
    }
}