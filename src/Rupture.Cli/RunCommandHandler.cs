using Rupture.Core;
using Rupture.Reporter;
using Spectre.Console;

namespace Rupture.Cli;

public sealed class RunCommandHandler
{
    public async Task<int> ExecuteAsync(RuptureRunCliOptions cliOptions, CancellationToken cancellationToken = default)
    {
        try
        {
            AnsiConsole.MarkupLine($"[bold]Scenario:[/] {cliOptions.Scenario}");
            AnsiConsole.WriteLine();

            var runner = new RuptureScenarioRunner();
            var result = await AnsiConsole.Status()
                .Spinner(Spinner.Known.Dots)
                .StartAsync("Running Rupture scenario...", async ctx =>
                {
                    ctx.Status("Loading scenario...");
                    await Task.Delay(100, cancellationToken);
                    ctx.Status("Injecting configured faults...");
                    ctx.Status("Sending checkout request...");
                    ctx.Status("Collecting telemetry...");
                    ctx.Status("Validating business invariants...");

                    return await runner.RunAsync(new RuptureRunOptions
                    {
                        ScenarioNameOrPath = cliOptions.Scenario,
                        ScenariosDirectory = cliOptions.ScenariosDirectory,
                        ReportsDirectory = cliOptions.ReportsDirectory,
                        BaseUrl = cliOptions.BaseUrl,
                        CheckoutPath = cliOptions.CheckoutPath,
                        ConnectionString = cliOptions.ConnectionString,
                        DryRun = cliOptions.DryRun,
                        Verbose = cliOptions.Verbose
                    }, cancellationToken);
                });

            AnsiConsole.MarkupLine($"Injecting [yellow]{DescribeFault(result)}[/] into [bold]{result.Scenario.Target.Service}[/]...");
            AnsiConsole.MarkupLine("Sending checkout request...");
            AnsiConsole.MarkupLine("Collecting telemetry...");
            AnsiConsole.MarkupLine("Validating business invariants...");
            AnsiConsole.MarkupLine("Generating report...");

            var writer = new MarkdownReportWriter();
            var reportPath = await writer.WriteAsync(result, cliOptions.ReportsDirectory, cancellationToken);

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine($"Result: {(result.Passed ? "[green]Passed[/]" : "[red]Failed[/]")}");
            AnsiConsole.WriteLine(result.Impact);

            var failedInvariant = result.Invariants.FirstOrDefault(invariant => !invariant.Passed);
            if (failedInvariant is not null)
            {
                AnsiConsole.WriteLine();
                AnsiConsole.MarkupLine("[red]Failed invariant:[/]");
                AnsiConsole.WriteLine(ToHumanInvariant(failedInvariant.Name));
            }

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[bold]Suggested fix:[/]");
            AnsiConsole.WriteLine(result.Recommendation);
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine($"Report: [link]{reportPath}[/]");

            return result.Passed ? 0 : 2;
        }
        catch (Exception exception) when (exception is FileNotFoundException or ScenarioValidationException or InvalidOperationException)
        {
            AnsiConsole.MarkupLine($"[red]Rupture failed:[/] {exception.Message}");
            return 1;
        }
    }

    private static string DescribeFault(RuptureRunResult result)
    {
        var fault = result.InjectedFaults.FirstOrDefault();
        if (fault is null)
        {
            return "no fault";
        }

        return fault.Duration is null
            ? fault.Type.ToString()
            : $"{DurationText.Format(fault.Duration)} {fault.Type}";
    }

    private static string ToHumanInvariant(string name) => name switch
    {
        "paid_orders_must_have_reserved_stock" => "Paid orders must not exist without reserved stock.",
        "order_should_not_remain_pending_forever" => "Orders must not remain pending forever.",
        _ => name.Replace('_', ' ')
    };
}
