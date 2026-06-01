using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Rupture.Core;
using Rupture.Scenarios;
using Rupture.Testing;

namespace Rupture.Cli;

public sealed class RuptureScenarioRunner
{
    private readonly ScenarioFileResolver _resolver = new();
    private readonly YamlScenarioLoader _loader = new();
    private readonly BusinessInvariantEvaluator _invariants = new();

    public async Task<RuptureRunResult> RunAsync(RuptureRunOptions options, CancellationToken cancellationToken = default)
    {
        var path = _resolver.Resolve(options.ScenarioNameOrPath, options.ScenariosDirectory);
        var scenario = await _loader.LoadAsync(path, cancellationToken);
        var started = DateTimeOffset.UtcNow;

        var injectedFaults = scenario.Faults.Select(fault => new FaultInjectionRecord
        {
            Service = scenario.Target.Service,
            Endpoint = scenario.Target.Endpoint,
            Type = fault.Type,
            Duration = fault.Duration,
            Probability = fault.Probability
        }).ToArray();

        var requests = options.DryRun
            ? [CreateDryRunObservation(options.BaseUrl, options.CheckoutPath, scenario)]
            : [await CreateProbe().SendCheckoutAsync(options.BaseUrl, options.CheckoutPath, scenario, cancellationToken)];

        var expectationResults = EvaluateHttpExpectations(scenario, requests)
            .Concat(await _invariants.EvaluateAsync(scenario, options.ConnectionString, cancellationToken))
            .ToArray();
        var score = ResilienceScore.Calculate(requests, expectationResults);
        var passed = requests.All(request => request.Error is null && request.StatusCode is >= 200 and < 500)
            && expectationResults.All(invariant => invariant.Passed);

        return new RuptureRunResult
        {
            Scenario = scenario,
            Passed = passed,
            ResilienceScore = score,
            StartedAt = started,
            FinishedAt = DateTimeOffset.UtcNow,
            InjectedFaults = injectedFaults,
            Requests = requests,
            Invariants = expectationResults,
            TraceHints =
            [
                $"scenario={scenario.Name}",
                $"target.service={scenario.Target.Service}",
                $"target.endpoint={scenario.Target.Endpoint}"
            ],
            Impact = scenario.Impact ?? DefaultImpact(passed),
            Recommendation = scenario.SuggestedFix ?? DefaultRecommendation(passed)
        };
    }

    private static CheckoutProbe CreateProbe()
    {
        var services = new ServiceCollection();
        services.AddHttpClient<CheckoutProbe>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(20);
        }).AddStandardResilienceHandler();

        return services.BuildServiceProvider().GetRequiredService<CheckoutProbe>();
    }

    private static IReadOnlyList<InvariantCheckResult> EvaluateHttpExpectations(
        ChaosScenario scenario,
        IReadOnlyList<RequestObservation> requests)
    {
        var checkout = requests.FirstOrDefault(request => request.Name == "checkout");
        if (checkout is null)
        {
            return [];
        }

        return scenario.Expectations
            .Where(expectation => expectation.Type == ExpectationType.HttpResponseTime)
            .Select(expectation =>
            {
                var maxDuration = expectation.MaxDuration ?? TimeSpan.FromSeconds(3);
                return new InvariantCheckResult
                {
                    Name = expectation.Name,
                    Passed = checkout.Duration <= maxDuration && checkout.Error is null,
                    Expected = $"<= {DurationText.Format(maxDuration)}",
                    Actual = DurationText.Format(checkout.Duration),
                    Details = checkout.Error
                };
            })
            .ToArray();
    }

    private static RequestObservation CreateDryRunObservation(Uri baseUrl, string path, ChaosScenario scenario)
    {
        var duration = scenario.Faults.FirstOrDefault()?.Duration ?? TimeSpan.FromMilliseconds(250);
        return new RequestObservation
        {
            Name = "checkout",
            Method = "POST",
            Url = new Uri(baseUrl, path),
            StatusCode = 202,
            Duration = duration
        };
    }

    private static string DefaultImpact(bool passed) => passed
        ? "The system absorbed the injected fault without violating the configured expectations."
        : "The system recovered technically, but at least one expectation or business invariant failed.";

    private static string DefaultRecommendation(bool passed) => passed
        ? "Keep the scenario in regression testing and expand coverage with dependency and broker faults."
        : "Use idempotency keys, outbox pattern, bounded retries, and compensation events for failed downstream workflows.";
}
