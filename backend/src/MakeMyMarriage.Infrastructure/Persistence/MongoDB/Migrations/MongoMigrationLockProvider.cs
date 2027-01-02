using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;

namespace MakeMyMarriage.Infrastructure.Persistence.MongoDB.Migrations;

public sealed class MongoMigrationLockProvider(
    IMongoDatabase database,
    ILogger<MongoMigrationLockProvider> logger) : IMongoMigrationLockProvider
{
    public const string CollectionName = "schemaMigrationLocks";
    private const string LockId = "global-schema-migration-lease";
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan RenewalInterval = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan AcquisitionTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(250);

    private IMongoCollection<BsonDocument> Collection => database.GetCollection<BsonDocument>(
        CollectionName,
        new MongoCollectionSettings { WriteConcern = WriteConcern.WMajority });

    public async Task<IMongoMigrationLease> AcquireAsync(CancellationToken cancellationToken)
    {
        using var acquisition = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        acquisition.CancelAfter(AcquisitionTimeout);
        var acquisitionToken = acquisition.Token;

        await MongoMigrationCollections.EnsureCollectionAsync(
            database,
            CollectionName,
            MongoMigrationCollections.MigrationLockValidator,
            acquisitionToken);

        var ownerToken = Guid.NewGuid().ToString("N");
        var deadline = DateTime.UtcNow + AcquisitionTimeout;
        var filterBuilder = Builders<BsonDocument>.Filter;

        while (DateTime.UtcNow < deadline)
        {
            acquisitionToken.ThrowIfCancellationRequested();
            var filter = filterBuilder.Eq("_id", LockId);
            var update = CreateLeaseAcquisitionUpdate(ownerToken, LeaseDuration);

            try
            {
                var lease = await Collection.FindOneAndUpdateAsync(
                    filter,
                    update,
                    new FindOneAndUpdateOptions<BsonDocument> { IsUpsert = true, ReturnDocument = ReturnDocument.After },
                    acquisitionToken);

                if (lease is not null && lease.GetValue("ownerToken", BsonNull.Value).AsString == ownerToken)
                {
                    return new MongoMigrationLease(Collection, ownerToken, logger, RenewalInterval, LeaseDuration);
                }
            }
            catch (MongoCommandException exception) when (exception.Code == 11000)
            {
                // An active lease matched no row; the upsert collided with its unique _id.
            }
            catch (MongoWriteException exception) when (
                exception.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
                // An active lease matched no row; the upsert collided with its unique _id.
            }

            await Task.Delay(RetryDelay, acquisitionToken);
        }

        throw new MongoMigrationLockUnavailableException();
    }

    private static PipelineUpdateDefinition<BsonDocument> CreateLeaseAcquisitionUpdate(
        string ownerToken,
        TimeSpan leaseDuration)
    {
        var missingExpiry = new BsonDocument("$eq", new BsonArray
        {
            new BsonDocument("$type", "$leaseExpiresAt"),
            "missing"
        });
        var canAcquire = new BsonDocument("$or", new BsonArray
        {
            missingExpiry,
            new BsonDocument("$lte", new BsonArray { "$leaseExpiresAt", "$$NOW" })
        });

        return new PipelineUpdateDefinition<BsonDocument>(PipelineDefinition<BsonDocument, BsonDocument>.Create(
            new BsonDocument[]
            {
                new BsonDocument("$set", new BsonDocument
                {
                    ["ownerToken"] = new BsonDocument("$cond", new BsonArray { canAcquire, ownerToken, "$ownerToken" }),
                    ["leaseExpiresAt"] = new BsonDocument("$cond", new BsonArray
                    {
                        canAcquire,
                        new BsonDocument("$dateAdd", new BsonDocument
                        {
                            ["startDate"] = "$$NOW",
                            ["unit"] = "millisecond",
                            ["amount"] = (long)leaseDuration.TotalMilliseconds
                        }),
                        "$leaseExpiresAt"
                    })
                })
            }));
    }

    private sealed class MongoMigrationLease : IMongoMigrationLease
    {
        private readonly IMongoCollection<BsonDocument> _collection;
        private readonly string _ownerToken;
        private readonly ILogger _logger;
        private readonly TimeSpan _renewalInterval;
        private readonly TimeSpan _leaseDuration;
        private readonly CancellationTokenSource _stopRenewal = new();
        private readonly CancellationTokenSource _lost = new();
        private readonly Task _renewalTask;
        private int _disposed;

        public MongoMigrationLease(
            IMongoCollection<BsonDocument> collection,
            string ownerToken,
            ILogger logger,
            TimeSpan renewalInterval,
            TimeSpan leaseDuration)
        {
            _collection = collection;
            _ownerToken = ownerToken;
            _logger = logger;
            _renewalInterval = renewalInterval;
            _leaseDuration = leaseDuration;
            _renewalTask = RenewAsync();
        }

        public CancellationToken LostToken => _lost.Token;

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            _stopRenewal.Cancel();
            await _renewalTask;

            try
            {
                using var releaseTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                await _collection.DeleteOneAsync(
                    Builders<BsonDocument>.Filter.Eq("_id", LockId)
                    & Builders<BsonDocument>.Filter.Eq("ownerToken", _ownerToken),
                    releaseTimeout.Token);
            }
            catch (Exception exception) when (exception is MongoException or TimeoutException or OperationCanceledException)
            {
                _logger.LogWarning(
                    "Could not release the MongoDB migration lease ({FailureType}); it will expire automatically.",
                    exception.GetType().Name);
            }

            _stopRenewal.Dispose();
            _lost.Dispose();
        }

        private async Task RenewAsync()
        {
            using var timer = new PeriodicTimer(_renewalInterval);
            try
            {
                while (await timer.WaitForNextTickAsync(_stopRenewal.Token))
                {
                    var result = await _collection.UpdateOneAsync(
                        Builders<BsonDocument>.Filter.Eq("_id", LockId)
                        & Builders<BsonDocument>.Filter.Eq("ownerToken", _ownerToken),
                        CreateLeaseRenewalUpdate(_leaseDuration),
                        cancellationToken: _stopRenewal.Token);

                    if (result.MatchedCount == 0)
                    {
                        _logger.LogError("MongoDB migration lease ownership was lost.");
                        _lost.Cancel();
                        return;
                    }
                }
            }
            catch (OperationCanceledException) when (_stopRenewal.IsCancellationRequested)
            {
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                _logger.LogError(
                    "MongoDB migration lease renewal failed with {FailureType}.",
                    exception.GetType().Name);
                _lost.Cancel();
            }
        }

        private static PipelineUpdateDefinition<BsonDocument> CreateLeaseRenewalUpdate(
            TimeSpan leaseDuration) => new(PipelineDefinition<BsonDocument, BsonDocument>.Create(
            new BsonDocument[]
            {
                new BsonDocument("$set", new BsonDocument("leaseExpiresAt", new BsonDocument("$dateAdd", new BsonDocument
                {
                    ["startDate"] = "$$NOW",
                    ["unit"] = "millisecond",
                    ["amount"] = (long)leaseDuration.TotalMilliseconds
                })))
            }));
    }
}
