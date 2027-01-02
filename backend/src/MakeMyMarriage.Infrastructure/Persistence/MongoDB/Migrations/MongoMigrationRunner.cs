using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace MakeMyMarriage.Infrastructure.Persistence.MongoDB.Migrations;

public sealed class MongoMigrationRunner(
    IMongoDatabase database,
    IMongoMigrationHistoryStore historyStore,
    IMongoMigrationLockProvider lockProvider,
    IEnumerable<IMongoMigration> migrations,
    ILogger<MongoMigrationRunner> logger) : IMongoMigrationRunner
{
    private static readonly Regex ChecksumPattern = new("\\A[a-f0-9]{64}\\z", RegexOptions.Compiled);
    private static readonly Regex MigrationIdPattern = new(
        "\\A[0-9]{6}_[a-z0-9][a-z0-9_-]*\\z",
        RegexOptions.Compiled);

    public async Task<MongoMigrationRunResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var orderedMigrations = GetOrderedMigrations();
        await using var lease = await lockProvider.AcquireAsync(cancellationToken);
        using var migrationCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            lease.LostToken);
        var token = migrationCancellation.Token;

        await historyStore.EnsureReadyAsync(token);
        var appliedCount = 0;
        var alreadyAppliedCount = 0;

        foreach (var migration in orderedMigrations)
        {
            token.ThrowIfCancellationRequested();
            var recordedChecksum = await historyStore.GetChecksumAsync(migration.Id, token);
            if (recordedChecksum is not null)
            {
                if (!string.Equals(recordedChecksum, migration.Checksum, StringComparison.Ordinal))
                {
                    throw new MongoMigrationChecksumMismatchException(migration.Id);
                }

                alreadyAppliedCount++;
                continue;
            }

            logger.LogInformation("Applying MongoDB migration {MigrationId}.", migration.Id);
            try
            {
                await migration.ApplyAsync(database, token);
                token.ThrowIfCancellationRequested();
                await historyStore.RecordAppliedAsync(migration.Id, migration.Checksum, token);
                appliedCount++;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    "MongoDB migration {MigrationId} failed with {FailureType}; its history row was not recorded.",
                    migration.Id,
                    exception.GetType().Name);
                throw;
            }
        }

        logger.LogInformation(
            "MongoDB migration command completed: {AppliedCount} applied, {AlreadyAppliedCount} already applied.",
            appliedCount,
            alreadyAppliedCount);
        return new MongoMigrationRunResult(appliedCount, alreadyAppliedCount);
    }

    private IMongoMigration[] GetOrderedMigrations()
    {
        var ordered = migrations.OrderBy(migration => migration.Id, StringComparer.Ordinal).ToArray();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var ordinals = new HashSet<string>(StringComparer.Ordinal);
        foreach (var migration in ordered)
        {
            if (!MigrationIdPattern.IsMatch(migration.Id)
                || !ids.Add(migration.Id)
                || !ordinals.Add(migration.Id[..6])
                || migration.Id.StartsWith("000000_", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "MongoDB migration identifiers must use a unique, nonzero six-digit zero-padded ordinal prefix and a lowercase name.");
            }

            if (!ChecksumPattern.IsMatch(migration.Checksum))
            {
                throw new InvalidOperationException(
                    $"MongoDB migration '{migration.Id}' must use a lowercase SHA-256 checksum.");
            }
        }

        return ordered;
    }
}
