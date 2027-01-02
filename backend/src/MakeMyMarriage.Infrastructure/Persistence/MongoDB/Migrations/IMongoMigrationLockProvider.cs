namespace MakeMyMarriage.Infrastructure.Persistence.MongoDB.Migrations;

public interface IMongoMigrationLease : IAsyncDisposable
{
    CancellationToken LostToken { get; }
}

public interface IMongoMigrationLockProvider
{
    Task<IMongoMigrationLease> AcquireAsync(CancellationToken cancellationToken);
}
