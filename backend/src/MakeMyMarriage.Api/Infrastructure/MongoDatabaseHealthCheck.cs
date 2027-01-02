using MakeMyMarriage.Application.Health;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MakeMyMarriage.Api.Infrastructure;

public sealed class MongoDatabaseHealthCheck(IMongoReadinessProbe readinessProbe) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var isReady = await readinessProbe.IsReadyAsync(cancellationToken);
        return isReady
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("MongoDB is unavailable or not ready for writes.");
    }
}
