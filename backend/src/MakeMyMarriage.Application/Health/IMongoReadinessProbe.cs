namespace MakeMyMarriage.Application.Health;

public interface IMongoReadinessProbe
{
    Task<bool> IsReadyAsync(CancellationToken cancellationToken);
}
