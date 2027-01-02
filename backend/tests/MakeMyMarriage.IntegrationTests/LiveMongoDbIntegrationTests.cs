using MakeMyMarriage.Infrastructure;
using MakeMyMarriage.Application.Health;
using MakeMyMarriage.Infrastructure.Persistence.MongoDB.Migrations;
using MakeMyMarriage.Infrastructure.Persistence.MongoDB;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;

namespace MakeMyMarriage.IntegrationTests;

public sealed class LiveMongoDbIntegrationTests
{
    private const string EnableVariable = "MMM_LIVE_MONGODB_ENABLED";
    private const string ConnectionStringVariable = "MMM_LIVE_MONGODB_CONNECTION_STRING";
    private const string DatabasePrefix = "makemymarriage_live_test_";

    [LiveMongoDbFact]
    public Task DriverConnectsAndReplicaSetIsPrimary()
    {
        return RunWithIsolatedDatabase(async (client, database) =>
        {
            var ping = await database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));
            Assert.Equal(1, ping["ok"].ToDouble());

            var status = await client.GetDatabase("admin")
                .RunCommandAsync<BsonDocument>(new BsonDocument("replSetGetStatus", 1));

            Assert.Equal("rs0", status["set"].AsString);
            Assert.Equal(1, status["myState"].AsInt32);
        });
    }

    [LiveMongoDbFact]
    public Task DriverCanInsertAndReadDocuments()
    {
        return RunWithIsolatedDatabase(async (_, database) =>
        {
            var collection = database.GetCollection<BsonDocument>("live_test_records");
            var id = Guid.NewGuid().ToString("N");

            await collection.InsertOneAsync(new BsonDocument("_id", id).Add("value", "readable"));
            var document = await collection.Find(new BsonDocument("_id", id)).SingleAsync();

            Assert.Equal(id, document["_id"].AsString);
            Assert.Equal("readable", document["value"].AsString);
        });
    }

    [LiveMongoDbFact]
    public Task ReplicaSetTransactionCommitPersistsWrites()
    {
        return RunWithIsolatedDatabase(async (client, database) =>
        {
            var collection = database.GetCollection<BsonDocument>("transaction_records");
            var id = Guid.NewGuid().ToString("N");

            using var session = await client.StartSessionAsync();
            session.StartTransaction();
            await collection.InsertOneAsync(session, new BsonDocument("_id", id));
            await session.CommitTransactionAsync();

            var count = await collection.CountDocumentsAsync(new BsonDocument("_id", id));
            Assert.Equal(1, count);
        });
    }

    [LiveMongoDbFact]
    public Task ReplicaSetTransactionAbortRollsBackWrites()
    {
        return RunWithIsolatedDatabase(async (client, database) =>
        {
            var collection = database.GetCollection<BsonDocument>("transaction_records");
            var id = Guid.NewGuid().ToString("N");

            using var session = await client.StartSessionAsync();
            session.StartTransaction();
            await collection.InsertOneAsync(session, new BsonDocument("_id", id));
            await session.AbortTransactionAsync();

            var count = await collection.CountDocumentsAsync(new BsonDocument("_id", id));
            Assert.Equal(0, count);
        });
    }

    [LiveMongoDbFact]
    public Task TransactionExecutorCommitsWithCancellationPropagation()
    {
        return RunWithIsolatedDatabase(async (client, database) =>
        {
            var collection = database.GetCollection<BsonDocument>("transaction_executor_records");
            var id = Guid.NewGuid().ToString("N");
            var executor = new MongoTransactionExecutor(client);

            await executor.ExecuteAsync(async (session, cancellationToken) =>
            {
                await collection.InsertOneAsync(
                    session,
                    new BsonDocument("_id", id),
                    cancellationToken: cancellationToken);
                return true;
            });

            Assert.Equal(1, await collection.CountDocumentsAsync(new BsonDocument("_id", id)));
        });
    }

    [LiveMongoDbFact]
    public Task TransactionExecutorAbortsWhenOperationFails()
    {
        return RunWithIsolatedDatabase(async (client, database) =>
        {
            var collection = database.GetCollection<BsonDocument>("transaction_executor_records");
            var id = Guid.NewGuid().ToString("N");
            var executor = new MongoTransactionExecutor(client);

            await Assert.ThrowsAsync<InvalidOperationException>(() => executor.ExecuteAsync<bool>(async (session, cancellationToken) =>
            {
                await collection.InsertOneAsync(
                    session,
                    new BsonDocument("_id", id),
                    cancellationToken: cancellationToken);
                throw new InvalidOperationException("synthetic transaction failure");
            }));

            Assert.Equal(0, await collection.CountDocumentsAsync(new BsonDocument("_id", id)));
        });
    }

    [LiveMongoDbFact]
    public Task MongoReadinessProbeAcceptsConnectedWritableReplicaSet()
    {
        return RunWithIsolatedDatabase(async (client, database) =>
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddInfrastructure(new ConfigurationManager
            {
                ["MongoDB:ConnectionString"] = GetLocalTestConnectionString(),
                ["MongoDB:DatabaseName"] = database.DatabaseNamespace.DatabaseName
            });

            using var provider = services.BuildServiceProvider();
            var readinessProbe = provider.GetRequiredService<IMongoReadinessProbe>();
            Assert.True(await readinessProbe.IsReadyAsync(CancellationToken.None));
        });
    }

    [LiveMongoDbFact]
    public async Task IndependentMigrationRunnersSerializeAgainstMongoLease()
    {
        var connectionString = GetLocalTestConnectionString();
        var databaseName = DatabasePrefix + Guid.NewGuid().ToString("N");
        var applyCount = 0;
        var migration = new ProbeMigration(async cancellationToken =>
        {
            Interlocked.Increment(ref applyCount);
            await Task.Delay(300, cancellationToken);
        });

        using var firstProvider = CreateMigrationProvider(connectionString, databaseName, migration);
        using var secondProvider = CreateMigrationProvider(connectionString, databaseName, migration);

        try
        {
            var firstRunner = firstProvider.GetRequiredService<IMongoMigrationRunner>();
            var secondRunner = secondProvider.GetRequiredService<IMongoMigrationRunner>();
            var results = await Task.WhenAll(firstRunner.RunAsync(), secondRunner.RunAsync());

            Assert.Equal(1, applyCount);
            Assert.Equal(1, results.Sum(result => result.AppliedCount));
            Assert.Equal(1, results.Sum(result => result.AlreadyAppliedCount));
        }
        finally
        {
            var cleanupClient = new MongoClient(connectionString);
            await cleanupClient.DropDatabaseAsync(databaseName);
        }
    }

    [LiveMongoDbFact]
    public async Task MigrationHistoryAppliesStrictValidatorToAnExistingCollection()
    {
        var connectionString = GetLocalTestConnectionString();
        var databaseName = DatabasePrefix + Guid.NewGuid().ToString("N");
        var client = new MongoClient(connectionString);
        var database = client.GetDatabase(databaseName);

        try
        {
            await database.CreateCollectionAsync(MongoMigrationHistoryStore.CollectionName);
            var historyStore = new MongoMigrationHistoryStore(database);
            await historyStore.EnsureReadyAsync(CancellationToken.None);

            var collection = database.GetCollection<BsonDocument>(MongoMigrationHistoryStore.CollectionName);
            await Assert.ThrowsAnyAsync<MongoException>(() => collection.InsertOneAsync(
                new BsonDocument("_id", "invalid-history-row")));
        }
        finally
        {
            await client.DropDatabaseAsync(databaseName);
        }
    }

    [LiveMongoDbFact]
    public async Task ExpiredMigrationLeaseCanBeReacquired()
    {
        var client = new MongoClient(GetLocalTestConnectionString());
        var databaseName = DatabasePrefix + Guid.NewGuid().ToString("N");
        var database = client.GetDatabase(databaseName);
        var collection = database.GetCollection<BsonDocument>(MongoMigrationLockProvider.CollectionName);

        try
        {
            await database.CreateCollectionAsync(MongoMigrationLockProvider.CollectionName);
            await collection.InsertOneAsync(new BsonDocument
            {
                ["_id"] = "global-schema-migration-lease",
                ["ownerToken"] = "expired-owner",
                ["leaseExpiresAt"] = DateTime.UtcNow.AddSeconds(-5)
            });

            var provider = new MongoMigrationLockProvider(
                database,
                Microsoft.Extensions.Logging.Abstractions.NullLogger<MongoMigrationLockProvider>.Instance);
            await using var lease = await provider.AcquireAsync(CancellationToken.None);

            var document = await collection.Find(Builders<BsonDocument>.Filter.Eq("_id", "global-schema-migration-lease"))
                .SingleAsync();
            Assert.NotEqual("expired-owner", document["ownerToken"].AsString);
            Assert.False(lease.LostToken.IsCancellationRequested);
        }
        finally
        {
            await client.DropDatabaseAsync(databaseName);
        }
    }

    [LiveMongoDbFact]
    public async Task ReleasingLeaseDoesNotDeleteAReplacementOwner()
    {
        var client = new MongoClient(GetLocalTestConnectionString());
        var databaseName = DatabasePrefix + Guid.NewGuid().ToString("N");
        var database = client.GetDatabase(databaseName);
        var collection = database.GetCollection<BsonDocument>(MongoMigrationLockProvider.CollectionName);

        try
        {
            var provider = new MongoMigrationLockProvider(
                database,
                Microsoft.Extensions.Logging.Abstractions.NullLogger<MongoMigrationLockProvider>.Instance);
            await using var lease = await provider.AcquireAsync(CancellationToken.None);
            await collection.UpdateOneAsync(
                Builders<BsonDocument>.Filter.Eq("_id", "global-schema-migration-lease"),
                Builders<BsonDocument>.Update.Set("ownerToken", "replacement-owner"));

            await lease.DisposeAsync();

            var document = await collection.Find(Builders<BsonDocument>.Filter.Eq("_id", "global-schema-migration-lease"))
                .SingleAsync();
            Assert.Equal("replacement-owner", document["ownerToken"].AsString);
        }
        finally
        {
            await client.DropDatabaseAsync(databaseName);
        }
    }

    [LiveMongoDbFact]
    public async Task LeaseRenewalPreventsTakeoverAndReleaseAllowsNextOwner()
    {
        var connectionString = GetLocalTestConnectionString();
        var databaseName = DatabasePrefix + Guid.NewGuid().ToString("N");
        var database = new MongoClient(connectionString).GetDatabase(databaseName);
        var firstProvider = new MongoMigrationLockProvider(
            database,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<MongoMigrationLockProvider>.Instance);
        var secondProvider = new MongoMigrationLockProvider(
            database,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<MongoMigrationLockProvider>.Instance);

        try
        {
            await using var firstLease = await firstProvider.AcquireAsync(CancellationToken.None);
            using (var acquisitionTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
            {
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                    secondProvider.AcquireAsync(acquisitionTimeout.Token));
            }

            await Task.Delay(TimeSpan.FromSeconds(16));

            var collection = database.GetCollection<BsonDocument>(MongoMigrationLockProvider.CollectionName);
            var leaseDocument = await collection.Find(
                    Builders<BsonDocument>.Filter.Eq("_id", "global-schema-migration-lease"))
                .SingleAsync();
            Assert.True(leaseDocument["leaseExpiresAt"].ToUniversalTime() > DateTime.UtcNow.AddSeconds(30));

            using (var acquisitionTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
            {
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                    secondProvider.AcquireAsync(acquisitionTimeout.Token));
            }

            await firstLease.DisposeAsync();
            await using var nextLease = await secondProvider.AcquireAsync(CancellationToken.None);
            Assert.False(nextLease.LostToken.IsCancellationRequested);
        }
        finally
        {
            await new MongoClient(connectionString).DropDatabaseAsync(databaseName);
        }
    }

    private static async Task RunWithIsolatedDatabase(
        Func<IMongoClient, IMongoDatabase, Task> test)
    {
        var connectionString = GetLocalTestConnectionString();
        var databaseName = DatabasePrefix + Guid.NewGuid().ToString("N");
        var configuration = new ConfigurationManager
        {
            ["MongoDB:ConnectionString"] = connectionString,
            ["MongoDB:DatabaseName"] = databaseName
        };

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);

        using var serviceProvider = services.BuildServiceProvider();
        var client = serviceProvider.GetRequiredService<IMongoClient>();
        var database = serviceProvider.GetRequiredService<IMongoDatabase>();

        try
        {
            await test(client, database);
        }
        finally
        {
            await client.DropDatabaseAsync(databaseName);
        }
    }

    private static string GetLocalTestConnectionString()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable(EnableVariable),
                "true",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Live MongoDB tests require explicit opt-in.");
        }

        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Set {ConnectionStringVariable} to the local Docker replica set connection string.");
        }

        MongoUrl url;
        try
        {
            url = MongoUrl.Create(connectionString);
        }
        catch (Exception exception) when (
            exception is MongoException or ArgumentException or FormatException)
        {
            throw new InvalidOperationException("The live test connection string is invalid.");
        }

        var servers = url.Servers.ToArray();
        if (servers.Length != 1
            || !string.Equals(servers[0].Host, "127.0.0.1", StringComparison.OrdinalIgnoreCase)
            || servers[0].Port != 27018
            || !string.Equals(url.ReplicaSetName, "rs0", StringComparison.Ordinal)
            || url.DirectConnection != true)
        {
            throw new InvalidOperationException(
                "Live MongoDB tests only allow the local 127.0.0.1:27018 rs0 direct connection.");
        }

        return connectionString;
    }

    private static ServiceProvider CreateMigrationProvider(
        string connectionString,
        string databaseName,
        IMongoMigration migration)
    {
        var configuration = new ConfigurationManager
        {
            ["MongoDB:ConnectionString"] = connectionString,
            ["MongoDB:DatabaseName"] = databaseName
        };
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(migration);
        services.AddInfrastructure(configuration);
        return services.BuildServiceProvider();
    }

    private sealed class ProbeMigration(Func<CancellationToken, Task> apply) : IMongoMigration
    {
        public string Id => "000001_live_concurrency_probe";

        public string Checksum => MongoMigrationChecksum.Compute("live migration concurrency probe v1");

        public Task ApplyAsync(IMongoDatabase database, CancellationToken cancellationToken) =>
            apply(cancellationToken);
    }
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class LiveMongoDbFactAttribute : FactAttribute
{
    public LiveMongoDbFactAttribute()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable("MMM_LIVE_MONGODB_ENABLED"),
                "true",
                StringComparison.OrdinalIgnoreCase))
        {
            Skip = "Opt-in live MongoDB test; requires local Docker replica set configuration.";
        }
    }
}
