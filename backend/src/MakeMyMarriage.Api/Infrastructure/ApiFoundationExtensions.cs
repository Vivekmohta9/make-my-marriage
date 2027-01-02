using Microsoft.AspNetCore.Mvc;

namespace MakeMyMarriage.Api.Infrastructure;

public static class ApiFoundationExtensions
{
    public static IServiceCollection AddApiFoundation(this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                var problem = context.ProblemDetails;
                var statusCode = problem.Status ?? context.HttpContext.Response.StatusCode;
                problem.Type ??= "about:blank";
                problem.Extensions.TryAdd("code", ApiProblemDetails.GetCode(statusCode));
                problem.Extensions["traceId"] = ApiProblemDetails.GetTraceId(context.HttpContext);
            };
        });
        services.AddExceptionHandler<ApiExceptionHandler>();
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var problem = new ValidationProblemDetails(context.ModelState)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Request validation failed",
                    Type = "about:blank"
                };
                problem.Extensions["code"] = "VALIDATION_FAILED";
                problem.Extensions["traceId"] = ApiProblemDetails.GetTraceId(context.HttpContext);

                return new BadRequestObjectResult(problem)
                {
                    ContentTypes = { "application/problem+json" }
                };
            };
        });

        return services;
    }
}
