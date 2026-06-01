# Architecture

Rupture is split into small packages so the CLI, ASP.NET Core middleware, scenario parser, reporter, and testing helpers can evolve independently.

## Modules

- `Rupture.Core`: scenario model, fault model, run results, duration parsing, and resilience score.
- `Rupture.Scenarios`: YAML loading and validation.
- `Rupture.AspNetCore`: `AddRupture()` and `UseRupture()` middleware for controlled fault injection.
- `Rupture.Reporter`: Markdown report generation.
- `Rupture.Testing`: probes and invariant evaluators used by the CLI and tests.
- `Rupture.Cli`: `Rupture run` and `Rupture report`.

## Sample System

The ecommerce sample represents a checkout path:

1. `Gateway.Api` receives `POST /checkout`.
2. `Orders.Api` creates a pending order in PostgreSQL.
3. `Inventory.Api` reserves stock in PostgreSQL.
4. `Payments.Api` processes payment and can be broken by Rupture headers.
5. `Notifications.Worker` records idempotent confirmations for paid orders. RabbitMQ is included in the local stack for broker-focused scenarios and is the intended next adapter for event injection.

The sample is intentionally small. The value is in observing how a real distributed flow reacts to failure, not in CRUD surface area.

## Fault Path

The CLI loads a YAML scenario, sends a checkout request to the gateway, forwards `X-Rupture-*` headers through the call chain, and the target service injects the requested failure.

Example headers:

```http
X-Rupture-Scenario: payment-timeout
X-Rupture-Service: Payments.Api
X-Rupture-Fault: latency
X-Rupture-Duration: 8000
```

## Reporting

The report combines:

- scenario metadata
- affected services
- injected faults
- request observations
- trace hints
- business invariant results
- impact and recommendations
- resilience score from 0 to 100
