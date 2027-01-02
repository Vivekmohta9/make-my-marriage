using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MakeMyMarriage.Api.Infrastructure;

public static class HealthResponseWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        var status = report.Status == HealthStatus.Healthy ? "healthy" : "unavailable";
        return JsonSerializer.SerializeAsync(
            context.Response.Body,
            new HealthResponse(status),
            JsonOptions,
            context.RequestAborted);
    }

    private sealed record HealthResponse(string Status);
}
