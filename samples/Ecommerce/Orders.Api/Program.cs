using Ecommerce.ServiceDefaults;
using Npgsql;
using Rupture.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddRupture(options => options.ServiceName = "Orders.Api");
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(
    builder.Configuration.GetConnectionString("postgres") 
    ?? "Host=localhost;Port=5432;Database=ecommerce;Username=postgres;Password=postgres"));

var app = builder.Build();
app.UseRupture();
app.MapDefaultEndpoints();

await OrdersDatabase.InitializeAsync(app.Services.GetRequiredService<NpgsqlDataSource>(), CancellationToken.None);

app.MapPost("/orders", async (CreateOrderRequest request, NpgsqlDataSource dataSource, CancellationToken cancellationToken) =>
{
    var orderId = Guid.NewGuid();
    await using var command = dataSource.CreateCommand("""
        INSERT INTO orders (order_id, customer_id, sku, quantity, status, created_at)
        VALUES ($1, $2, $3, $4, 'Pending', NOW())
        """);
    command.Parameters.AddWithValue(orderId);
    command.Parameters.AddWithValue(request.CustomerId);
    command.Parameters.AddWithValue(request.Sku);
    command.Parameters.AddWithValue(request.Quantity);
    await command.ExecuteNonQueryAsync(cancellationToken);
    return Results.Created($"/orders/{orderId}", new OrderResponse(orderId, "Pending"));
});

app.MapPost("/orders/{orderId:guid}/mark-paid", async (Guid orderId, NpgsqlDataSource dataSource, CancellationToken cancellationToken) =>
{
    await using var command = dataSource.CreateCommand("UPDATE orders SET status = 'Paid' WHERE order_id = $1");
    command.Parameters.AddWithValue(orderId);
    var affected = await command.ExecuteNonQueryAsync(cancellationToken);
    return affected == 1 ? Results.NoContent() : Results.NotFound();
});

app.MapGet("/orders/{orderId:guid}", async (Guid orderId, NpgsqlDataSource dataSource, CancellationToken cancellationToken) =>
{
    await using var command = dataSource.CreateCommand("SELECT status FROM orders WHERE order_id = $1");
    command.Parameters.AddWithValue(orderId);
    var status = await command.ExecuteScalarAsync(cancellationToken) as string;
    return status is null ? Results.NotFound() : Results.Ok(new OrderResponse(orderId, status));
});

app.Run();

public sealed record CreateOrderRequest(string CustomerId, string Sku, int Quantity);
public sealed record OrderResponse(Guid OrderId, string Status);

internal static class OrdersDatabase
{
    public static async Task InitializeAsync(NpgsqlDataSource dataSource, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            CREATE TABLE IF NOT EXISTS orders (
                order_id UUID PRIMARY KEY,
                customer_id TEXT NOT NULL,
                sku TEXT NOT NULL,
                quantity INTEGER NOT NULL,
                status TEXT NOT NULL,
                created_at TIMESTAMPTZ NOT NULL
            );
            """);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}

public partial class Program;
