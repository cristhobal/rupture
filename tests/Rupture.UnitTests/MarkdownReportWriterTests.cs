using Rupture.Core;
using Rupture.Reporter;
using Xunit;

namespace Rupture.UnitTests;

public sealed class MarkdownReportWriterTests
{
    [Fact]
    public void Build_includes_score_faults_and_recommendations()
    {
        var scenario = new ChaosScenario
        {
            Name = "payment-timeout",
            Description = "Slow payment provider",
            Target = new ChaosTarget { Service = "Payments.Api", Endpoint = "POST /payments" },
            Faults = [new FaultDefinition { Type = FaultType.Latency, Duration = TimeSpan.FromSeconds(8) }]
        };
        var result = new RuptureRunResult
        {
            Scenario = scenario,
            Passed = false,
            ResilienceScore = 60,
            StartedAt = DateTimeOffset.UtcNow,
            FinishedAt = DateTimeOffset.UtcNow,
            InjectedFaults =
            [
                new FaultInjectionRecord
                {
                    Service = "Payments.Api",
                    Endpoint = "POST /payments",
                    Type = FaultType.Latency,
                    Duration = TimeSpan.FromSeconds(8),
                    Probability = 100
                }
            ],
            Requests = [],
            Invariants = [],
            Impact = "Invariant failed.",
            Recommendation = "Use an outbox."
        };

        var markdown = new MarkdownReportWriter().Build(result);

        Assert.Contains("Resilience score:** 60/100", markdown);
        Assert.Contains("Payments.Api", markdown);
        Assert.Contains("Use an outbox.", markdown);
    }
}
