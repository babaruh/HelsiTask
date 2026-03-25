using System.ComponentModel.DataAnnotations;
using HelsiTask.Core.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace HelsiTask.Api.Middleware;

public class GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            var (status, message) = MapException(ex);
            var userId = context.Items.TryGetValue(CurrentUserMiddleware.UserIdItemKey, out var value) ? value : null;

            if (status >= StatusCodes.Status500InternalServerError)
            {
                logger.LogError(
                    ex,
                    "Unhandled exception for {RequestMethod} {RequestPath}. StatusCode: {StatusCode}, TraceId: {TraceId}, UserId: {UserId}",
                    context.Request.Method,
                    context.Request.Path,
                    status,
                    context.TraceIdentifier,
                    userId);
            }
            else
            {
                logger.LogWarning(
                    "Request failed for {RequestMethod} {RequestPath}. StatusCode: {StatusCode}, TraceId: {TraceId}, UserId: {UserId}, ErrorType: {ErrorType}, Detail: {Detail}",
                    context.Request.Method,
                    context.Request.Path,
                    status,
                    context.TraceIdentifier,
                    userId,
                    ex.GetType().Name,
                    message);
            }

            await WriteErrorAsync(context, status, message);
        }
    }

    private static Task WriteErrorAsync(HttpContext context, int status, string message)
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";

        var problemDetails = new ProblemDetails
        {
            Status = status,
            Title = ReasonPhrases.GetReasonPhrase(status),
            Detail = message,
            Instance = context.Request.Path
        };
        problemDetails.Extensions["traceId"] = context.TraceIdentifier;

        return context.Response.WriteAsJsonAsync(problemDetails);
    }

    private static (int Status, string Message) MapException(Exception ex)
    {
        return ex switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, ex.Message),
            ForbiddenException => (StatusCodes.Status403Forbidden, ex.Message),
            ConflictException => (StatusCodes.Status409Conflict, ex.Message),
            ValidationException or ArgumentException => (StatusCodes.Status400BadRequest, ex.Message),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
        };
    }
}
