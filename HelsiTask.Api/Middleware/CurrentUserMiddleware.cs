using System.ComponentModel.DataAnnotations;
using HelsiTask.Api.CurrentUser;
using Serilog.Context;

namespace HelsiTask.Api.Middleware;

public class CurrentUserMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-User-Id";
    public const string UserIdItemKey = "CurrentUserId";

    public async Task InvokeAsync(HttpContext context, ICurrentUserAccessor currentUserAccessor)
    {
        using var traceIdScope = LogContext.PushProperty("TraceId", context.TraceIdentifier);
        using var methodScope = LogContext.PushProperty("RequestMethod", context.Request.Method);
        using var pathScope = LogContext.PushProperty("RequestPath", context.Request.Path.Value);

        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(HeaderName, out var headerValue) ||
            string.IsNullOrWhiteSpace(headerValue))
        {
            throw new ValidationException($"{HeaderName} header is required.");
        }

        if (!Guid.TryParse(headerValue, out var userId) || userId == Guid.Empty)
        {
            throw new ValidationException($"{HeaderName} header must be a non-empty GUID.");
        }

        currentUserAccessor.SetUserId(userId);
        context.Items[UserIdItemKey] = userId;

        using var userIdScope = LogContext.PushProperty("UserId", userId);
        await next(context);
    }
}
