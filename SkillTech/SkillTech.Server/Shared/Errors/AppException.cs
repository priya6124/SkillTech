namespace SkillTech.Server.Shared.Errors;

/// <summary>
/// Exception carrying a structured <see cref="AppError"/> and optional field validation errors
/// for translation into RFC 9457 ProblemDetails by <c>GlobalExceptionMiddleware</c>.
/// </summary>
public sealed class AppException : Exception
{
    public AppException(
        AppError error,
        IReadOnlyDictionary<string, string[]>? validationErrors = null,
        Exception? innerException = null)
        : base(error.Message, innerException)
    {
        Error = error;
        ValidationErrors = validationErrors;
    }

    public AppError Error { get; }
    public IReadOnlyDictionary<string, string[]>? ValidationErrors { get; }
}
