namespace MakeMyMarriage.Infrastructure.Persistence.MongoDB.Migrations;

public sealed record MongoMigrationRunResult(int AppliedCount, int AlreadyAppliedCount);

public interface IMongoMigrationRunner
{
    Task<MongoMigrationRunResult> RunAsync(CancellationToken cancellationToken = default);
}
