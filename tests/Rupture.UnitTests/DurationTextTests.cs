using Rupture.Core;
using Xunit;

namespace Rupture.UnitTests;

public sealed class DurationTextTests
{
    [Theory]
    [InlineData("250ms", 250)]
    [InlineData("8s", 8000)]
    [InlineData("1m", 60000)]
    public void Parse_supports_human_duration_values(string value, int expectedMilliseconds)
    {
        var duration = DurationText.Parse(value);

        Assert.Equal(expectedMilliseconds, (int)duration.TotalMilliseconds);
    }
}
