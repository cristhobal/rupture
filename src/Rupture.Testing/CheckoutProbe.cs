using System.Diagnostics;
using System.Net.Http.Json;
using Rupture.Core;

namespace Rupture.Testing;

public sealed class CheckoutProbe(HttpClient httpClient)
{
    public async Task<RequestObservation> SendCheckoutAsync(
        Uri baseUrl,
        string path,
        ChaosScenario scenario,
        CancellationToken cancellationToken = default)
    {
        var url = new Uri(baseUrl, path);
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("X-Rupture-Scenario", scenario.Name);
        request.Headers.Add("X-Rupture-Service", scenario.Target.Service);

        var primaryFault = scenario.Faults.FirstOrDefault();
        if (primaryFault is not null)
        {
            request.Headers.Add("X-Rupture-Fault", ToHeaderValue(primaryFault.Type));
            if (primaryFault.Duration is not null)
            {
                request.Headers.Add("X-Rupture-Duration", primaryFault.Duration.Value.TotalMilliseconds.ToString("0"));
            }
        }

        request.Content = JsonContent.Create(new
        {
            customerId = "demo-customer",
            sku = "SKU-RUPTURE",
            quantity = 1,
            paymentMethod = "demo-card"
        });

        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            stopwatch.Stop();
            return new RequestObservation
            {
                Name = "checkout",
                Method = "POST",
                Url = url,
                StatusCode = (int)response.StatusCode,
                Duration = stopwatch.Elapsed
            };
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            stopwatch.Stop();
            return new RequestObservation
            {
                Name = "checkout",
                Method = "POST",
                Url = url,
                Duration = stopwatch.Elapsed,
                Error = exception.Message
            };
        }
    }

    private static string ToHeaderValue(FaultType type) => type switch
    {
        FaultType.Latency => "latency",
        FaultType.Http500 => "http500",
        FaultType.Timeout => "timeout",
        FaultType.DuplicateEvent => "duplicate-event",
        _ => type.ToString()
    };
}
