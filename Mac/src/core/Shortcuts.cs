namespace Claudestrap.Core;

public class SavedGame
{
    public long PlaceId { get; set; }
    public string Name { get; set; } = "";
    public string Icon { get; set; } = "";
}

public static class Shortcuts
{
    public static async Task<SavedGame> Find(long place)
    {
        long universe = await Api.Universe(place) ?? throw new RobloxException("Roblox does not know this game.");
        var game = await Api.Game(universe) ?? throw new RobloxException("Roblox does not know this game.");
        return new SavedGame { PlaceId = place, Name = game.Name, Icon = game.Icon };
    }

    public static string FileName(string game)
    {
        string name = new string(game.Where(c => c is not ('/' or ':') && !char.IsControl(c)).ToArray()).Trim().TrimStart('.');
        if (name.Length > 60)
            name = name[..(char.IsHighSurrogate(name[59]) ? 59 : 60)].Trim();
        return name.Length > 0 ? name : "Roblox game";
    }

    public static async Task<string> Create(SavedGame game, string folder)
    {
        string app = Path.Combine(folder, FileName(game.Name) + ".app");
        if (Directory.Exists(app))
            throw new RobloxException($"\"{Path.GetFileName(app)}\" already exists on the desktop.");

        string contents = Path.Combine(app, "Contents"), run = Path.Combine(contents, "MacOS", "run");
        Directory.CreateDirectory(Path.GetDirectoryName(run)!);
        Directory.CreateDirectory(Path.Combine(contents, "Resources"));
        File.WriteAllText(run, $"#!/bin/sh\nexec /usr/bin/open \"claudestrap://play/{game.PlaceId}\"\n");
        File.SetUnixFileMode(run, (UnixFileMode)0b111_101_101);
        File.WriteAllText(Path.Combine(contents, "Info.plist"), $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <plist version="1.0"><dict>
            <key>CFBundleIdentifier</key><string>io.github.snipez-dev.claudestrap.game{game.PlaceId}</string>
            <key>CFBundleExecutable</key><string>run</string>
            <key>CFBundleIconFile</key><string>icon</string>
            <key>CFBundlePackageType</key><string>APPL</string>
            <key>LSUIElement</key><true/>
            </dict></plist>
            """);
        await Icon(game, Path.Combine(contents, "Resources", "icon.icns"));
        return app;
    }

    private static async Task Icon(SavedGame game, string icns)
    {
        string png = icns + ".png";
        try
        {
            File.WriteAllBytes(png, await Api.Http.GetByteArrayAsync(game.Icon));
            await Shell.Run("/usr/bin/sips", "-z", "512", "512", "-s", "format", "icns", png, "--out", icns);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or UriFormatException) { App.Logger.WriteLine("Shortcuts::Icon", ex.Message); }
        finally { File.Delete(png); }
    }
}
