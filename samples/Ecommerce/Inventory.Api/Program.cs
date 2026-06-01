using Ecommerce.ServiceDefaults;
using Npgsql;
using Rupture.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddRupture(options => options.ServiceName = "Inventory.Api");
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(
    builder.Configuration.GetConnectionString("postgres") 
    ?? "Host=localhost;Port=5432;Database=ecommerce;Username=postgres;Password=postgres"));

var app = builder.Build();
app.UseRupture();
app.MapDefaultEndpoints();

await InventoryDatabase.InitializeAsync(app.Services.GetRequiredService<NpgsqlDataSource>(), CancellationToken.None);

app.MapPost("/inventory/reservations", async (ReserveStockRequest request, NpgsqlDataSource dataSource, CancellationToken cancellationToken) =>
{
    await using var command = dataSource.CreateCommand("""
        INSERT INTO inventory_reservations (order_id, sku, quantity, created_at)
        VALUES ($1, $2, $3, NOW())
        ON CONFLICT (order_id) DO NOTHING
        """);
    command.Parameters.AddWithValue(request.OrderId);
    command.Parameters.AddWithValue(request.Sku);
    command.Parameters.AddWithValue(request.Quantity);
    await command.ExecuteNonQueryAsync(cancellationToken);
    return Results.Ok(new ReservationResponse(request.OrderId, "Reserved"));
});

app.Run();

public sealed record ReserveStockRequest(Guid OrderId, string Sku, int Quantity);
public sealed record ReservationResponse(Guid OrderId, string Status);

internal static class InventoryDatabase
{
    public static async Task InitializeAsync(NpgsqlDataSource dataSource, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            CREATE TABLE IF NOT EXISTS inventory_reservations (
                order_id UUID PRIMARY KEY,
                sku TEXT NOT NULL,
                quantity INTEGER NOT NULL,
                created_at TIMESTAMPTZ NOT NULL
            );
            """);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}

public partial class Program;
