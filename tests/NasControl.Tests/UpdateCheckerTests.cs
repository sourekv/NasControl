using NasControl.Services;
using Xunit;

namespace NasControl.Tests;

/// <summary>Reading the version from the GitHub release answer (no network).</summary>
public class UpdateCheckerTests
{
    [Theory]
    [InlineData("v1.7.1", "1.7.1")]
    [InlineData("1.7.1", "1.7.1")]
    [InlineData("v1.8", "1.8.0")]
    [InlineData("v1.8.0.0", "1.8.0")]
    public void TagIsRead(string tag, string expected) =>
        Assert.Equal(Version.Parse(expected), UpdateChecker.ParseRelease($$"""{"tag_name":"{{tag}}"}"""));

    [Fact]
    public void VersionsAreComparedAsNumbers() =>
        Assert.True(UpdateChecker.ParseRelease("""{"tag_name":"v1.10.0"}""") > UpdateChecker.ParseRelease("""{"tag_name":"v1.9.2"}"""));

    [Theory]
    [InlineData("")]
    [InlineData("<html></html>")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"tag_name":null}""")]
    [InlineData("""{"tag_name":"latest"}""")]
    public void OtherAnswersAreRefused(string json) =>
        Assert.Throws<FormatException>(() => UpdateChecker.ParseRelease(json));

    [Fact]
    public void CurrentVersionHasThreeParts()
    {
        Assert.True(UpdateChecker.CurrentVersion > new Version(1, 0, 0));
        Assert.Equal(-1, UpdateChecker.CurrentVersion.Revision);
    }
}
