namespace Rupture.AspNetCore;

public sealed class RuptureOptions
{
    public bool Enabled { get; set; } = true;
    public string ServiceName { get; set; } = "";
    public string ScenarioHeader { get; set; } = "X-Rupture-Scenario";
    public string TargetServiceHeader { get; set; } = "X-Rupture-Service";
    public string FaultHeader { get; set; } = "X-Rupture-Fault";
    public string DurationHeader { get; set; } = "X-Rupture-Duration";
    public string ProbabilityHeader { get; set; } = "X-Rupture-Probability";
}
