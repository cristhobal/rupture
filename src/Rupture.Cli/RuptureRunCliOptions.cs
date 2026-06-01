namespace Rupture.Cli;

public sealed record RuptureRunCliOptions
{
    public required string Scenario { get; init; }
    public required string ScenariosDirectory { get; init; }
    public required string ReportsDirectory { get; init; }
    public required Uri BaseUrl { get; init; }
    public required string CheckoutPath { get; init; }
    public string? ConnectionString { get; init; }
    public bool DryRun { get; init; }
    public bool Verbose { get; init; }
}
