using Dapper;
using Npgsql;
using Rupture.Core;
using Rupture.Testing;
using Testcontainers.PostgreSql;
using Xunit;

namespace Rupture.IntegrationTests;

public sealed class BusinessInvariantEvaluatorTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithDatabase("ecommerce")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    [Fact]
    public async Task EvaluateAsync_detects_paid_order_without_reserved_stock()
    {
        await using var connection = new NpgsqlConnection(_postgres.GetConnectionString());
        await connection.ExecuteAsync("""
            CREATE TABLE orders (order_id UUID PRIMARY KEY, status TEXT NOT NULL);
            CREATE TABLE inventory_reservations (order_id UUID PRIMARY KEY);
            INSERT INTO orders (order_id, status) VALUES ('11111111-1111-1111-1111-111111111111', 'Paid');
            """);

        var scenario = new ChaosScenario
        {
            Name = "payment-timeout",
            Description = "Slow payment provider",
            Target = new ChaosTarget { Service = "Payments.Api", Endpoint = "POST /payments" },
            Faults = [new FaultDefinition { Type = FaultType.Latency, Duration = TimeSpan.FromSeconds(8) }],
            Expectations =
            [
                new ExpectationDefinition
                {
                    Name = "paid_orders_must_have_reserved_stock",
                    Type = ExpectationType.BusinessInvariant,
                    Query = """
                        SELECT COUNT(*)
                        FROM orders o
                        LEFT JOIN inventory_reservations r ON r.order_id = o.order_id
                        WHERE o.status = 'Paid'
                        AND r.order_id IS NULL
                        """,
                    Expected = "0"
                }
            ]
        };

        var results = await new BusinessInvariantEvaluator().EvaluateAsync(scenario, _postgres.GetConnectionString());

        var result = Assert.Single(results);
        Assert.False(result.Passed);
        Assert.Equal("1", result.Actual);
    }
}
