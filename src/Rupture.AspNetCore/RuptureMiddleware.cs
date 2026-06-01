using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Rupture.AspNetCore;

public sealed class RuptureMiddleware(
    RequestDelegate next,
    IOptions<RuptureOptions> options,
    ILogger<RuptureMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var rupture = options.Value;
        if (!rupture.Enabled || !context.Request.Headers.ContainsKey(rupture.ScenarioHeader))
        {
            await next(context);
            return;
        }

        var targetService = context.Request.Headers[rupture.TargetServiceHeader].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(targetService)
            && !string.Equals(targetService, rupture.ServiceName, StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        var fault = context.Request.Headers[rupture.FaultHeader].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(fault))
        {
            await next(context);
            return;
        }

        var probability = ReadIntHeader(context, rupture.ProbabilityHeader, 100);
        if (!ShouldInject(probability))
        {
            await next(context);
            return;
        }

        var scenario = context.Request.Headers[rupture.ScenarioHeader].FirstOrDefault() ?? "unknown";
        using var scope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["RuptureScenario"] = scenario,
            ["RuptureFault"] = fault,
            ["RuptureService"] = rupture.ServiceName
        });

        switch (Normalize(fault))
        {
            case "latency":
                var delay = TimeSpan.FromMilliseconds(ReadIntHeader(context, rupture.DurationHeader, 1000));
                logger.LogWarning("Injecting Rupture latency fault for {Duration}ms", delay.TotalMilliseconds);
                await Task.Delay(delay, context.RequestAborted);
                await next(context);
                return;

            case "http500":
                logger.LogWarning("Injecting Rupture HTTP 500 fault");
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await context.Response.WriteAsJsonAsync(new
                {
                    error = "Rupture injected HTTP 500",
                    scenario,
                    service = rupture.ServiceName
                }, context.RequestAborted);
                return;

            case "timeout":
                var timeout = TimeSpan.FromMilliseconds(ReadIntHeader(context, rupture.DurationHeader, 30000));
                logger.LogWarning("Injecting Rupture timeout fault for {Duration}ms", timeout.TotalMilliseconds);
                await Task.Delay(timeout, context.RequestAborted);
                context.Response.StatusCode = StatusCodes.Status504GatewayTimeout;
                return;

            case "duplicateevent":
                context.Items["Rupture.DuplicateEvent"] = true;
                logger.LogWarning("Marking request for duplicate event injection");
                await next(context);
                return;

            default:
                logger.LogWarning("Unknown Rupture fault '{Fault}'", fault);
                await next(context);
                return;
        }
    }

    private static bool ShouldInject(int probability)
    {
        if (probability >= 100)
        {
            return true;
        }

        if (probability <= 0)
        {
            return false;
        }

        return Random.Shared.Next(1, 101) <= probability;
    }

    private static int ReadIntHeader(HttpContext context, string headerName, int fallback)
    {
        var value = context.Request.Headers[headerName].FirstOrDefault();
        return int.TryParse(value, out var parsed) ? parsed : fallback;
    }

    private static string Normalize(string value) =>
        value.Replace("-", "", StringComparison.Ordinal).Replace("_", "", StringComparison.Ordinal).ToLowerInvariant();
}
