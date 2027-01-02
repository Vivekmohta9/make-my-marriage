using System.Text;
using MakeMyMarriage.Infrastructure.Persistence.MongoDB;
using MakeMyMarriage.Infrastructure.Persistence.MongoDB.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace MakeMyMarriage.Infrastructure;

public static class DependencyInjection
{
    private static readonly char[] InvalidDatabaseNameCharacters =
        [' ', '/', '\\', '.', '"', '$', '*', '<', '>', ':', '|', '?', '\0'];

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        MongoPersistenceConventions.Register();

        services
            .AddOptions<MongoDbSettings>()
            .Bind(configuration.GetSection(MongoDbSettings.SectionName))
            .Validate(
                settings => IsValidConnectionString(settings.ConnectionString),
                "MongoDB:ConnectionString is required and must be a valid MongoDB connection string.")
            .Validate(
                settings => IsValidDatabaseName(settings.DatabaseName),
                "MongoDB:DatabaseName is required and must be a valid MongoDB database name.")
            .ValidateOnStart();

        services.AddSingleton<IMongoClient>(serviceProvider =>
        {
            var settings = serviceProvider
                .GetRequiredService<IOptions<MongoDbSettings>>()
                .Value;

            return new MongoClient(settings.ConnectionString);
        });

        services.AddSingleton<IMongoDatabase>(serviceProvider =>
        {
            var settings = serviceProvider
                .GetRequiredService<IOptions<MongoDbSettings>>()
                .Value;

            return serviceProvider
                .GetRequiredService<IMongoClient>()
                .GetDatabase(settings.DatabaseName);
        });

        services.AddSingleton<MongoDbReadinessHealthCheck>();
        services.AddSingleton<MakeMyMarriage.Application.Health.IMongoReadinessProbe>(
            serviceProvider => serviceProvider.GetRequiredService<MongoDbReadinessHealthCheck>());
        services.AddSingleton<IMongoMigrationHistoryStore, MongoMigrationHistoryStore>();
        services.AddSingleton<IMongoMigrationLockProvider, MongoMigrationLockProvider>();
        services.AddSingleton<IMongoMigrationRunner, MongoMigrationRunner>();
        services.AddSingleton<MongoTransactionExecutor>();

        return services;
    }

    private static bool IsValidConnectionString(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return false;
        }

        try
        {
            _ = MongoUrl.Create(connectionString);
            return true;
        }
        catch (Exception exception) when (
            exception is MongoException or ArgumentException or FormatException)
        {
            return false;
        }
    }

    private static bool IsValidDatabaseName(string? databaseName)
    {
        return !string.IsNullOrWhiteSpace(databaseName)
            && Encoding.UTF8.GetByteCount(databaseName) < 64
            && databaseName.IndexOfAny(InvalidDatabaseNameCharacters) < 0;
    }
}
