using System.CommandLine;
using Rupture.Cli;

var scenarioArgument = new Argument<string>("scenario", description: "Scenario name or YAML path.");
var scenariosDirOption = new Option<string>("--scenarios-dir", getDefaultValue: () => "scenarios", description: "Directory that contains YAML scenarios.");
var reportsDirOption = new Option<string>("--output", getDefaultValue: () => "reports", description: "Directory where Markdown reports are written.");
var baseUrlOption = new Option<Uri>("--base-url", getDefaultValue: () => new Uri("http://localhost:8080"), description: "Gateway base URL.");
var checkoutPathOption = new Option<string>("--checkout-path", getDefaultValue: () => "/checkout", description: "Checkout endpoint path.");
var connectionStringOption = new Option<string?>("--connection-string", description: "PostgreSQL connection string for business invariants.");
var dryRunOption = new Option<bool>("--dry-run", description: "Do not call the sample API; produce a deterministic MVP run.");
var verboseOption = new Option<bool>("--verbose", description: "Print additional execution details.");

var runCommand = new Command("run", "Run a Rupture scenario against a local system.")
{
    scenarioArgument,
    scenariosDirOption,
    reportsDirOption,
    baseUrlOption,
    checkoutPathOption,
    connectionStringOption,
    dryRunOption,
    verboseOption
};

runCommand.SetHandler(async (
    string scenario,
    string scenariosDirectory,
    string reportsDirectory,
    Uri baseUrl,
    string checkoutPath,
    string? connectionString,
    bool dryRun,
    bool verbose) =>
{
    var options = new RuptureRunCliOptions
    {
        Scenario = scenario,
        ScenariosDirectory = scenariosDirectory,
        ReportsDirectory = reportsDirectory,
        BaseUrl = baseUrl,
        CheckoutPath = checkoutPath,
        ConnectionString = connectionString,
        DryRun = dryRun,
        Verbose = verbose
    };

    Environment.ExitCode = await new RunCommandHandler().ExecuteAsync(options);
}, scenarioArgument, scenariosDirOption, reportsDirOption, baseUrlOption, checkoutPathOption, connectionStringOption, dryRunOption, verboseOption);

var reportCommand = new Command("report", "Print the latest Rupture Markdown report.");
var reportDirectoryOption = new Option<string>("--reports-dir", getDefaultValue: () => "reports", description: "Directory that contains generated reports.");
reportCommand.AddOption(reportDirectoryOption);
reportCommand.SetHandler((string reportsDirectory) =>
{
    Environment.ExitCode = ReportCommandHandler.Execute(reportsDirectory);
}, reportDirectoryOption);

var root = new RootCommand("Rupture breaks your .NET microservices on purpose, so production does not have to.")
{
    runCommand,
    reportCommand
};

var invokeCode = await root.InvokeAsync(args);
return Environment.ExitCode != 0 ? Environment.ExitCode : invokeCode;
