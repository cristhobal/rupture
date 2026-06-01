namespace Rupture.Core;

public sealed record ChaosScenario
{
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required ChaosTarget Target { get; init; }
    public IReadOnlyList<FaultDefinition> Faults { get; init; } = [];
    public IReadOnlyList<ExpectationDefinition> Expectations { get; init; } = [];
    public string? Impact { get; init; }
    public string? SuggestedFix { get; init; }
}

public sealed record ChaosTarget
{
    public required string Service { get; init; }
    public required string Endpoint { get; init; }
}

public sealed record FaultDefinition
{
    public required FaultType Type { get; init; }
    public TimeSpan? Duration { get; init; }
    public int Probability { get; init; } = 100;
    public string? EventName { get; init; }
}

public sealed record ExpectationDefinition
{
    public required string Name { get; init; }
    public required ExpectationType Type { get; init; }
    public TimeSpan? MaxDuration { get; init; }
    public string? Query { get; init; }
    public string? Expected { get; init; }
}

public enum FaultType
{
    Latency,
    Http500,
    Timeout,
    DuplicateEvent
}

public enum ExpectationType
{
    HttpResponseTime,
    BusinessInvariant
}
