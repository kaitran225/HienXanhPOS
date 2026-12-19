using POS.Core.Services;
using Xunit;

namespace POS.Domain.Tests;

public sealed class SalesLogPolicyTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("auto", true)]
    [InlineData("include", true)]
    [InlineData("EXCLUDE", true)]
    [InlineData("bogus", false)]
    public void IsValidReportMode_matches_contract(string? mode, bool valid) =>
        Assert.Equal(valid, SalesLogPolicy.IsValidReportMode(mode));

    [Fact]
    public void Counts_modes()
    {
        Assert.True(SalesLogPolicy.Counts("auto", false));
        Assert.False(SalesLogPolicy.Counts("auto", true));
        Assert.True(SalesLogPolicy.Counts("include", true));
        Assert.False(SalesLogPolicy.Counts("exclude", false));
        Assert.Equal("auto", SalesLogPolicy.NormalizeReportMode(" unknown "));
    }
}
