namespace SkillTech.Server.Shared.Errors;

/// <summary>
/// Categorizes application errors for consistent mapping to HTTP status codes and ProblemDetails.
/// </summary>
public enum ErrorType
{
    Failure = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Unauthorized = 4,
    Forbidden = 5
}

/// <summary>
/// Represents a structured domain or application error with a stable machine-readable code.
/// </summary>
public sealed record AppError(string Code, string Message, ErrorType Type = ErrorType.Failure)
{
    public static readonly AppError None = new(string.Empty, string.Empty, ErrorType.Failure);
    public static readonly AppError NullValue = new("GENERAL_NULL_VALUE", "A required value was null.", ErrorType.Validation);

    public static AppError Validation(string code, string message) => new(code, message, ErrorType.Validation);
    public static AppError NotFound(string code, string message) => new(code, message, ErrorType.NotFound);
    public static AppError Conflict(string code, string message) => new(code, message, ErrorType.Conflict);
    public static AppError Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);
    public static AppError Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);
}
