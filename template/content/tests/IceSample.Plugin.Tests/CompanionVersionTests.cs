using IceSample.Plugin.Companion;

namespace IceSample.Plugin.Tests;

public class CompanionVersionTests
{
    [Theory]
    [InlineData("1.2.3", 1, 2, 3)]
    [InlineData("v1.2.3", 1, 2, 3)]
    [InlineData("1.2.3-beta.4", 1, 2, 3)]
    [InlineData("1.2.3+abc", 1, 2, 3)]
    [InlineData("0.1.0.104", 0, 1, 0)]
    public void Parses(string value, int major, int minor, int patch)
    {
        Assert.True(CompanionVersion.TryParse(value, out var v));
        Assert.Equal(new CompanionVersion(major, minor, patch), v);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1.2")]
    [InlineData("one.two.three")]
    [InlineData("1.2.3 extra")]
    public void Refuses(string? value)
    {
        Assert.False(CompanionVersion.TryParse(value, out _));
    }

    [Theory]
    [InlineData("1.2.0", "1.2.9", true)]
    [InlineData("1.2.0", "1.3.0", false)]
    [InlineData("2.0.0", "1.0.0", false)]
    public void Matches_on_major_and_minor(string a, string b, bool expected)
    {
        Assert.True(CompanionVersion.TryParse(a, out var va));
        Assert.True(CompanionVersion.TryParse(b, out var vb));
        Assert.Equal(expected, va.IsCompatibleWith(vb));
    }
}
