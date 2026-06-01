using Spectre.Console;

namespace Rupture.Cli;

public static class ReportCommandHandler
{
    public static int Execute(string reportsDirectory)
    {
        if (!Directory.Exists(reportsDirectory))
        {
            AnsiConsole.MarkupLine($"[red]Reports directory not found:[/] {reportsDirectory}");
            return 1;
        }

        var latest = Directory.GetFiles(reportsDirectory, "*.md")
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();

        if (latest is null)
        {
            AnsiConsole.MarkupLine($"[yellow]No Markdown reports found in {reportsDirectory}.[/]");
            return 1;
        }

        AnsiConsole.Write(new Rule(Path.GetFileName(latest)));
        AnsiConsole.WriteLine(File.ReadAllText(latest));
        return 0;
    }
}
