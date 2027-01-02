using MongoDB.Driver;

namespace MakeMyMarriage.Infrastructure.Persistence.MongoDB.Migrations;

public interface IMongoMigration
{
    string Id { get; }

    string Checksum { get; }

    Task ApplyAsync(IMongoDatabase database, CancellationToken cancellationToken);
}
