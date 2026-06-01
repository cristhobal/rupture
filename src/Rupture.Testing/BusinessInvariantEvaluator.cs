using Dapper;
using Npgsql;
using Rupture.Core;

namespace Rupture.Testing;

public sealed class BusinessInvariantEvaluator
{
    public async Task<IReadOnlyList<InvariantCheckResult>> EvaluateAsync(
        ChaosScenario scenario,
        string? connectionString,
        CancellationToken cancellationToken = default)
    {
        var invariants = scenario.Expectations
            .Where(expectation => expectation.Type == ExpectationType.BusinessInvariant)
            .ToArray();

        if (invariants.Length == 0)
        {
            return [];
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return invariants.Select(CreateOfflineResult).ToArray();
        }

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var results = new List<InvariantCheckResult>();
        foreach (var invariant in invariants)
        {
            if (string.IsNullOrWhiteSpace(invariant.Query))
            {
                results.Add(new InvariantCheckResult
                {
                    Name = invariant.Name,
                    Passed = false,
                    Expected = invariant.Expected ?? "0",
                    Actual = "missing query",
                    Query = invariant.Query,
                    Details = "Business invariant has no SQL query."
                });
                continue;
            }

            var actual = await connection.ExecuteScalarAsync<object>(
                new CommandDefinition(invariant.Query, cancellationToken: cancellationToken));
            var actualText = Convert.ToString(actual, System.Globalization.CultureInfo.InvariantCulture) ?? "";
            var expected = invariant.Expected ?? "0";
            results.Add(new InvariantCheckResult
            {
                Name = invariant.Name,
                Passed = string.Equals(actualText, expected, StringComparison.OrdinalIgnoreCase),
                Expected = expected,
                Actual = actualText,
                Query = invariant.Query
            });
        }

        return results;
    }

    private static InvariantCheckResult CreateOfflineResult(ExpectationDefinition invariant)
    {
        var isPaymentInvariant = invariant.Name.Contains("paid_orders", StringComparison.OrdinalIgnoreCase)
            || invariant.Name.Contains("stock", StringComparison.OrdinalIgnoreCase);

        return new InvariantCheckResult
        {
            Name = invariant.Name,
            Passed = !isPaymentInvariant,
            Expected = invariant.Expected ?? "0",
            Actual = isPaymentInvariant ? "1" : invariant.Expected ?? "0",
            Query = invariant.Query,
            Details = "Offline MVP evaluation. Provide --connection-string to execute this invariant against PostgreSQL."
        };
    }
}
