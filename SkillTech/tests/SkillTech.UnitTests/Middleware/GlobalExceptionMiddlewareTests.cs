using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using SkillTech.Server.Middleware;
using SkillTech.Server.Shared.Errors;

namespace SkillTech.UnitTests.Middleware;

public class GlobalExceptionMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WhenAppExceptionValidationThrown_Returns400ProblemDetailsWithErrors()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/v1/auth/register";
        context.Response.Body = new MemoryStream();

        var validationErrors = new Dictionary<string, string[]>
        {
            ["Email"] = ["Email is required."]
        };

        var middleware = new GlobalExceptionMiddleware(
            _ => throw new AppException(AppError.Validation("VALIDATION_FAILED", "Validation failed."), validationErrors),
            NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.StartsWith("application/problem+json", context.Response.ContentType);

        context.Response.Body.Position = 0;
        using var doc = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal(400, doc.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("VALIDATION_FAILED", doc.RootElement.GetProperty("code").GetString());
        Assert.True(doc.RootElement.TryGetProperty("traceId", out _));
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errorsProp));
        Assert.Equal("Email is required.", errorsProp.GetProperty("Email")[0].GetString());
    }

    [Fact]
    public async Task InvokeAsync_WhenUnhandledExceptionThrown_Returns500WithoutStackTraceOrSecretDetail()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/v1/bookings";
        context.Response.Body = new MemoryStream();

        var middleware = new GlobalExceptionMiddleware(
            _ => throw new InvalidOperationException("Sensitive SQL connection detail should not leak"),
            NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);

        context.Response.Body.Position = 0;
        var bodyText = await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.DoesNotContain("Sensitive SQL connection detail", bodyText);
        Assert.DoesNotContain("InvalidOperationException", bodyText);

        using var doc = JsonDocument.Parse(bodyText);
        Assert.Equal("INTERNAL_SERVER_ERROR", doc.RootElement.GetProperty("code").GetString());
        Assert.Equal("An unexpected error occurred. Please try again later.", doc.RootElement.GetProperty("detail").GetString());
    }

    [Theory]
    [InlineData(ErrorType.Unauthorized, 401)]
    [InlineData(ErrorType.Forbidden, 403)]
    [InlineData(ErrorType.NotFound, 404)]
    [InlineData(ErrorType.Conflict, 409)]
    public async Task InvokeAsync_WhenAppExceptionWithErrorTypeThrown_MapsExpectedStatusCode(ErrorType errorType, int expectedStatus)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var middleware = new GlobalExceptionMiddleware(
            _ => throw new AppException(new AppError("TEST_CODE", "Test message", errorType)),
            NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(expectedStatus, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_WhenRequestAborted_DoesNotThrowOnCancelledToken()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var context = new DefaultHttpContext { RequestAborted = cts.Token };
        context.Response.Body = new MemoryStream();

        var middleware = new GlobalExceptionMiddleware(
            _ => throw new OperationCanceledException(cts.Token),
            NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);
    }
}
