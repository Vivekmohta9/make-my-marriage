using MongoDB.Bson;

namespace MakeMyMarriage.Infrastructure.Persistence.Documents;

public enum ConventionProbeStatus
{
    Ready
}

public sealed class ConventionProbe
{
    public ObjectId Id { get; set; }

    public DateTime CreatedAt { get; set; }

    public ConventionProbeStatus WeddingStatus { get; set; }

    public int SchemaVersion { get; set; }

    public int Version { get; set; }
}
