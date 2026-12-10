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
            var (statusCode, message) = exception switch
            {
                EntityNotFoundException => (StatusCodes.Status404NotFound, "Entity Not Found."),
                UserCredentialsValidationException => (StatusCodes.Status400BadRequest, "Register validation data invalid."),
                UserNotFoundException => (StatusCodes.Status404NotFound, "Requested user wasn't found."),
                _ => (StatusCodes.Status500InternalServerError, "Interal Server Error")
            };

            ProblemDetails details = new ProblemDetails
            {
                Title = message,
                Status = statusCode,
                Detail = exception.Message
            };

            // BaseException? baseException = exception as BaseException;
            // if (baseException is not null)
            // {
            //     using var scope = logger.BeginScope(baseException.ScopeValues);
            // }
            logger.LogError(exception, "{ErrorMessage}", message);
            httpContext.Response.StatusCode = statusCode;
            await httpContext.Response.WriteAsJsonAsync(details, cancellationToken);
            return true;

        }
    }
}