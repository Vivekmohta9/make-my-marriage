using MakeMyMarriage.Infrastructure.Persistence.MongoDB;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Driver;

namespace MakeMyMarriage.IntegrationTests.Api;

public sealed class MongoReadinessHealthCheckTests
{
    [Fact]
    public async Task ReadinessReturnsUnhealthyWhenMongoDbIsUnavailable()
    {
        var settings = MongoClientSettings.FromConnectionString(
            "mongodb://127.0.0.1:1/?directConnection=true&serverSelectionTimeoutMS=300");
        using var client = new MongoClient(settings);
        var check = new MongoDbReadinessHealthCheck(
            client.GetDatabase("readiness_test"),
            NullLogger<MongoDbReadinessHealthCheck>.Instance);

        var isReady = await check.IsReadyAsync();

        Assert.False(isReady);
    }

    [Fact]
    public async Task ReadinessPropagatesCallerCancellation()
    {
        var settings = MongoClientSettings.FromConnectionString(
            "mongodb://127.0.0.1:1/?directConnection=true&serverSelectionTimeoutMS=300");
        using var client = new MongoClient(settings);
        var check = new MongoDbReadinessHealthCheck(
            client.GetDatabase("readiness_test"),
            NullLogger<MongoDbReadinessHealthCheck>.Instance);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => check.IsReadyAsync(cancellation.Token));
    }
}
