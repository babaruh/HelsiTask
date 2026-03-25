using System.ComponentModel.DataAnnotations;
using HelsiTask.Api.CurrentUser;
using HelsiTask.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace HelsiTask.Tests;

public class CurrentUserMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_SetsUserIdForValidHeader()
    {
        var userId = Guid.NewGuid();
        var context = new DefaultHttpContext
        {
            Request =
            {
                Path = "/api/task-lists",
                Headers =
                {
                    [CurrentUserMiddleware.HeaderName] = userId.ToString()
                }
            }
        };
        var accessor = new CurrentUserAccessor();
        var middleware = new CurrentUserMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context, accessor);

        Assert.Equal(userId, accessor.UserId);
    }

    [Fact]
    public async Task InvokeAsync_RejectsMissingHeader()
    {
        var context = new DefaultHttpContext
        {
            Request =
            {
                Path = "/api/task-lists"
            }
        };
        var accessor = new CurrentUserAccessor();
        var middleware = new CurrentUserMiddleware(_ => Task.CompletedTask);

        var error = await Assert.ThrowsAsync<ValidationException>(() => middleware.InvokeAsync(context, accessor));

        Assert.Equal("X-User-Id header is required.", error.Message);
    }

    [Fact]
    public async Task InvokeAsync_RejectsInvalidGuid()
    {
        var context = new DefaultHttpContext
        {
            Request =
            {
                Path = "/api/task-lists",
                Headers =
                {
                    [CurrentUserMiddleware.HeaderName] = "not-a-guid"
                }
            }
        };
        var accessor = new CurrentUserAccessor();
        var middleware = new CurrentUserMiddleware(_ => Task.CompletedTask);

        var error = await Assert.ThrowsAsync<ValidationException>(() => middleware.InvokeAsync(context, accessor));

        Assert.Equal("X-User-Id header must be a non-empty GUID.", error.Message);
    }
}
