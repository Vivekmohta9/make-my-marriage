using MakeMyMarriage.Infrastructure.Persistence.MongoDB;
using MakeMyMarriage.Infrastructure.Persistence.Documents;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;

namespace MakeMyMarriage.IntegrationTests.Persistence;

public sealed class MongoPersistenceConventionsTests
{
    [Fact]
    public void PersistenceTypesUseObjectIdCamelCaseStringEnumsAndUtcTimestamps()
    {
        MongoPersistenceConventions.Register();
        var createdAt = new DateTime(2027, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var source = new ConventionProbe
        {
            Id = ObjectId.GenerateNewId(),
            CreatedAt = createdAt,
            WeddingStatus = ConventionProbeStatus.Ready,
            SchemaVersion = 1,
            Version = 2
        };

        var document = source.ToBsonDocument();
        var roundTrip = BsonSerializer.Deserialize<ConventionProbe>(document);

        Assert.Equal(BsonType.ObjectId, document["_id"].BsonType);
        Assert.Equal("Ready", document["weddingStatus"].AsString);
        Assert.Equal(BsonType.DateTime, document["createdAt"].BsonType);
        Assert.Equal(createdAt, roundTrip.CreatedAt);
        Assert.Equal(DateTimeKind.Utc, roundTrip.CreatedAt.Kind);
        Assert.Equal(1, document["schemaVersion"].AsInt32);
        Assert.Equal(2, document["version"].AsInt32);
    }
}
