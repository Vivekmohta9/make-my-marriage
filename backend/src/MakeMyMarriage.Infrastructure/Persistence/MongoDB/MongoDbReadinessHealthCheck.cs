using MakeMyMarriage.Application.Health;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;

namespace MakeMyMarriage.Infrastructure.Persistence.MongoDB;

public sealed class MongoDbReadinessHealthCheck(
    IMongoDatabase database,
    ILogger<MongoDbReadinessHealthCheck> logger) : IMongoReadinessProbe
{
    private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(2);

    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(CheckTimeout);

        try
        {
            await database.RunCommandAsync<BsonDocument>(
                new BsonDocument("ping", 1),
                cancellationToken: timeout.Token);

            var hello = await database.Client.GetDatabase("admin").RunCommandAsync<BsonDocument>(
                new BsonDocument("hello", 1),
                cancellationToken: timeout.Token);

            return hello.TryGetValue("setName", out var setName)
                && setName.IsString
                && !string.IsNullOrWhiteSpace(setName.AsString)
                && hello.TryGetValue("isWritablePrimary", out var isWritablePrimary)
                && isWritablePrimary.IsBoolean
                && isWritablePrimary.AsBoolean;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is MongoException or TimeoutException or OperationCanceledException)
        {
            logger.LogWarning(
                "MongoDB readiness check failed with {FailureType}.",
                exception.GetType().Name);
            return false;
        }
    }
}
