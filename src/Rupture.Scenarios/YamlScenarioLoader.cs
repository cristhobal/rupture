using Rupture.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Rupture.Scenarios;

public sealed class YamlScenarioLoader
{
    private readonly IDeserializer _deserializer = new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .IgnoreUnmatchedProperties()
        .Build();

    public async Task<ChaosScenario> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(path);
        using var reader = new StreamReader(stream);
        var yaml = await reader.ReadToEndAsync(cancellationToken);
        var dto = _deserializer.Deserialize<ScenarioDocument>(yaml)
            ?? throw new ScenarioValidationException($"Scenario file '{path}' is empty.");

        var scenario = dto.ToScenario();
        Validate(scenario, path);
        return scenario;
    }

    private static void Validate(ChaosScenario scenario, string path)
    {
        if (string.IsNullOrWhiteSpace(scenario.Name))
        {
            throw new ScenarioValidationException($"Scenario '{path}' must define a name.");
        }

        if (string.IsNullOrWhiteSpace(scenario.Target.Service))
        {
            throw new ScenarioValidationException($"Scenario '{scenario.Name}' must define target.service.");
        }

        if (scenario.Faults.Count == 0)
        {
            throw new ScenarioValidationException($"Scenario '{scenario.Name}' must define at least one fault.");
        }
    }

    private sealed record ScenarioDocument
    {
        public string Name { get; init; } = "";
        public string Description { get; init; } = "";
        public TargetDocument Target { get; init; } = new();
        public IReadOnlyList<FaultDocument> Faults { get; init; } = [];
        public IReadOnlyList<ExpectationDocument> Expectations { get; init; } = [];
        public string? Impact { get; init; }
        public string? SuggestedFix { get; init; }

        public ChaosScenario ToScenario() => new()
        {
            Name = Name,
            Description = Description,
            Target = new ChaosTarget
            {
                Service = Target.Service,
                Endpoint = Target.Endpoint
            },
            Faults = Faults.Select(fault => fault.ToFault()).ToArray(),
            Expectations = Expectations.Select(expectation => expectation.ToExpectation()).ToArray(),
            Impact = Impact,
            SuggestedFix = SuggestedFix
        };
    }

    private sealed record TargetDocument
    {
        public string Service { get; init; } = "";
        public string Endpoint { get; init; } = "";
    }

    private sealed record FaultDocument
    {
        public string Type { get; init; } = "";
        public string? Duration { get; init; }
        public int Probability { get; init; } = 100;
        public string? EventName { get; init; }

        public FaultDefinition ToFault() => new()
        {
            Type = ParseFaultType(Type),
            Duration = string.IsNullOrWhiteSpace(Duration) ? null : DurationText.Parse(Duration),
            Probability = Probability,
            EventName = EventName
        };
    }

    private sealed record ExpectationDocument
    {
        public string Name { get; init; } = "";
        public string Type { get; init; } = "";
        public string? MaxDuration { get; init; }
        public string? Query { get; init; }
        public string? Expected { get; init; }

        public ExpectationDefinition ToExpectation() => new()
        {
            Name = Name,
            Type = ParseExpectationType(Type),
            MaxDuration = string.IsNullOrWhiteSpace(MaxDuration) ? null : DurationText.Parse(MaxDuration),
            Query = Query,
            Expected = Expected
        };
    }

    private static FaultType ParseFaultType(string value) => value.Trim().ToLowerInvariant() switch
    {
        "latency" => FaultType.Latency,
        "http500" or "http_500" or "http-500" => FaultType.Http500,
        "timeout" => FaultType.Timeout,
        "duplicateevent" or "duplicate_event" or "duplicate-event" => FaultType.DuplicateEvent,
        _ => throw new ScenarioValidationException($"Unsupported fault type '{value}'.")
    };

    private static ExpectationType ParseExpectationType(string value) => value.Trim().ToLowerInvariant() switch
    {
        "http_response_time" or "http-response-time" or "httpresponsetime" => ExpectationType.HttpResponseTime,
        "business_invariant" or "business-invariant" or "businessinvariant" => ExpectationType.BusinessInvariant,
        _ => throw new ScenarioValidationException($"Unsupported expectation type '{value}'.")
    };
}
