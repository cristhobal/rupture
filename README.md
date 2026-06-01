# Rupture

Rupture breaks your .NET microservices on purpose, so production does not have to.

Rupture is a chaos engineering tool for local .NET microservice systems. It injects controlled failures, collects request observations, validates business invariants, and generates a technical Markdown report that explains whether the system recovered safely.

This is not a CRUD app or a generic dashboard. The MVP is designed as an engineering portfolio project: a CLI, ASP.NET Core middleware, YAML scenarios, a realistic ecommerce sample, automated tests, and architecture documentation.

## What It Does

- Runs chaos scenarios from YAML.
- Injects latency, HTTP 500, timeout, and duplicate event faults.
- Targets ASP.NET Core Minimal API services through internal `X-Rupture-*` headers.
- Validates HTTP expectations and SQL business invariants.
- Generates a Markdown report with impact, recommendations, and a resilience score.
- Includes an ecommerce sample with Gateway, Orders, Inventory, Payments, and Notifications services.

## Stack

- .NET 10 and C#
- ASP.NET Core Minimal APIs
- Aspire AppHost
- PostgreSQL, Redis, RabbitMQ
- OpenTelemetry
- Microsoft.Extensions.Http.Resilience and Polly
- xUnit and Testcontainers
- Docker
- System.CommandLine
- Spectre.Console
- YAML scenarios

## Repository Layout

```text
Rupture/
├── src/
│   ├── Rupture.Cli/
│   ├── Rupture.Core/
│   ├── Rupture.AspNetCore/
│   ├── Rupture.Scenarios/
│   ├── Rupture.Reporter/
│   └── Rupture.Testing/
├── samples/Ecommerce/
├── scenarios/
├── tests/
└── docs/
```

## Quick Start

Install .NET 10 SDK and Docker.

```bash
dotnet restore Rupture.slnx
dotnet build Rupture.slnx
dotnet test Rupture.slnx
```

Run a deterministic demo without starting services:

```bash
dotnet run --project src/Rupture.Cli -- run payment-timeout --dry-run
dotnet run --project src/Rupture.Cli -- report
```

Expected shape:

```text
Scenario: payment-timeout

Injecting 8s latency into Payments.Api...
Sending checkout request...
Collecting telemetry...
Validating business invariants...
Generating report...

Result: Failed

The system recovered technically, but violated a business invariant or latency objective.
```

## Run Against the Ecommerce Sample

Start local infrastructure:

```bash
docker compose up -d
```

Start services in separate terminals:

```bash
dotnet run --project samples/Ecommerce/Orders.Api
dotnet run --project samples/Ecommerce/Inventory.Api
dotnet run --project samples/Ecommerce/Payments.Api
dotnet run --project samples/Ecommerce/Gateway.Api
```

Run the scenario:

```bash
dotnet run --project src/Rupture.Cli -- run payment-timeout \
  --base-url http://localhost:8080 \
  --connection-string "Host=localhost;Port=5432;Database=ecommerce;Username=postgres;Password=postgres"
```

Print the latest report:

```bash
dotnet run --project src/Rupture.Cli -- report
```

## CLI

```bash
Rupture run <scenario>
Rupture report
```

Useful options:

- `--scenarios-dir scenarios`
- `--output reports`
- `--base-url http://localhost:8080`
- `--checkout-path /checkout`
- `--connection-string "..."`
- `--dry-run`
- `--verbose`

## ASP.NET Core Integration

```csharp
builder.Services.AddRupture(options => options.ServiceName = "Payments.Api");

app.UseRupture();
```

Faults can be activated with internal headers:

```http
X-Rupture-Scenario: payment-timeout
X-Rupture-Service: Payments.Api
X-Rupture-Fault: latency
X-Rupture-Duration: 8000
```

## Scenario Example

```yaml
name: payment-timeout
description: Simulates a slow payment provider

target:
  service: Payments.Api
  endpoint: POST /payments

faults:
  - type: latency
    duration: 8s
    probability: 100

expectations:
  - name: gateway_should_not_timeout
    type: http_response_time
    maxDuration: 3s

  - name: paid_orders_must_have_reserved_stock
    type: business_invariant
    query: |
      SELECT COUNT(*)
      FROM orders o
      LEFT JOIN inventory_reservations r ON r.order_id = o.order_id
      WHERE o.status = 'Paid'
      AND r.order_id IS NULL
    expected: 0
```

## Report Output

Each run creates a Markdown report under `reports/` with:

- scenario name
- affected services
- injected faults
- requests executed
- trace hints
- business rules validated
- result and impact
- technical recommendations
- resilience score from 0 to 100

## Roadmap

- Persist run history.
- Add richer OpenTelemetry trace correlation.
- Add first-class broker fault injection.
- Add Kubernetes and Docker network chaos adapters.
- Publish `Rupture.Cli` as a .NET tool and `Rupture.AspNetCore` as a NuGet package.
