using Rupture.Scenarios;
using Xunit;

namespace Rupture.SampleTests;

public sealed class ScenarioCatalogTests
{
    [Theory]
    [InlineData("payment-timeout.yaml")]
    [InlineData("inventory-unavailable.yaml")]
    [InlineData("redis-down.yaml")]
    [InlineData("duplicate-event.yaml")]
    public async Task Scenario_catalog_files_are_loadable(string fileName)
    {
        var path = Path.Combine(FindRepoRoot(), "scenarios", fileName);

        var scenario = await new YamlScenarioLoader().LoadAsync(path);

        Assert.NotEmpty(scenario.Name);
        Assert.NotEmpty(scenario.Faults);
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
