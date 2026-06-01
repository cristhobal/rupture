using Ecommerce.ServiceDefaults;
using Microsoft.Extensions.Http.Resilience;
using Rupture.AspNetCore;
using System.Net.Http.Json;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddRupture(options => options.ServiceName = "Gateway.Api");

builder.Services.AddHttpClient("orders", client => client.BaseAddress = new Uri(builder.Configuration["Services:Orders"] ?? "http://localhost:5101"))
    .AddStandardResilienceHandler();
builder.Services.AddHttpClient("inventory", client => client.BaseAddress = new Uri(builder.Configuration["Services:Inventory"] ?? "http://localhost:5102"))
    .AddStandardResilienceHandler();
builder.Services.AddHttpClient("payments", client => client.BaseAddress = new Uri(builder.Configuration["Services:Payments"] ?? "http://localhost:5103"))
    .AddStandardResilienceHandler();

var app = builder.Build();
app.UseRupture();
app.MapDefaultEndpoints();

app.MapPost("/checkout", async (CheckoutRequest request, IHttpClientFactory httpClientFactory, HttpContext httpContext, CancellationToken cancellationToken) =>
{
    var headers = ForwardRuptureHeaders(httpContext);
    var orders = httpClientFactory.CreateClient("orders");
    var inventory = httpClientFactory.CreateClient("inventory");
    var payments = httpClientFactory.CreateClient("payments");

    using var createOrder = new HttpRequestMessage(HttpMethod.Post, "/orders")
    {
        Content = JsonContent.Create(new CreateOrderRequest(request.CustomerId, request.Sku, request.Quantity))
    };
    CopyHeaders(headers, createOrder);
    var orderResponse = await orders.SendAsync(createOrder, cancellationToken);
    if (!orderResponse.IsSuccessStatusCode)
    {
        return Results.Problem("Order creation failed.", statusCode: StatusCodes.Status502BadGateway);
    }

    var order = await orderResponse.Content.ReadFromJsonAsync<OrderResponse>(cancellationToken) 
        ?? throw new InvalidOperationException("Orders.Api returned an empty response.");

    using var reserveStock = new HttpRequestMessage(HttpMethod.Post, "/inventory/reservations")
    {
        Content = JsonContent.Create(new ReserveStockRequest(order.OrderId, request.Sku, request.Quantity))
    };
    CopyHeaders(headers, reserveStock);
    var inventoryResponse = await inventory.SendAsync(reserveStock, cancellationToken);
    if (!inventoryResponse.IsSuccessStatusCode)
    {
        return Results.Problem("Inventory reservation failed.", statusCode: StatusCodes.Status409Conflict);
    }

    using var payment = new HttpRequestMessage(HttpMethod.Post, "/payments")
    {
        Content = JsonContent.Create(new ProcessPaymentRequest(order.OrderId, request.PaymentMethod, 100))
    };
    CopyHeaders(headers, payment);
    var paymentResponse = await payments.SendAsync(payment, cancellationToken);
    if (!paymentResponse.IsSuccessStatusCode)
    {
        return Results.Problem("Payment failed.", statusCode: StatusCodes.Status504GatewayTimeout);
    }

    await orders.PostAsJsonAsync($"/orders/{order.OrderId}/mark-paid", new MarkPaidRequest(order.OrderId), cancellationToken);
    return Results.Accepted($"/orders/{order.OrderId}", new CheckoutResponse(order.OrderId, "Accepted"));
});

app.Run();

static Dictionary<string, string[]> ForwardRuptureHeaders(HttpContext context) =>
    context.Request.Headers
        .Where(header => header.Key.StartsWith("X-Rupture-", StringComparison.OrdinalIgnoreCase))
        .ToDictionary(header => header.Key, header => header.Value.ToArray());

static void CopyHeaders(Dictionary<string, string[]> headers, HttpRequestMessage request)
{
    foreach (var (key, values) in headers)
    {
        request.Headers.TryAddWithoutValidation(key, values);
    }
}

public sealed record CheckoutRequest(string CustomerId, string Sku, int Quantity, string PaymentMethod);
public sealed record CheckoutResponse(Guid OrderId, string Status);
public sealed record CreateOrderRequest(string CustomerId, string Sku, int Quantity);
public sealed record ReserveStockRequest(Guid OrderId, string Sku, int Quantity);
public sealed record ProcessPaymentRequest(Guid OrderId, string PaymentMethod, decimal Amount);
public sealed record MarkPaidRequest(Guid OrderId);
public sealed record OrderResponse(Guid OrderId, string Status);

public partial class Program;
