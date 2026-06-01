using Ecommerce.ServiceDefaults;
using Rupture.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddRupture(options => options.ServiceName = "Payments.Api");

var app = builder.Build();
app.UseRupture();
app.MapDefaultEndpoints();

app.MapPost("/payments", (ProcessPaymentRequest request) =>
{
    return Results.Ok(new PaymentResponse(request.OrderId, "Processed", request.Amount));
});

app.Run();

public sealed record ProcessPaymentRequest(Guid OrderId, string PaymentMethod, decimal Amount);
public sealed record PaymentResponse(Guid OrderId, string Status, decimal Amount);

public partial class Program;
