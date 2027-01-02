using MakeMyMarriage.Infrastructure.Persistence.MongoDB.Migrations;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Driver;

namespace MakeMyMarriage.IntegrationTests.Persistence;

public sealed class MongoMigrationRunnerTests
{
    [Fact]
    public async Task MigrationsRunInOrdinalOrderAndRerunsSkipRecordedChecksums()
    {
        var applied = new List<string>();
        var history = new InMemoryHistoryStore();
        var locks = new SemaphoreMigrationLockProvider();
        var migrations = new IMongoMigration[]
        {
            Migration("000003_third", applied),
            Migration("000001_first", applied),
            Migration("000002_second", applied)
        };
        var runner = CreateRunner(history, locks, migrations);

        var first = await runner.RunAsync();
        var second = await runner.RunAsync();

        Assert.Equal(["000001_first", "000002_second", "000003_third"], applied);
        Assert.Equal(3, first.AppliedCount);
        Assert.Equal(0, first.AlreadyAppliedCount);
        Assert.Equal(0, second.AppliedCount);
        Assert.Equal(3, second.AlreadyAppliedCount);
    }

    [Fact]
    public async Task FailedMigrationIsNotRecordedAndCanBeRetried()
    {
        var history = new InMemoryHistoryStore();
        var attempts = 0;
        var migration = new DelegateMigration("000001_retry", async _ =>
        {
            if (Interlocked.Increment(ref attempts) == 1)
            {
                throw new InvalidOperationException("synthetic failure");
            }

            await Task.CompletedTask;
        });
        var runner = CreateRunner(history, new SemaphoreMigrationLockProvider(), [migration]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunAsync());
        Assert.Null(history.ChecksumFor("000001_retry"));

        var result = await runner.RunAsync();

        Assert.Equal(2, attempts);
        Assert.Equal(1, result.AppliedCount);
        Assert.Equal(migration.Checksum, history.ChecksumFor("000001_retry"));
    }

    [Fact]
    public async Task PartialMigrationWorkCanBeRetriedIdempotently()
    {
        var history = new InMemoryHistoryStore();
        var records = new HashSet<string>(StringComparer.Ordinal);
        var attempts = 0;
        var migration = new DelegateMigration("000001_partial_retry", _ =>
        {
            records.Add("created-once");
            if (Interlocked.Increment(ref attempts) == 1)
            {
                throw new InvalidOperationException("synthetic failure after partial work");
            }

            return Task.CompletedTask;
        });
        var runner = CreateRunner(history, new SemaphoreMigrationLockProvider(), [migration]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunAsync());
        Assert.Null(history.ChecksumFor(migration.Id));
        Assert.Single(records);

        var result = await runner.RunAsync();

        Assert.Equal(1, result.AppliedCount);
        Assert.Single(records);
        Assert.Equal(migration.Checksum, history.ChecksumFor(migration.Id));
    }

    [Fact]
    public async Task LeaseLossCancelsMigrationAndDoesNotRecordSuccess()
    {
        var history = new InMemoryHistoryStore();
        var locks = new LostLeaseMigrationLockProvider();
        var migrationStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var migration = new DelegateMigration("000001_lease_loss", async cancellationToken =>
        {
            migrationStarted.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        });
        var runner = CreateRunner(history, locks, [migration]);

        var run = runner.RunAsync();
        await migrationStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));
        locks.LoseLease();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        Assert.Null(history.ChecksumFor(migration.Id));
    }

    [Fact]
    public async Task ChangedChecksumStopsBeforeMigrationIsApplied()
    {
        var history = new InMemoryHistoryStore();
        history.Set("000001_checksum", MongoMigrationChecksum.Compute("old definition"));
        var applied = 0;
        var migration = new DelegateMigration("000001_checksum", _ =>
        {
            Interlocked.Increment(ref applied);
            return Task.CompletedTask;
        }, MongoMigrationChecksum.Compute("new definition"));
        var runner = CreateRunner(history, new SemaphoreMigrationLockProvider(), [migration]);

        await Assert.ThrowsAsync<MongoMigrationChecksumMismatchException>(() => runner.RunAsync());

        Assert.Equal(0, applied);
    }

    [Fact]
    public async Task ConcurrentRunnersExecuteMigrationOnlyOnce()
    {
        var history = new InMemoryHistoryStore();
        var locks = new SemaphoreMigrationLockProvider();
        var firstEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowFirstToFinish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var applyCount = 0;
        var migration = new DelegateMigration("000001_concurrent", async cancellationToken =>
        {
            Interlocked.Increment(ref applyCount);
            firstEntered.TrySetResult();
            await allowFirstToFinish.Task.WaitAsync(cancellationToken);
        });
        var first = CreateRunner(history, locks, [migration]);
        var second = CreateRunner(history, locks, [migration]);

        var firstRun = first.RunAsync();
        await firstEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        var secondRun = second.RunAsync();
        await Task.Delay(50);
        allowFirstToFinish.SetResult();

        var results = await Task.WhenAll(firstRun, secondRun);

        Assert.Equal(1, applyCount);
        Assert.Equal(1, results.Sum(result => result.AppliedCount));
        Assert.Equal(1, results.Sum(result => result.AlreadyAppliedCount));
    }

    [Fact]
    public async Task DuplicateMigrationIdentifiersAreRejected()
    {
        var runner = CreateRunner(
            new InMemoryHistoryStore(),
            new SemaphoreMigrationLockProvider(),
            [new DelegateMigration("000001_duplicate", _ => Task.CompletedTask), new DelegateMigration("000001_duplicate", _ => Task.CompletedTask)]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunAsync());
    }

    [Fact]
    public async Task DuplicateMigrationOrdinalsAreRejected()
    {
        var runner = CreateRunner(
            new InMemoryHistoryStore(),
            new SemaphoreMigrationLockProvider(),
            [new DelegateMigration("000001_first", _ => Task.CompletedTask), new DelegateMigration("000001_second", _ => Task.CompletedTask)]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunAsync());
    }

    private static MongoMigrationRunner CreateRunner(
        IMongoMigrationHistoryStore history,
        IMongoMigrationLockProvider locks,
        IEnumerable<IMongoMigration> migrations)
    {
        var database = new MongoClient("mongodb://127.0.0.1:1/?directConnection=true").GetDatabase("runner_unit_test");
        return new MongoMigrationRunner(
            database,
            history,
            locks,
            migrations,
            NullLogger<MongoMigrationRunner>.Instance);
    }

    private static DelegateMigration Migration(string id, List<string> applied) =>
        new(id, _ =>
        {
            applied.Add(id);
            return Task.CompletedTask;
        });

    private sealed class InMemoryHistoryStore : IMongoMigrationHistoryStore
    {
        private readonly Dictionary<string, string> _checksums = new(StringComparer.Ordinal);

        public Task EnsureReadyAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<string?> GetChecksumAsync(string migrationId, CancellationToken cancellationToken)
        {
            _checksums.TryGetValue(migrationId, out var checksum);
            return Task.FromResult(checksum);
        }

        public Task RecordAppliedAsync(string migrationId, string checksum, CancellationToken cancellationToken)
        {
            _checksums.Add(migrationId, checksum);
            return Task.CompletedTask;
        }

        public string? ChecksumFor(string migrationId) =>
            _checksums.TryGetValue(migrationId, out var checksum) ? checksum : null;

        public void Set(string migrationId, string checksum) => _checksums[migrationId] = checksum;
    }

    private sealed class SemaphoreMigrationLockProvider : IMongoMigrationLockProvider
    {
        private readonly SemaphoreSlim _semaphore = new(1, 1);

        public async Task<IMongoMigrationLease> AcquireAsync(CancellationToken cancellationToken)
        {
            await _semaphore.WaitAsync(cancellationToken);
            return new SemaphoreMigrationLease(_semaphore);
        }
    }

    private sealed class LostLeaseMigrationLockProvider : IMongoMigrationLockProvider
    {
        private readonly CancellationTokenSource _lost = new();

        public Task<IMongoMigrationLease> AcquireAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IMongoMigrationLease>(new LostLeaseMigrationLease(_lost.Token));

        public void LoseLease() => _lost.Cancel();
    }

    private sealed class LostLeaseMigrationLease(CancellationToken lostToken) : IMongoMigrationLease
    {
        public CancellationToken LostToken => lostToken;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class SemaphoreMigrationLease(SemaphoreSlim semaphore) : IMongoMigrationLease
    {
        public CancellationToken LostToken => CancellationToken.None;

        public ValueTask DisposeAsync()
        {
            semaphore.Release();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class DelegateMigration : IMongoMigration
    {
        private readonly Func<CancellationToken, Task> _apply;

        public DelegateMigration(string id, Func<CancellationToken, Task> apply, string? checksum = null)
        {
            Id = id;
            _apply = apply;
            Checksum = checksum ?? MongoMigrationChecksum.Compute($"migration:{id}");
        }

        public string Id { get; }

        public string Checksum { get; }

        public Task ApplyAsync(IMongoDatabase database, CancellationToken cancellationToken) =>
            _apply(cancellationToken);
    }
}
