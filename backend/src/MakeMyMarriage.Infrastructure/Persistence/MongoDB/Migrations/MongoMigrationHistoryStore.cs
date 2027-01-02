using MongoDB.Bson;
using MongoDB.Driver;

namespace MakeMyMarriage.Infrastructure.Persistence.MongoDB.Migrations;

public sealed class MongoMigrationHistoryStore(IMongoDatabase database) : IMongoMigrationHistoryStore
{
    public const string CollectionName = "schemaMigrations";
    private IMongoCollection<BsonDocument> Collection => database.GetCollection<BsonDocument>(
        CollectionName,
        new MongoCollectionSettings { WriteConcern = WriteConcern.WMajority });

    public async Task EnsureReadyAsync(CancellationToken cancellationToken)
    {
        await MongoMigrationCollections.EnsureCollectionAsync(
            database,
            CollectionName,
            MongoMigrationCollections.MigrationHistoryValidator,
            cancellationToken);
    }

    public async Task<string?> GetChecksumAsync(
        string migrationId,
        CancellationToken cancellationToken)
    {
        var document = await Collection.Find(Builders<BsonDocument>.Filter.Eq("_id", migrationId))
            .FirstOrDefaultAsync(cancellationToken);
        return document is null ? null : document["checksum"].AsString;
    }

    public Task RecordAppliedAsync(
        string migrationId,
        string checksum,
        CancellationToken cancellationToken)
    {
        return Collection.InsertOneAsync(new BsonDocument
        {
            ["_id"] = migrationId,
            ["checksum"] = checksum,
            ["appliedAt"] = DateTime.UtcNow
        }, cancellationToken: cancellationToken);
    }
}
