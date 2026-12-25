using MakeMyMarriage.Infrastructure;
using MakeMyMarriage.Infrastructure.Persistence.MongoDB;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace MakeMyMarriage.IntegrationTests;

public sealed class MongoDbInfrastructureTests
{
    private const string ValidConnectionString = "mongodb://localhost:27017";
    private const string ValidDatabaseName = "make_my_marriage";

    [Fact]
    public void MissingConnectionStringFailsValidation()
    {
        AssertConfigurationIsInvalid(null, ValidDatabaseName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyOrWhitespaceConnectionStringFailsValidation(string connectionString)
    {
        AssertConfigurationIsInvalid(connectionString, ValidDatabaseName);
    }

    [Fact]
    public void InvalidConnectionStringFailsValidation()
    {
        AssertConfigurationIsInvalid("not-a-mongodb-connection-string", ValidDatabaseName);
    }

    [Fact]
    public void MissingDatabaseNameFailsValidation()
    {
        AssertConfigurationIsInvalid(ValidConnectionString, null);
    }

    [Theory]
    [InlineData("invalid/name")]
    public void InvalidDatabaseNameFailsValidation(string databaseName)
    {
        AssertConfigurationIsInvalid(ValidConnectionString, databaseName);
    }

    [Theory]
    [InlineData("name with spaces")]
    [InlineData(" leading")]
    [InlineData("trailing ")]
    public void DatabaseNameContainingSpacesFailsValidation(string databaseName)
    {
        AssertConfigurationIsInvalid(ValidConnectionString, databaseName);
    }

    [Fact]
    public void DatabaseNameOf63Utf8BytesPassesValidation()
    {
        var databaseName = new string('a', 63);
        using var serviceProvider = CreateServiceProvider(ValidConnectionString, databaseName);

        var settings = serviceProvider.GetRequiredService<IOptions<MongoDbSettings>>().Value;

        Assert.Equal(databaseName, settings.DatabaseName);
    }

    [Fact]
    public void DatabaseNameOf64Utf8BytesFailsValidation()
    {
        AssertConfigurationIsInvalid(ValidConnectionString, new string('a', 64));
    }

    [Theory]
    [InlineData(32)]
    [InlineData(33)]
    public void MultibyteDatabaseNameExceedingUtf8ByteLimitFailsValidation(int characterCount)
    {
        var databaseName = string.Concat(Enumerable.Repeat("é", characterCount));

        AssertConfigurationIsInvalid(ValidConnectionString, databaseName);
    }

    [Fact]
    public void ValidStandardMongoDbConfigurationPassesValidation()
    {
        using var serviceProvider = CreateServiceProvider(ValidConnectionString, ValidDatabaseName);

        var settings = serviceProvider.GetRequiredService<IOptions<MongoDbSettings>>().Value;

        Assert.Equal(ValidConnectionString, settings.ConnectionString);
        Assert.Equal(ValidDatabaseName, settings.DatabaseName);
    }

    [Fact]
    public void ValidAtlasStyleConnectionStringPassesParsingValidationWithoutCreatingClient()
    {
        const string atlasConnectionString =
            "mongodb+srv://synthetic-user:synthetic-password@cluster0.example.mongodb.net/?retryWrites=true&w=majority";

        using var serviceProvider = CreateServiceProvider(atlasConnectionString, ValidDatabaseName);

        var settings = serviceProvider.GetRequiredService<IOptions<MongoDbSettings>>().Value;

        Assert.Equal(atlasConnectionString, settings.ConnectionString);
    }

    [Fact]
    public void DependencyInjectionRegistersMongoClientAndDatabase()
    {
        using var serviceProvider = CreateServiceProvider(ValidConnectionString, ValidDatabaseName);

        Assert.IsAssignableFrom<IMongoClient>(serviceProvider.GetRequiredService<IMongoClient>());
        Assert.IsAssignableFrom<IMongoDatabase>(serviceProvider.GetRequiredService<IMongoDatabase>());
    }

    [Fact]
    public void MongoClientIsSingletonAcrossIndependentScopes()
    {
        using var serviceProvider = CreateServiceProvider(ValidConnectionString, ValidDatabaseName);
        using var firstScope = serviceProvider.CreateScope();
        using var secondScope = serviceProvider.CreateScope();

        var first = firstScope.ServiceProvider.GetRequiredService<IMongoClient>();
        var second = secondScope.ServiceProvider.GetRequiredService<IMongoClient>();

        Assert.Same(first, second);
    }

    [Fact]
    public void MongoDatabaseIsSingletonAcrossIndependentScopes()
    {
        using var serviceProvider = CreateServiceProvider(ValidConnectionString, ValidDatabaseName);
        using var firstScope = serviceProvider.CreateScope();
        using var secondScope = serviceProvider.CreateScope();

        var first = firstScope.ServiceProvider.GetRequiredService<IMongoDatabase>();
        var second = secondScope.ServiceProvider.GetRequiredService<IMongoDatabase>();

        Assert.Same(first, second);
    }

    [Fact]
    public void MongoDatabaseUsesConfiguredDatabaseName()
    {
        const string databaseName = "configured_database";
        using var serviceProvider = CreateServiceProvider(ValidConnectionString, databaseName);

        var database = serviceProvider.GetRequiredService<IMongoDatabase>();

        Assert.Equal(databaseName, database.DatabaseNamespace.DatabaseName);
    }

    [Fact]
    public async Task HostStartupFailsWhenRequiredConfigurationIsMissing()
    {
        var configuration = CreateConfiguration(null, ValidDatabaseName);
        using var host = new HostBuilder()
            .ConfigureServices((_, services) => services.AddInfrastructure(configuration))
            .Build();

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    [Fact]
    public void ValidationErrorsDoNotExposeConnectionCredentials()
    {
        const string syntheticPassword = "synthetic-password-not-a-secret";
        var connectionString = $"mongodb://user:{syntheticPassword}@/database";
        using var serviceProvider = CreateServiceProvider(connectionString, ValidDatabaseName);

        var exception = Assert.Throws<OptionsValidationException>(() =>
            serviceProvider.GetRequiredService<IOptions<MongoDbSettings>>().Value);

        Assert.DoesNotContain(syntheticPassword, exception.ToString(), StringComparison.Ordinal);
        Assert.Contains("MongoDB:ConnectionString", exception.Message, StringComparison.Ordinal);
    }

    private static void AssertConfigurationIsInvalid(string? connectionString, string? databaseName)
    {
        using var serviceProvider = CreateServiceProvider(connectionString, databaseName);

        Assert.Throws<OptionsValidationException>(() =>
            serviceProvider.GetRequiredService<IOptions<MongoDbSettings>>().Value);
    }

    private static ServiceProvider CreateServiceProvider(string? connectionString, string? databaseName)
    {
        var services = new ServiceCollection();
        services.AddInfrastructure(CreateConfiguration(connectionString, databaseName));

        return services.BuildServiceProvider();
    }

    private static IConfiguration CreateConfiguration(string? connectionString, string? databaseName)
    {
        var configuration = new ConfigurationManager();
        configuration["MongoDB:ConnectionString"] = connectionString;
        configuration["MongoDB:DatabaseName"] = databaseName;

        return configuration;
    }
}
