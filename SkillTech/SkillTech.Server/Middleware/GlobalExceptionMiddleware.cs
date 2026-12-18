using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SkillTech.Server.Shared.Errors;

namespace SkillTech.Server.Middleware;

/// <summary>
/// Global exception-handling middleware (Pradeep) that translates unhandled exceptions
/// into RFC 9457 ProblemDetails responses with traceId and stable application error codes.
/// </summary>
public sealed class GlobalExceptionMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                _logger.LogWarning(
                    ex,
                    "Response already started before global exception handling for {Method} {Path}.",
                    context.Request.Method,
                    context.Request.Path.Value);
                throw;
            }

            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
        var (statusCode, title, detail, errorCode, validationErrors) = MapException(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Unhandled exception {ErrorCode} ({StatusCode}) on {Method} {Path} [TraceId: {TraceId}]",
                errorCode,
                statusCode,
                context.Request.Method,
                context.Request.Path.Value,
                traceId);
        }
        else
        {
            _logger.LogWarning(
                "Request failed with {ErrorCode} ({StatusCode}) on {Method} {Path} [TraceId: {TraceId}]",
                errorCode,
                statusCode,
                context.Request.Method,
                context.Request.Path.Value,
                traceId);
        }

        var problemDetails = new ProblemDetails
        {
            Type = $"https://httpstatuses.com/{statusCode}",
            Title = title,
            Status = statusCode,
            Detail = detail,
            Instance = context.Request.Path.Value
        };

        problemDetails.Extensions["traceId"] = traceId;
        problemDetails.Extensions["code"] = errorCode;

        if (validationErrors is not null && validationErrors.Count > 0)
        {
            problemDetails.Extensions["errors"] = validationErrors;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        if (context.RequestAborted.IsCancellationRequested)
        {
            return;
        }

        await context.Response.WriteAsync(
            JsonSerializer.Serialize(problemDetails, JsonOptions),
            context.RequestAborted);
    }

    private static (
        int StatusCode,
        string Title,
        string Detail,
        string ErrorCode,
        IReadOnlyDictionary<string, string[]>? ValidationErrors) MapException(Exception exception)
    {
        return exception switch
        {
            AppException appEx => (
                MapStatusCode(appEx.Error.Type),
                MapTitle(appEx.Error.Type),
                appEx.Error.Message,
                string.IsNullOrWhiteSpace(appEx.Error.Code) ? "APPLICATION_ERROR" : appEx.Error.Code,
                appEx.ValidationErrors),

            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                "Authentication is required or access was denied.",
                "UNAUTHORIZED",
                null),

            KeyNotFoundException => (
                StatusCodes.Status404NotFound,
                "Resource Not Found",
                "The requested resource was not found.",
                "RESOURCE_NOT_FOUND",
                null),

            ArgumentException argEx => (
                StatusCodes.Status400BadRequest,
                "Invalid Request",
                argEx.Message,
                "INVALID_ARGUMENT",
                null),

            OperationCanceledException => (
                499,
                "Client Closed Request",
                "The request was cancelled.",
                "REQUEST_CANCELLED",
                null),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                "An unexpected error occurred. Please try again later.",
                "INTERNAL_SERVER_ERROR",
                null)
        };
    }

    private static int MapStatusCode(ErrorType errorType) => errorType switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError
    };

    private static string MapTitle(ErrorType errorType) => errorType switch
    {
        ErrorType.Validation => "Validation Failed",
        ErrorType.Unauthorized => "Unauthorized",
        ErrorType.Forbidden => "Forbidden",
        ErrorType.NotFound => "Resource Not Found",
        ErrorType.Conflict => "Conflict",
        _ => "Application Error"
    };
}
