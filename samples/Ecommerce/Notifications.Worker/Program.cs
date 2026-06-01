using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(
    builder.Configuration.GetConnectionString("postgres")
    ?? "Host=localhost;Port=5432;Database=ecommerce;Username=postgres;Password=postgres"));
builder.Services.AddHostedService<NotificationWorker>();

var host = builder.Build();
await host.RunAsync();

internal sealed class NotificationWorker(
    NpgsqlDataSource dataSource,
    ILogger<NotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await InitializeAsync(stoppingToken);
        logger.LogInformation("Notifications.Worker started. Confirmations are idempotently recorded in notification_log.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var sent = await SendPendingConfirmationsAsync(stoppingToken);
            if (sent > 0)
            {
                logger.LogInformation("Sent {Count} order confirmation notification(s).", sent);
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            CREATE TABLE IF NOT EXISTS notification_log (
                order_id UUID PRIMARY KEY,
                sent_at TIMESTAMPTZ NOT NULL
            );
            """);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<int> SendPendingConfirmationsAsync(CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            INSERT INTO notification_log (order_id, sent_at)
            SELECT o.order_id, NOW()
            FROM orders o
            WHERE o.status = 'Paid'
            ON CONFLICT (order_id) DO NOTHING
            """);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
