using System.Globalization;
using System.Xml.Linq;
using Avalonia.Controls;

namespace Claudestrap.Ui.Pages;

public class GlobalPage : Page
{
    private readonly Dictionary<string, (string Type, string Value)> _changes = new();
    private XDocument? _doc;

    public GlobalPage() => Fill();

    private void Fill()
    {
        Body.Children.Clear();
        _changes.Clear();
        _doc = null;
        try
        {
            if (File.Exists(Paths.RobloxSettings))
                _doc = XDocument.Load(Paths.RobloxSettings);
        }
        catch (System.Xml.XmlException ex) { App.Logger.WriteException("GlobalPage", ex); }

        if (_doc is null)
        {
            Card("No Roblox settings found", "Start Roblox once and join a game, then come back.");
            return;
        }

        Head("Graphics");
        string cap = Get("FramerateCap", "-1");
        Card("Framerate cap", "Limits the maximum FPS.", Combo(new[] { "Default", "30", "60", "120", "144", "165", "240" }, cap == "-1" ? "Default" : cap, v => Put("int", "FramerateCap", v == "Default" ? "-1" : v)));
        string level = Get("SavedQualityLevel", "0");
        Card("Graphics quality", "Automatic or a fixed level from 1 to 10.", Combo(Enumerable.Range(1, 10).Select(i => i.ToString()).Prepend("Automatic"), level == "0" ? "Automatic" : level, v => Put("token", "SavedQualityLevel", v == "Automatic" ? "0" : v)));
        Bool("Fullscreen", "Start Roblox in fullscreen.", "Fullscreen", true);

        Head("Interface");
        Slide("UI transparency", "Background transparency of Roblox menus.", "PreferredTransparency", 0, 1, 1);
        string[] sizes = { "Default", "Large", "Larger", "Largest" };
        Card("Text size", "Size of the texts in Roblox.", Combo(sizes, sizes.ElementAtOrDefault(int.TryParse(Get("PreferredTextSize", "1"), out int n) ? n - 1 : 0) ?? sizes[0], v => Put("token", "PreferredTextSize", (Array.IndexOf(sizes, v) + 1).ToString())));
        Bool("Reduced motion", "Less animation in the interface.", "ReducedMotion", false);
        Bool("Chat", "Show the chat window.", "ChatVisible", true);
        Bool("Player names", "Show the names of other players.", "PlayerNamesEnabled", true);
        Bool("Badges", "Show badges you earn in a game.", "BadgeVisible", true);
        Bool("Chat translation", "Translate chat messages automatically.", "ChatTranslationEnabled", true);
        Bool("Performance stats", "Show ping, memory and FPS in the game.", "PerformanceStatsVisible", false);

        Head("Sound and input");
        Slide("Master volume", "Overall game volume.", "MasterVolume", 0, 1, 1);
        Slide("Voice chat volume", "Volume of other players in voice chat.", "PartyVoiceVolume", 0, 1, 1);
        Slide("Mouse sensitivity", "Camera speed with the mouse.", "MouseSensitivity", 0.1, 4, 1);
        Slide("Gamepad sensitivity", "Camera speed with a controller.", "GamepadCameraSensitivity", 0.1, 4, 1);
        Bool("Invert camera", "Reverse the camera up and down.", "CameraYInverted", false);
    }

    private string Get(string name, string fallback) => RobloxSettingsXml.Find(_doc!, name)?.Value ?? fallback;

    private void Put(string type, string name, string value) => _changes[name] = (type, value);

    private void Bool(string title, string info, string name, bool fallback) =>
        Card(title, info, Toggle(Get(name, fallback ? "true" : "false") == "true", on => Put("bool", name, on ? "true" : "false")));

    private void Slide(string title, string info, string name, double min, double max, double fallback)
    {
        if (!double.TryParse(Get(name, ""), NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
            v = fallback;
        Card(title, info, Range(min, max, .05, Math.Clamp(v, min, max), x => x.ToString("0.00", CultureInfo.InvariantCulture), x => Put("float", name, x.ToString("0.##", CultureInfo.InvariantCulture))));
    }

    public override string? Save()
    {
        if (_changes.Count == 0)
            return null;
        if (Roblox.Players().Count > 0)
            return "Quit Roblox first, otherwise it overwrites the settings on the Global page.";

        var doc = XDocument.Load(Paths.RobloxSettings);
        Write(doc, _changes);
        File.Copy(Paths.RobloxSettings, Path.Combine(Paths.Base, "roblox-settings-backup.xml"), true);
        doc.Save(Paths.RobloxSettings);
        _changes.Clear();
        return null;
    }

    public static void Write(XDocument doc, Dictionary<string, (string Type, string Value)> changes)
    {
        foreach (var (name, c) in changes)
            RobloxSettingsXml.Set(doc, c.Type, name, c.Value);
    }
}
