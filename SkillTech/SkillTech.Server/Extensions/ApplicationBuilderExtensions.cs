using SkillTech.Server.Middleware;

namespace SkillTech.Server.Extensions;

/// <summary>
/// Centralizes HTTP request pipeline composition and integration hooks for cross-cutting middleware.
/// </summary>
public static class ApplicationBuilderExtensions
{
    /// <summary>
    /// Registers Pradeep's RFC 9457 ProblemDetails global exception-handling middleware early in the pipeline.
    /// </summary>
    public static IApplicationBuilder UseGlobalExceptionHandling(this IApplicationBuilder app)
    {
        app.UseMiddleware<GlobalExceptionMiddleware>();
        return app;
    }

    /// <summary>
    /// Enables Arun's authentication middleware before ASP.NET Core authorization.
    /// </summary>
    public static IApplicationBuilder UseSkillTechSecurity(this IApplicationBuilder app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }
    // Swagger middleware configuration
    public static WebApplication UseSwaggerDocumentation(
        this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        return app;
    }
}
