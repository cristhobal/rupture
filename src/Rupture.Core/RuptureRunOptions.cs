namespace Rupture.Core;

public sealed record RuptureRunOptions
{
    public required string ScenarioNameOrPath { get; init; }
    public string ScenariosDirectory { get; init; } = "scenarios";
    public string ReportsDirectory { get; init; } = "reports";
    public Uri BaseUrl { get; init; } = new("http://localhost:8080");
    public string CheckoutPath { get; init; } = "/checkout";
    public string? ConnectionString { get; init; }
    public bool DryRun { get; init; }
    public bool Verbose { get; init; }
}
