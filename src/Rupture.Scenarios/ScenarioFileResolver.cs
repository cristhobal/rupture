namespace Rupture.Scenarios;

public sealed class ScenarioFileResolver
{
    public string Resolve(string scenarioNameOrPath, string scenariosDirectory)
    {
        if (File.Exists(scenarioNameOrPath))
        {
            return Path.GetFullPath(scenarioNameOrPath);
        }

        var candidate = scenarioNameOrPath.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase)
            ? scenarioNameOrPath
            : $"{scenarioNameOrPath}.yaml";

        var path = Path.Combine(scenariosDirectory, candidate);
        if (File.Exists(path))
        {
            return Path.GetFullPath(path);
        }

        throw new FileNotFoundException($"Scenario '{scenarioNameOrPath}' was not found in '{scenariosDirectory}'.", path);
    }
}
