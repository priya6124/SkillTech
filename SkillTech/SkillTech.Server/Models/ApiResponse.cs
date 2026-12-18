namespace SkillTech.Server.Models;

/// <summary>
/// Standard API response envelope matching the API specification (data + traceId).
/// </summary>
public sealed record ApiResponse<T>(T Data, string TraceId);
