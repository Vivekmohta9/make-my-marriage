using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MakeMyMarriage.Api.Infrastructure;

public sealed class ApiExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (httpContext.RequestAborted.IsCancellationRequested || httpContext.Response.HasStarted)
        {
            return false;
        }

        var (statusCode, title, code) = exception switch
        {
            BadHttpRequestException badRequest => MapBadRequest(badRequest.StatusCode),
            TimeoutException => (
                StatusCodes.Status503ServiceUnavailable,
                "Service unavailable",
                "SERVICE_UNAVAILABLE"),
            OperationCanceledException => (
                StatusCodes.Status503ServiceUnavailable,
                "Service unavailable",
                "SERVICE_UNAVAILABLE"),
            _ => (
                StatusCodes.Status500InternalServerError,
                "An unexpected error occurred",
                "INTERNAL_ERROR")
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                "Unhandled API exception type {ExceptionType} for trace {TraceId}.",
                exception.GetType().Name,
                ApiProblemDetails.GetTraceId(httpContext));
        }

        httpContext.Response.StatusCode = statusCode;
        var problem = ApiProblemDetails.Create(httpContext, statusCode, title, code);
        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem
        });

        return true;
    }

    private static (int StatusCode, string Title, string Code) MapBadRequest(int statusCode) => statusCode switch
    {
        StatusCodes.Status413PayloadTooLarge => (
            statusCode,
            "Request content is too large",
            "FILE_TOO_LARGE"),
        StatusCodes.Status415UnsupportedMediaType => (
            statusCode,
            "Unsupported media type",
            "UNSUPPORTED_MEDIA_TYPE"),
        _ => (
            StatusCodes.Status400BadRequest,
            "The request is malformed",
            "MALFORMED_REQUEST")
    };
}
