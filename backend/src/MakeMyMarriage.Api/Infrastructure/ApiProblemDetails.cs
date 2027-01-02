using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace MakeMyMarriage.Api.Infrastructure;

public static class ApiProblemDetails
{
    private static readonly object TraceIdItemKey = new();

    public static string GetTraceId(HttpContext context) =>
        context.Items.TryGetValue(TraceIdItemKey, out var requestTraceId) && requestTraceId is string traceId
            ? traceId
            : Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;

    public static string BeginRequest(HttpContext context)
    {
        var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
        context.Items[TraceIdItemKey] = traceId;
        return traceId;
    }

    public static string GetCode(int? statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "MALFORMED_REQUEST",
        StatusCodes.Status401Unauthorized => "AUTH_REQUIRED",
        StatusCodes.Status403Forbidden => "FORBIDDEN",
        StatusCodes.Status404NotFound => "NOT_FOUND",
        StatusCodes.Status409Conflict => "CONFLICT",
        StatusCodes.Status413PayloadTooLarge => "FILE_TOO_LARGE",
        StatusCodes.Status415UnsupportedMediaType => "UNSUPPORTED_MEDIA_TYPE",
        StatusCodes.Status422UnprocessableEntity => "BUSINESS_RULE_VIOLATION",
        StatusCodes.Status428PreconditionRequired => "VERSION_REQUIRED",
        StatusCodes.Status429TooManyRequests => "RATE_LIMITED",
        StatusCodes.Status503ServiceUnavailable => "SERVICE_UNAVAILABLE",
        _ => "INTERNAL_ERROR"
    };

    public static ProblemDetails Create(HttpContext context, int statusCode, string title, string code) =>
        new()
        {
            Status = statusCode,
            Title = title,
            Type = "about:blank",
            Extensions =
            {
                ["code"] = code,
                ["traceId"] = GetTraceId(context)
            }
        };
}
