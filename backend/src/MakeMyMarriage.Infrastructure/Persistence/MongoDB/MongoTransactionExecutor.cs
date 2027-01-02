using MongoDB.Driver;

namespace MakeMyMarriage.Infrastructure.Persistence.MongoDB;

public sealed class MongoTransactionExecutor(IMongoClient client)
{
    private static readonly TransactionOptions TransactionOptions = new(
        readConcern: ReadConcern.Snapshot,
        readPreference: ReadPreference.Primary,
        writeConcern: WriteConcern.WMajority);

    public async Task<TResult> ExecuteAsync<TResult>(
        Func<IClientSessionHandle, CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        using var session = await client.StartSessionAsync(cancellationToken: cancellationToken);
        return await session.WithTransactionAsync(
            operation,
            TransactionOptions,
            cancellationToken);
    }
}
