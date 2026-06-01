namespace Rupture.Core;

public static class ResilienceScore
{
    public static int Calculate(IReadOnlyCollection<RequestObservation> requests, IReadOnlyCollection<InvariantCheckResult> invariants)
    {
        var score = 100;

        score -= requests.Count(request => request.Error is not null) * 15;
        score -= requests.Count(request => request.StatusCode >= 500) * 15;
        score -= invariants.Count(invariant => !invariant.Passed) * 40;

        return Math.Clamp(score, 0, 100);
    }
}
