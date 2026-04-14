using Arc.Shared.Scheduler.Configuration;
using Arc.Shared.Scheduler.Infrastructure.Database;
using Testcontainers.PostgreSql;

namespace Arc.Shared.Scheduler.IntegrationTests;

public class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("scheduler_test")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public SchedulerDbFactory CreateDbFactory()
    {
        var options = new SchedulerOptions
        {
            ConnectionString = ConnectionString,
            System = "test-system",
            ConcurrencyLimit = 5,
            ReadyWindowMinutes = 5
        };
        return new SchedulerDbFactory(options, new NullLogger());
    }

    public SchedulerOptions CreateOptions(string system = "test-system")
    {
        return new SchedulerOptions
        {
            ConnectionString = ConnectionString,
            System = system,
            ConcurrencyLimit = 5,
            ReadyWindowMinutes = 5
        };
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var factory = CreateDbFactory();
        await factory.EnsureMigrationAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync().AsTask();
    }
}

[CollectionDefinition("Postgres")]
public class PostgresCollection : ICollectionFixture<PostgresFixture> { }
