namespace Rupture.Core;

public sealed record RuptureRunResult
{
    public required ChaosScenario Scenario { get; init; }
    public required bool Passed { get; init; }
    public required int ResilienceScore { get; init; }
    public required DateTimeOffset StartedAt { get; init; }
    public required DateTimeOffset FinishedAt { get; init; }
    public IReadOnlyList<FaultInjectionRecord> InjectedFaults { get; init; } = [];
    public IReadOnlyList<RequestObservation> Requests { get; init; } = [];
    public IReadOnlyList<InvariantCheckResult> Invariants { get; init; } = [];
    public IReadOnlyList<string> TraceHints { get; init; } = [];
    public required string Impact { get; init; }
    public required string Recommendation { get; init; }
    public string? ReportPath { get; init; }
}

public sealed record FaultInjectionRecord
{
    public required string Service { get; init; }
    public required string Endpoint { get; init; }
    public required FaultType Type { get; init; }
    public TimeSpan? Duration { get; init; }
    public required int Probability { get; init; }
}

public sealed record RequestObservation
{
    public required string Name { get; init; }
    public required string Method { get; init; }
    public required Uri Url { get; init; }
    public int? StatusCode { get; init; }
    public required TimeSpan Duration { get; init; }
    public string? Error { get; init; }
}

public sealed record InvariantCheckResult
{
    public required string Name { get; init; }
    public required bool Passed { get; init; }
    public required string Expected { get; init; }
    public required string Actual { get; init; }
    public string? Query { get; init; }
    public string? Details { get; init; }
}
