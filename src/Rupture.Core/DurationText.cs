using System.Globalization;

namespace Rupture.Core;

public static class DurationText
{
    public static TimeSpan Parse(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var trimmed = value.Trim();
        if (trimmed.EndsWith("ms", StringComparison.OrdinalIgnoreCase))
        {
            return TimeSpan.FromMilliseconds(ReadNumber(trimmed[..^2]));
        }

        if (trimmed.EndsWith('s'))
        {
            return TimeSpan.FromSeconds(ReadNumber(trimmed[..^1]));
        }

        if (trimmed.EndsWith('m'))
        {
            return TimeSpan.FromMinutes(ReadNumber(trimmed[..^1]));
        }

        if (TimeSpan.TryParse(trimmed, CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }

        throw new FormatException($"Unsupported duration '{value}'. Use values like 250ms, 3s, or 1m.");
    }

    public static string Format(TimeSpan? duration)
    {
        if (duration is null)
        {
            return "n/a";
        }

        if (duration.Value.TotalMilliseconds < 1000)
        {
            return $"{duration.Value.TotalMilliseconds:0}ms";
        }

        if (duration.Value.TotalSeconds < 60)
        {
            return $"{duration.Value.TotalSeconds:0.#}s";
        }

        return $"{duration.Value.TotalMinutes:0.#}m";
    }

    private static double ReadNumber(string value) =>
        double.Parse(value.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
}
