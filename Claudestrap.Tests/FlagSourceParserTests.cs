using Claudestrap.Utility;

namespace Claudestrap.Tests;

public class FlagSourceParserTests
{
    [Theory]
    [InlineData("""{"FFlagA":"True","FIntB":5}""")]
    [InlineData("""{"applicationSettings":{"FFlagA":"True","FIntB":"5"}}""")]
    [InlineData("FFlagA=True\r\nFIntB = 5\r\n")]
    [InlineData("[C++] FFlagA\n[Lua] FIntB\n")]
    public void ReadsEverySourceFormat(string text)
        => Assert.Equal(new[] { "FFlagA", "FIntB" }, FlagSourceParser.Parse(text).Keys.Order());

    [Fact]
    public void ExportIsValidJsonWithSpecialCharacters()
    {
        var flags = new Dictionary<string, string> { ["FStringX"] = "say \"hi\" C:\\x", ["FFlagA"] = "True", ["DFIntB"] = "1" };
        var back = FlagSourceParser.Parse(FlagSourceParser.ToJson(flags));
        Assert.Equal(flags.OrderBy(x => x.Key).Select(x => (x.Key, (object)x.Value)), back.OrderBy(x => x.Key).Select(x => (x.Key, x.Value)));
        Assert.Empty(FlagSourceParser.Parse(FlagSourceParser.ToJson(new Dictionary<string, string>())));
    }
}
