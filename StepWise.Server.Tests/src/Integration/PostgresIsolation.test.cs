using Npgsql;

namespace StepWise.Server.Tests;

public class PostgresIsolationTests
{
    [Fact]
    public async Task Fixtures_ConcurrentAndRestarted_HaveIndependentDisposableData()
    {
        var starts = new[]
        {
            AspirePostgres.StartAsync(),
            AspirePostgres.StartAsync(),
        };
        await RunWithDatabasesAsync(starts, async databases =>
        {
            var endpoints = databases
                .Select(database => new NpgsqlConnectionStringBuilder(database.ConnectionString))
                .Select(connection => (connection.Host, connection.Port))
                .ToArray();

            Assert.NotEqual(endpoints[0], endpoints[1]);
            await Task.WhenAll(databases.Select(database => AddMarkerAsync(database.ConnectionString)));
            Assert.All(await Task.WhenAll(databases.Select(database => CountMarkersAsync(database.ConnectionString))),
                count => Assert.Equal(1, count));
        });

        await using var replacement = await AspirePostgres.StartAsync();
        Assert.Equal(0, await CountMarkersAsync(replacement.ConnectionString));
    }

    [Fact]
    public async Task Fixtures_OneStartupFails_DisposesSuccessfulDatabase()
    {
        var successfulStart = AspirePostgres.StartAsync();
        var startupFailure = new InvalidOperationException("Injected startup failure.");
        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() => RunWithDatabasesAsync(
            [successfulStart, Task.FromException<AspirePostgres>(startupFailure)],
            _ => throw new InvalidOperationException("Both startups must succeed before use.")));

        Assert.Same(startupFailure, failure);
        var settings = new NpgsqlConnectionStringBuilder((await successfulStart).ConnectionString)
        {
            Pooling = false,
            Timeout = 2,
        };
        await using var connection = new NpgsqlConnection(settings.ConnectionString);
        await Assert.ThrowsAsync<NpgsqlException>(() => connection.OpenAsync());
    }

    private static async Task RunWithDatabasesAsync(
        Task<AspirePostgres>[] starts,
        Func<AspirePostgres[], Task> action)
    {
        try
        {
            var databases = await Task.WhenAll(starts);
            await action(databases);
        }
        finally
        {
            await Task.WhenAll(starts
                .Where(start => start.IsCompletedSuccessfully)
                .Select(start => start.Result.DisposeAsync().AsTask()));
        }
    }

    private static async Task AddMarkerAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE isolation_markers (id integer PRIMARY KEY);
            INSERT INTO isolation_markers VALUES (1);
            """;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<long> CountMarkersAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT count(*) FROM pg_catalog.pg_tables WHERE tablename = 'isolation_markers'";
        return (long)(await command.ExecuteScalarAsync() ?? 0L);
    }
}
