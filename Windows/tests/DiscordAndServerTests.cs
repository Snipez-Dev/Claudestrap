using System.Text;
using Claudestrap.Utility;

public class DiscordAndServerTests
{
    [Theory]
    [InlineData("Brookhaven", 128)]
    [InlineData("🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄🎄", 128)]
    [InlineData("Dem Server von Snypez beitreten", 32)]
    [InlineData("👨‍👩‍👧‍👦👨‍👩‍👧‍👦👨‍👩‍👧‍👦", 32)]
    [InlineData(null, 128)]
    public void FitsDiscordLimit(string? text, int max)
    {
        string fit = DiscordText.Fit(text, max);
        Assert.True(Encoding.UTF8.GetByteCount(fit) <= max);
        Assert.DoesNotContain('\uFFFD', Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(fit)));
    }

    [Fact]
    public void KeepsShortText() => Assert.Equal("Brookhaven 🏡RP", DiscordText.Fit("Brookhaven 🏡RP"));

    [Theory]
    [InlineData("4924922222", 4924922222L)]
    [InlineData(" https://www.roblox.com/games/4924922222/Brookhaven-RP ", 4924922222L)]
    [InlineData("https://www.roblox.com/games/start?placeId=920587237&gameInstanceId=x", 920587237L)]
    [InlineData("roblox://experiences/start?placeId=920587237", 920587237L)]
    [InlineData("hallo", null)]
    [InlineData("", null)]
    [InlineData("-5", null)]
    public void ReadsGame(string text, long? place) => Assert.Equal(place, GameLink.PlaceId(text));

    [Fact]
    public void ReadsServerDetails()
    {
        var all = ServerDetails.Parse("""{"servers":[{"server_id":"a","city":"London","country":"United Kingdom","first_seen":"2026-12-28T10:32:16.635000Z"},{"server_id":"b","city":null,"country":null,"first_seen":null},{"city":"x"}],"status":"success"}""");
        Assert.Equal(2, all.Count);
        Assert.Equal("London, United Kingdom", all["a"].Region);
        Assert.Equal("1 d 2 h", all["a"].Age(new DateTime(2026, 12, 29, 12, 40, 0, DateTimeKind.Utc)));
        Assert.Equal("5 min", all["a"].Age(new DateTime(2026, 12, 28, 10, 37, 20, DateTimeKind.Utc)));
        Assert.Equal("", all["b"].Region);
        Assert.Equal("", all["b"].Age(DateTime.UtcNow));
        Assert.Empty(ServerDetails.Parse("""{"status":"error"}"""));
    }
}
