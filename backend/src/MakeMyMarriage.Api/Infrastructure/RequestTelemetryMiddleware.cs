using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace MakeMyMarriage.Api.Infrastructure;

public sealed class RequestTelemetryMiddleware(
    RequestDelegate next,
    ILogger<RequestTelemetryMiddleware> logger)
{
    private static readonly Meter Meter = new("MakeMyMarriage.Api");
    private static readonly Histogram<double> RequestDuration =
        Meter.CreateHistogram<double>("http.server.request.duration", "ms");

    public async Task InvokeAsync(HttpContext context)
    {
        var traceId = ApiProblemDetails.BeginRequest(context);
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Request-Id"] = traceId;
            return Task.CompletedTask;
        });

        var startedAt = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
        }
        finally
        {
            var elapsedMilliseconds = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
            if (!context.RequestAborted.IsCancellationRequested)
            {
                var endpoint = context.GetEndpoint()?.DisplayName ?? "unmatched";
                logger.LogInformation(
                    "HTTP {Method} endpoint {Endpoint} responded {StatusCode} in {ElapsedMilliseconds} ms; trace {TraceId}.",
                    context.Request.Method,
                    endpoint,
                    context.Response.StatusCode,
                    elapsedMilliseconds,
                    traceId);
                RequestDuration.Record(elapsedMilliseconds,
                    new KeyValuePair<string, object?>("http.request.method", context.Request.Method),
                    new KeyValuePair<string, object?>("http.response.status_code", context.Response.StatusCode));
            }
        }
    }
}
