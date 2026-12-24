using BankingSystem.Data;
using BankingSystem.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(BankDatabase))]

namespace BankingSystem.Tests.Infrastructure
{
    // One real PostgreSQL database for the whole run, built by the real migrations. An in-memory database would not do:
    // the balance protection relies on PostgreSQL row versions and unique indexes.
    //
    // By default a throwaway container is started, which needs Docker. Set BANK_TESTS_DB to the connection string of a
    // PostgreSQL server to use that instead; a new database is created on it and dropped afterwards.
    public sealed class BankDatabase : IAsyncLifetime
    {
        private const string ServerVariable = "BANK_TESTS_DB";

        private PostgreSqlContainer? _container;
        private string? _serverConnectionString;

        public string ConnectionString { get; private set; } = null!;

        public async ValueTask InitializeAsync()
        {
            var server = Environment.GetEnvironmentVariable(ServerVariable);
            if (string.IsNullOrWhiteSpace(server))
            {
                _container = new PostgreSqlBuilder("postgres:16").Build();
                await _container.StartAsync();
                server = _container.GetConnectionString();
            }

            _serverConnectionString = server;
            ConnectionString = new NpgsqlConnectionStringBuilder(server)
            {
                Database = $"bank_tests_{Guid.NewGuid():N}"
            }.ConnectionString;

            await using var context = CreateContext();
            await context.Database.MigrateAsync();
        }

        public AppDbContext CreateContext() =>
            new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options);

        public async ValueTask DisposeAsync()
        {
            NpgsqlConnection.ClearAllPools();

            if (_container is not null)
            {
                await _container.DisposeAsync();
                return;
            }

            if (_serverConnectionString is null)
                return;

            var database = new NpgsqlConnectionStringBuilder(ConnectionString).Database;
            await using var connection = new NpgsqlConnection(_serverConnectionString);
            await connection.OpenAsync();
            await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{database}\" WITH (FORCE)", connection);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
