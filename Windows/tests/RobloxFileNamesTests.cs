using Claudestrap.Utility;

namespace Claudestrap.Tests;

public class RobloxFileNamesTests
{
    [Theory]
    [InlineData("0.701.0.7010801_20251222T101500Z_Player_4F1A2_last.log", true, false)]
    [InlineData("0.701.0.7010801_20251222T101500Z_Studio_4F1A2_last.log", false, true)]
    [InlineData("something-else.log", true, true)]
    public void LogBelongsToTheRightClient(string name, bool player, bool studio)
    {
        string path = Path.Combine("logs_Studio_", name);
        Assert.Equal(player, RobloxFileNames.IsLogFor(path, studio: false));
        Assert.Equal(studio, RobloxFileNames.IsLogFor(path, studio: true));
    }

    [Theory]
    [InlineData("RobloxPlayerBeta", null, true)]
    [InlineData("eurotrucks2", @"C:\Users\x\AppData\Local\Claudestrap\RblxVersions\version-ab12\eurotrucks2.exe", true)]
    [InlineData("eurotrucks2", @"D:\Steam\steamapps\common\Euro Truck Simulator 2\bin\win_x64\eurotrucks2.exe", false)]
    [InlineData("eurotrucks2", null, false)]
    public void RealEuroTruckSimulatorIsNotRoblox(string name, string? path, bool expected)
        => Assert.Equal(expected, RobloxFileNames.IsRobloxProcess(name, path));

    [Theory]
    [InlineData("roblox-player:1+launchmode:play+gameinfo:abc", "roblox-player:1+launchmode:play+gameinfo:abc")]
    [InlineData("roblox://experiences/start?placeId=1\" --evil x", "roblox://experiences/start?placeId=1%22%20--evil%20x")]
    [InlineData("-task EditFile -localPlaceFile \"C:\\a b.rbxl\"", "-task EditFile -localPlaceFile \"C:\\a b.rbxl\"")]
    [InlineData("", "")]
    public void LinksCannotAddArguments(string args, string clean) => Assert.Equal(clean, RobloxFileNames.CleanUri(args));
}
