using MakeMyMarriage.Infrastructure;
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
