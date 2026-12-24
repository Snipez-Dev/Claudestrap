using System.Text.Json;
using Claudestrap.Models.APIs.Roblox;
using Claudestrap.Utility;

public class RobloxDataTests
{
    [Theory]
    [InlineData("{}")]
    [InlineData("{\"a\":{\"b\":1}}")]
    [InlineData("{\"NetworkStreamingEnabled\":\"0\",\"a\":{\"b\":{\"c\":[1]}}}")]
    public void SettingAValueKeepsTheRestOfTheFile(string json)
    {
        string? updated = RobloxLocalStorage.Set(json, "NetworkStreamingEnabled", "1");
        Assert.NotNull(updated);
        Assert.Equal("1", RobloxLocalStorage.Get(updated, "NetworkStreamingEnabled"));

        var before = JsonDocument.Parse(json).RootElement;
        var after = JsonDocument.Parse(updated).RootElement;
        if (before.TryGetProperty("a", out var a))
            Assert.Equal(a.GetRawText(), after.GetProperty("a").GetRawText());
    }

    [Theory]
    [InlineData("")]
    [InlineData("[1]")]
    [InlineData("{\"a\":")]
    public void UnreadableFilesAreLeftAlone(string json)
    {
        Assert.Null(RobloxLocalStorage.Set(json, "x", "1"));
        Assert.Null(RobloxLocalStorage.Get(json, "x"));
    }

    [Fact]
    public void PaddedFilesKeepTheirSize()
    {
        string json = "{\"NetworkStreamingEnabled\":\"0\",\"n\":\"ü\"}" + new string('\0', 200);
        string updated = RobloxLocalStorage.Set(json, "Other", "1")!;
        Assert.Equal(System.Text.Encoding.UTF8.GetByteCount(json), System.Text.Encoding.UTF8.GetByteCount(updated));
        Assert.Equal("0", RobloxLocalStorage.Get(updated, "NetworkStreamingEnabled"));
        Assert.Equal("1", RobloxLocalStorage.Get(updated, "Other"));
    }

    [Fact]
    public async Task OldSessionIsForgottenEvenIfReadOnlyOrBrieflyLocked()
    {
        string file = Path.GetTempFileName();
        File.SetAttributes(file, FileAttributes.ReadOnly);
        Assert.True(RobloxSession.Forget(file, _ => { }));
        Assert.False(File.Exists(file));
        Assert.True(RobloxSession.Forget(file, _ => { }));

        var locked = new FileStream(file, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        var release = Task.Run(async () => { await Task.Delay(300); locked.Dispose(); });
        Assert.True(await Task.Run(() => RobloxSession.Forget(file, _ => { })));
        await release;
        Assert.False(File.Exists(file));
    }

    [Fact]
    public void PermanentlyLockedSessionIsReported()
    {
        string file = Path.GetTempFileName(), message = "";
        using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.False(RobloxSession.Forget(file, m => message = m));
        Assert.Contains("Could not remove", message);
        File.Delete(file);
    }

    private static Server S(string id, int playing, int ping) => new() { Id = id, Playing = playing, MaxPlayers = 10, Ping = ping };

    [Fact]
    public void ClosestServerSkipsFullOnesAndTheCurrentOne()
    {
        var servers = new[] { S("full", 10, 5), S("current", 3, 10), S("good", 3, 40), S("far", 3, 200), S("noping", 3, 0) };
        Assert.Equal("good", ServerPicker.Closest(servers, "current")!.Id);
        Assert.Equal("current", ServerPicker.Closest(servers)!.Id);
        Assert.Equal("noping", ServerPicker.Closest([S("full", 10, 5), S("noping", 3, 0)])!.Id);
        Assert.Null(ServerPicker.Closest([S("full", 10, 5)]));
        Assert.Null(ServerPicker.Closest(null));
    }

    [Fact]
    public void ReleasesBecomeNewsNewestFirst()
    {
        const string json = """
        [
          {"tag_name":"v1.0.0","name":null,"draft":false,"published_at":"2026-01-01T00:00:00Z","body":null,"html_url":"https://a"},
          {"tag_name":"v1.2.0","name":"Claudestrap 1.2.0","draft":false,"published_at":"2026-03-01T00:00:00Z","body":"1.2.0\r\n\r\n### Fixed\r\n- **Bold** and `code` [docs](https://x.y/z)","html_url":"https://b"},
          {"tag_name":"v1.3.0","name":"Draft","draft":true,"published_at":null,"body":"","html_url":"https://c"}
        ]
        """;
        var news = ReleaseNews.Parse(json);
        Assert.Equal(["Claudestrap 1.2.0", "v1.0.0"], news.Select(x => x.Title));
        Assert.Equal("Fixed\n- Bold and code docs", news[0].Content);
    }
}
