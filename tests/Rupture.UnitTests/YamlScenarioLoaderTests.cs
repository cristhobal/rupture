using Rupture.Core;
using Rupture.Scenarios;
using Xunit;

namespace Rupture.UnitTests;

public sealed class YamlScenarioLoaderTests
{
    [Fact]
    public async Task LoadAsync_maps_payment_timeout_scenario()
    {
        var loader = new YamlScenarioLoader();

        var scenario = await loader.LoadAsync(Path.Combine(FindRepoRoot(), "scenarios", "payment-timeout.yaml"));

        Assert.Equal("payment-timeout", scenario.Name);
        Assert.Equal("Payments.Api", scenario.Target.Service);
        Assert.Equal(FaultType.Latency, scenario.Faults.Single().Type);
        Assert.Contains(scenario.Expectations, expectation => expectation.Type == ExpectationType.BusinessInvariant);
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "scenarios")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Could not find repository root.");
    }
}
