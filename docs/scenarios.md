# Scenarios

Scenarios are YAML files stored in `scenarios/`.

## payment-timeout

Injects 8 seconds of latency into `Payments.Api` for `POST /payments`.

Primary expectations:

- Gateway checkout should complete within 3 seconds.
- Paid orders must not exist without reserved stock.
- Pending orders should not remain pending forever.

## inventory-unavailable

Forces `Inventory.Api` to return HTTP 500 during stock reservation.

## redis-down

Simulates a slow or unavailable cache dependency from the gateway perspective.

## duplicate-event

Marks a request for duplicate event behavior so consumers can prove idempotency.

## YAML Shape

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
```
