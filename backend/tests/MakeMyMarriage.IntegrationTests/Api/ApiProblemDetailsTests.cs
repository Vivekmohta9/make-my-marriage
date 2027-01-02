using MakeMyMarriage.Api.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace MakeMyMarriage.IntegrationTests.Api;

public sealed class ApiProblemDetailsTests
{
    [Fact]
    public async Task UnexpectedExceptionReturnsSafeProblemDetailsWithTraceId()
    {
        using var services = CreateServices();
        using var responseBody = new MemoryStream();
        var context = CreateContext(services, responseBody);
        var handler = CreateHandler(services);
        const string syntheticCredential = "synthetic-connection-password";

        var handled = await handler.TryHandleAsync(
            context,
            new InvalidOperationException($"Failed URI included Password={syntheticCredential}"),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        responseBody.Position = 0;
        using var json = await JsonDocument.ParseAsync(responseBody);
        var root = json.RootElement;

        Assert.Equal("about:blank", root.GetProperty("type").GetString());
        Assert.Equal(500, root.GetProperty("status").GetInt32());
        Assert.Equal("INTERNAL_ERROR", root.GetProperty("code").GetString());
        Assert.Equal(context.TraceIdentifier, root.GetProperty("traceId").GetString());
        Assert.DoesNotContain(syntheticCredential, root.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("stackTrace", root.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task BadRequestExceptionUsesStableStatusCodeAndSafeDetail()
    {
        using var services = CreateServices();
        using var responseBody = new MemoryStream();
        var context = CreateContext(services, responseBody);
        var handler = CreateHandler(services);

        var handled = await handler.TryHandleAsync(
            context,
            new BadHttpRequestException("invalid body", StatusCodes.Status413PayloadTooLarge),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status413PayloadTooLarge, context.Response.StatusCode);
        responseBody.Position = 0;
        using var json = await JsonDocument.ParseAsync(responseBody);
        Assert.Equal("FILE_TOO_LARGE", json.RootElement.GetProperty("code").GetString());
        Assert.DoesNotContain("invalid body", json.RootElement.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void InvalidModelStateProducesConsistentValidationProblemDetails()
    {
        using var services = CreateServices();
        using var responseBody = new MemoryStream();
        var context = CreateContext(services, responseBody);
        var actionContext = new ActionContext(context, new RouteData(), new ActionDescriptor());
        actionContext.ModelState.AddModelError("email", "The email field is required.");
        var factory = services.GetRequiredService<IOptions<ApiBehaviorOptions>>().Value
            .InvalidModelStateResponseFactory;

        var result = Assert.IsType<BadRequestObjectResult>(factory(actionContext));
        var problem = Assert.IsType<ValidationProblemDetails>(result.Value);

        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
        Assert.Equal("VALIDATION_FAILED", problem.Extensions["code"]);
        Assert.Equal(context.TraceIdentifier, problem.Extensions["traceId"]);
        Assert.Contains("email", problem.Errors.Keys);
        Assert.Contains("application/problem+json", result.ContentTypes);
    }

    [Fact]
    public async Task RequestCancellationDoesNotWriteAnErrorResponse()
    {
        using var services = CreateServices();
        using var responseBody = new MemoryStream();
        var context = CreateContext(services, responseBody);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        context.RequestAborted = cancellation.Token;
        var handler = CreateHandler(services);

        var handled = await handler.TryHandleAsync(
            context,
            new OperationCanceledException(),
            CancellationToken.None);

        Assert.False(handled);
        Assert.Equal(0, responseBody.Length);
    }

    [Fact]
    public async Task ExceptionAfterResponseStartedIsNotRewritten()
    {
        using var services = CreateServices();
        using var responseBody = new MemoryStream();
        var context = CreateContext(services, responseBody);
        context.Features.Set<IHttpResponseFeature>(new StartedResponseFeature());
        var handler = CreateHandler(services);

        var handled = await handler.TryHandleAsync(
            context,
            new InvalidOperationException("synthetic failure"),
            CancellationToken.None);

        Assert.False(handled);
        Assert.Equal(0, responseBody.Length);
    }

    [Theory]
    [InlineData(400, "MALFORMED_REQUEST")]
    [InlineData(401, "AUTH_REQUIRED")]
    [InlineData(403, "FORBIDDEN")]
    [InlineData(404, "NOT_FOUND")]
    [InlineData(409, "CONFLICT")]
    [InlineData(422, "BUSINESS_RULE_VIOLATION")]
    [InlineData(428, "VERSION_REQUIRED")]
    [InlineData(429, "RATE_LIMITED")]
    [InlineData(503, "SERVICE_UNAVAILABLE")]
    public void StatusCodesMapToStableApiCodes(int statusCode, string expectedCode)
    {
        Assert.Equal(expectedCode, ApiProblemDetails.GetCode(statusCode));
    }

    private static ServiceProvider CreateServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApiFoundation();
        return services.BuildServiceProvider();
    }

    private static ApiExceptionHandler CreateHandler(IServiceProvider services) =>
        new(
            services.GetRequiredService<IProblemDetailsService>(),
            NullLogger<ApiExceptionHandler>.Instance);

    private static DefaultHttpContext CreateContext(IServiceProvider services, Stream responseBody)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = services,
            TraceIdentifier = "test-trace-id"
        };
        context.Request.Headers.Accept = "application/problem+json";
        context.Response.Body = responseBody;
        return context;
    }

    private sealed class StartedResponseFeature : IHttpResponseFeature
    {
        public int StatusCode { get; set; } = StatusCodes.Status200OK;
        public string? ReasonPhrase { get; set; }
        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
        public Stream Body { get; set; } = Stream.Null;
        public bool HasStarted => true;
        public void OnStarting(Func<object, Task> callback, object state) { }
        public void OnCompleted(Func<object, Task> callback, object state) { }
    }

}
