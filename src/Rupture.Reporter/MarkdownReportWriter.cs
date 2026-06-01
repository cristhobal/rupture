using System.Text;
using Rupture.Core;

namespace Rupture.Reporter;

public sealed class MarkdownReportWriter
{
    public async Task<string> WriteAsync(RuptureRunResult result, string outputDirectory, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(outputDirectory);
        var path = Path.Combine(outputDirectory, $"{result.Scenario.Name}-{result.StartedAt:yyyyMMdd-HHmmss}.md");
        var markdown = Build(result);
        await File.WriteAllTextAsync(path, markdown, cancellationToken);
        return Path.GetFullPath(path);
    }

    public string Build(RuptureRunResult result)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"# Rupture Report: {result.Scenario.Name}");
        builder.AppendLine();
        builder.AppendLine($"**Result:** {(result.Passed ? "Passed" : "Failed")}");
        builder.AppendLine($"**Resilience score:** {result.ResilienceScore}/100");
        builder.AppendLine($"**Started:** {result.StartedAt:O}");
        builder.AppendLine($"**Finished:** {result.FinishedAt:O}");
        builder.AppendLine();
        builder.AppendLine("## Scenario");
        builder.AppendLine();
        builder.AppendLine(result.Scenario.Description);
        builder.AppendLine();
        builder.AppendLine("## Affected Services");
        builder.AppendLine();
        builder.AppendLine($"- `{result.Scenario.Target.Service}` `{result.Scenario.Target.Endpoint}`");
        builder.AppendLine();
        builder.AppendLine("## Injected Faults");
        builder.AppendLine();
        foreach (var fault in result.InjectedFaults)
        {
            builder.AppendLine($"- `{fault.Type}` on `{fault.Service}` `{fault.Endpoint}`; duration `{DurationText.Format(fault.Duration)}`; probability `{fault.Probability}%`");
        }

        builder.AppendLine();
        builder.AppendLine("## Requests Executed");
        builder.AppendLine();
        foreach (var request in result.Requests)
        {
            var status = request.StatusCode?.ToString() ?? "n/a";
            var error = string.IsNullOrWhiteSpace(request.Error) ? "" : $" - {request.Error}";
            builder.AppendLine($"- `{request.Method}` `{request.Url}` -> `{status}` in `{DurationText.Format(request.Duration)}`{error}");
        }

        builder.AppendLine();
        builder.AppendLine("## Relevant Traces");
        builder.AppendLine();
        if (result.TraceHints.Count == 0)
        {
            builder.AppendLine("- No trace hints were captured by the MVP runner.");
        }
        else
        {
            foreach (var trace in result.TraceHints)
            {
                builder.AppendLine($"- {trace}");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Business Invariants");
        builder.AppendLine();
        foreach (var invariant in result.Invariants)
        {
            builder.AppendLine($"- {(invariant.Passed ? "[PASS]" : "[FAIL]")} `{invariant.Name}` expected `{invariant.Expected}`, actual `{invariant.Actual}`");
            if (!string.IsNullOrWhiteSpace(invariant.Details))
            {
                builder.AppendLine($"  - {invariant.Details}");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Impact");
        builder.AppendLine();
        builder.AppendLine(result.Impact);
        builder.AppendLine();
        builder.AppendLine("## Recommendations");
        builder.AppendLine();
        builder.AppendLine(result.Recommendation);
        return builder.ToString();
    }
}
