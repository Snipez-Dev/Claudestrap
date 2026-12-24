using Claudestrap.RobloxInterfaces;

namespace Claudestrap.Tests;

public class KrypticApiTests
{
    [Fact]
    public void SelectsLastSupportedVersionInApiOrder()
    {
        const string json = """
            {"versions":[
              {"version":"version-1111111111111111","release":"0.1.0","supported":true},
              {"version":"version-2222222222222222","release":"0.2.0","supported":true}
            ]}
            """;

        var selected = KrypticAPI.SelectSupportedVersion(json);

        Assert.Equal("version-2222222222222222", selected?.VersionGuid);
        Assert.Equal("0.2.0", selected?.Release);
    }

    [Fact]
    public void IgnoresLaterUnsupportedVersion()
    {
        const string json = """
            {"versions":[
              {"version":"version-1111111111111111","supported":true},
              {"version":"version-2222222222222222","supported":false}
            ]}
            """;

        Assert.Equal("version-1111111111111111", KrypticAPI.SelectSupportedVersion(json)?.VersionGuid);
    }

    [Theory]
    [InlineData("{\"versions\":[]}")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\"versions\":[{\"version\":\"version-wrong\",\"supported\":true}]}")]
    [InlineData("{\"versions\":[{\"version\":\"version-1111111111111111\",\"supported\":true},{\"version\":\"version-wrong\",\"supported\":true}]}")]
    [InlineData("{\"versions\":[{\"version\":\"version-1111111111111111\",\"supported\":false}]}")]
    public void RejectsUnusableResponses(string json)
    {
        Assert.Null(KrypticAPI.SelectSupportedVersion(json));
    }
}
