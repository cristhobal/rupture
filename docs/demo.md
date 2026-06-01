# Demo

## Fast CLI Demo

Use dry-run mode when you want to show the product flow without starting the ecommerce sample:

```bash
dotnet run --project src/Rupture.Cli -- run payment-timeout --dry-run
dotnet run --project src/Rupture.Cli -- report
```

## Local System Demo

Start dependencies:

```bash
docker compose up -d
```

Run the sample services in separate terminals:

```bash
dotnet run --project samples/Ecommerce/Orders.Api
dotnet run --project samples/Ecommerce/Inventory.Api
dotnet run --project samples/Ecommerce/Payments.Api
dotnet run --project samples/Ecommerce/Gateway.Api
```

Then run Rupture:

```bash
dotnet run --project src/Rupture.Cli -- run payment-timeout \
  --base-url http://localhost:8080 \
  --connection-string "Host=localhost;Port=5432;Database=ecommerce;Username=postgres;Password=postgres"
```

The generated Markdown report is written to `reports/`.

## Aspire Demo

With .NET Aspire installed:

```bash
dotnet run --project samples/Ecommerce/Ecommerce.AppHost
```

Use the Aspire dashboard to inspect services, logs, traces, PostgreSQL, Redis, and RabbitMQ resources.
