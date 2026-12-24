using Avalonia.Controls;

namespace Claudestrap.Ui.Pages;

public class ModsPage : Page
{
    public override void Shown()
    {
        Body.Children.Clear();
        int n = Directory.EnumerateFiles(Paths.Mods, "*", SearchOption.AllDirectories).Count(f => !Path.GetFileName(f).StartsWith('.'));
        Card("Mods folder", (n switch { 0 => "No mods yet.", 1 => "1 file.", _ => $"{n} files." }) + " Uses the same folders as on Windows, for example content/sounds/ouch.ogg.", Btn("Open", () => Open(Paths.Mods)));

        Head("Presets");
        Card("Mouse cursor", "Replaces the cursor in games.", Combo(Presets.Cursors.Select(c => c.Name), Presets.Cursor(), v => Do(() => Presets.SetCursor(v))));
        Card("Old character sounds", "Walking, jumping and getting up sound like they used to.", Toggle(Presets.OldCharacterSounds(), on => Do(() => Presets.SetOldCharacterSounds(on))));
        Card("Old avatar editor background", "Brings back the old background of the avatar editor.", Toggle(Presets.OldAvatarEditor(), on => Do(() => Presets.SetOldAvatarEditor(on))));

        Head("Your own files");
        var sound = Row(Btn("Old sound", () => Do(Presets.SetOldDeathSound)), Btn("Choose", () => Import("Pick a sound", "Sounds", Presets.DeathSound, "*.ogg")));
        Card("Death sound", Presets.Has(Presets.DeathSound) ? "Replaced." : "Plays when your character dies. Has to be an .ogg file.", WithRemove(sound, Presets.DeathSound));
        Card("Font", Presets.Has(Presets.Font) ? "Replaced." : "Replaces every font in Roblox. Has to be a .ttf or .otf file.", WithRemove(Row(Btn("Choose", () => Import("Pick a font", "Fonts", Presets.Font, "*.ttf", "*.otf"))), Presets.Font));
        Card("Emoji", Presets.Has(Presets.Emoji) ? "Replaced." : "Other emoji in chat. They are downloaded from GitHub.", WithRemove(Combo(Presets.Emojis.Skip(1).Select(e => e.Name), null, Emoji), Presets.Emoji));
        Card("When do mods apply?", "On the next launch through Claudestrap. If you remove a mod, Roblox gets its original file back.");
    }

    private StackPanel WithRemove(Control c, string rel) => Presets.Has(rel) ? Row(c, Btn("Remove", () => Do(() => Presets.Remove(rel)))) : Row(c);

    private void Do(Action change)
    {
        try { change(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            App.Logger.WriteException("ModsPage", ex);
            Host?.Say("The mod could not be changed: " + ex.Message, true);
        }
        Shown();
    }

    private async void Import(string title, string kind, string target, params string[] patterns)
    {
        if (await Pick(title, kind, patterns) is { } file)
            Do(() => Presets.Import(file, target));
    }

    private async void Emoji(string name)
    {
        Host?.Say("Downloading emoji...");
        try
        {
            await Presets.SetEmoji(name);
            Host?.Say("Emoji installed");
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException)
        {
            App.Logger.WriteException("ModsPage::Emoji", ex);
            Host?.Say("The emoji could not be downloaded.", true);
        }
        Shown();
    }
}
