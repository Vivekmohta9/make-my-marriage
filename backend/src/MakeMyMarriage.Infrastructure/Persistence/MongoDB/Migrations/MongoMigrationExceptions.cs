namespace MakeMyMarriage.Infrastructure.Persistence.MongoDB.Migrations;

public sealed class MongoMigrationChecksumMismatchException(string migrationId)
    : InvalidOperationException($"The checksum recorded for migration '{migrationId}' does not match its current definition.");

public sealed class MongoMigrationLockUnavailableException()
    : TimeoutException("Could not acquire the MongoDB migration lease before its acquisition timeout.");
