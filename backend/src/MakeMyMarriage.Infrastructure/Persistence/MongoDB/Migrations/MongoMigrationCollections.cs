using MongoDB.Bson;
using MongoDB.Driver;

namespace MakeMyMarriage.Infrastructure.Persistence.MongoDB.Migrations;

internal static class MongoMigrationCollections
{
    internal static readonly BsonDocument MigrationHistoryValidator = new(
        "$jsonSchema", new BsonDocument
        {
            ["bsonType"] = "object",
            ["required"] = new BsonArray { "_id", "checksum", "appliedAt" },
            ["additionalProperties"] = false,
            ["properties"] = new BsonDocument
            {
                ["_id"] = new BsonDocument("bsonType", "string"),
                ["checksum"] = new BsonDocument("bsonType", "string"),
                ["appliedAt"] = new BsonDocument("bsonType", "date")
            }
        });

    internal static readonly BsonDocument MigrationLockValidator = new(
        "$jsonSchema", new BsonDocument
        {
            ["bsonType"] = "object",
            ["required"] = new BsonArray { "_id", "ownerToken", "leaseExpiresAt" },
            ["additionalProperties"] = false,
            ["properties"] = new BsonDocument
            {
                ["_id"] = new BsonDocument("bsonType", "string"),
                ["ownerToken"] = new BsonDocument("bsonType", "string"),
                ["leaseExpiresAt"] = new BsonDocument("bsonType", "date")
            }
        });

    internal static async Task EnsureCollectionAsync(
        IMongoDatabase database,
        string collectionName,
        BsonDocument validator,
        CancellationToken cancellationToken)
    {
        var filter = new BsonDocument("name", collectionName);
        if (!await database.ListCollectionNames(new ListCollectionNamesOptions { Filter = filter })
                .AnyAsync(cancellationToken))
        {
            try
            {
                await database.CreateCollectionAsync(
                    collectionName,
                    new CreateCollectionOptions<BsonDocument> { Validator = validator },
                    cancellationToken);
            }
            catch (MongoCommandException exception) when (exception.Code == 48)
            {
                // Another runner created the same metadata collection concurrently.
            }
        }

        // Apply this even to an existing collection so an earlier unvalidated
        // bootstrap cannot silently bypass the metadata schema contract.
        await database.RunCommandAsync<BsonDocument>(new BsonDocument
        {
            ["collMod"] = collectionName,
            ["validator"] = validator,
            ["validationLevel"] = "strict",
            ["validationAction"] = "error"
        }, cancellationToken: cancellationToken);
    }
}
