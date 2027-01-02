namespace MakeMyMarriage.Infrastructure.Persistence.MongoDB.Migrations;

public interface IMongoMigrationHistoryStore
{
    Task EnsureReadyAsync(CancellationToken cancellationToken);

    Task<string?> GetChecksumAsync(string migrationId, CancellationToken cancellationToken);

    Task RecordAppliedAsync(string migrationId, string checksum, CancellationToken cancellationToken);
}
