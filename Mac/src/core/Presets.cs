using Avalonia.Platform;

namespace Claudestrap.Core;

public static class Presets
{
    public const string Font = "content/fonts/CustomFont.ttf", DeathSound = "content/sounds/ouch.ogg", Emoji = "content/fonts/TwemojiMozilla.ttf", AvatarEditor = "ExtraContent/places/Mobile.rbxl";
    private const string CursorDir = "content/textures/Cursors/KeyboardMouse/";
    private const string EmojiUrl = "https://github.com/selvoxel/rbxcustom-fontemojis/releases/download/my-phone-is-78-percent/";

    public static readonly (string Name, string? Folder)[] Cursors =
    {
        ("Default", null), ("Dot", "DotCursor"), ("White dot", "WhiteDotCursor"), ("Very small white dot", "VerySmallWhiteDot"), ("Stoofs", "StoofsCursor"),
        ("Clean", "CleanCursor"), ("FPS", "FPSCursor"), ("From 2006", "From2006"), ("From 2013", "From2013")
    };

    public static readonly (string Name, string? File)[] Emojis =
    {
        ("Default", null), ("Catmoji", "Catmoji.ttf"), ("Windows 11", "Win1122H2SegoeUIEmoji.ttf"), ("Windows 10", "Win10April2018SegoeUIEmoji.ttf"), ("Windows 8", "Win8.1SegoeUIEmoji.ttf")
    };

    private static readonly Dictionary<string, string> EmojiHashes = new()
    {
        ["Catmoji.ttf"] = "98138f398a8cde897074dd2b8d53eca0", ["Win1122H2SegoeUIEmoji.ttf"] = "d50758427673578ddf6c9edcdbf367f5",
        ["Win10April2018SegoeUIEmoji.ttf"] = "d8a7eecbebf9dfdf622db8ccda63aff5", ["Win8.1SegoeUIEmoji.ttf"] = "2b01c6caabbe95afc92aa63b9bf100f3"
    };

    private static readonly Dictionary<string, string> OldSounds = new()
    {
        ["action_footsteps_plastic.mp3"] = "OldWalk.mp3", ["action_jump.mp3"] = "OldJump.mp3", ["action_get_up.mp3"] = "OldGetUp.mp3",
        ["action_falling.mp3"] = "Empty.mp3", ["action_jump_land.mp3"] = "Empty.mp3", ["action_swim.mp3"] = "Empty.mp3", ["impact_water.mp3"] = "Empty.mp3"
    };

    private static string Mod(string rel) => Path.Combine(Paths.Mods, rel);

    private static byte[] Asset(string name)
    {
        using var src = AssetLoader.Open(new Uri("avares://Claudestrap/mods/" + name));
        using var mem = new MemoryStream();
        src.CopyTo(mem);
        return mem.ToArray();
    }

    private static bool Same(string rel, string asset) => File.Exists(Mod(rel)) && File.ReadAllBytes(Mod(rel)).AsSpan().SequenceEqual(Asset(asset));

    private static void Write(string rel, byte[] data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Mod(rel))!);
        File.WriteAllBytes(Mod(rel), data);
    }

    public static bool Has(string rel) => File.Exists(Mod(rel));

    public static void Remove(string rel)
    {
        if (Has(rel))
            File.Delete(Mod(rel));
    }

    public static string Cursor()
    {
        if (!Has(CursorDir + "ArrowCursor.png"))
            return "Default";
        return Cursors.FirstOrDefault(c => c.Folder is not null && Same(CursorDir + "ArrowCursor.png", $"Cursor/{c.Folder}/ArrowCursor.png")).Name ?? "Custom";
    }

    public static void SetCursor(string name)
    {
        string? folder = Cursors.FirstOrDefault(c => c.Name == name).Folder;
        foreach (string f in new[] { "ArrowCursor.png", "ArrowFarCursor.png" })
        {
            if (folder is null)
                Remove(CursorDir + f);
            else
                Write(CursorDir + f, Asset($"Cursor/{folder}/{f}"));
        }
    }

    public static bool OldCharacterSounds() => Same("content/sounds/action_jump.mp3", "Sounds/OldJump.mp3");

    public static void SetOldCharacterSounds(bool on)
    {
        foreach (var (file, asset) in OldSounds)
        {
            if (on)
                Write("content/sounds/" + file, Asset("Sounds/" + asset));
            else if (Same("content/sounds/" + file, "Sounds/" + asset))
                Remove("content/sounds/" + file);
        }
    }

    public static void SetOldDeathSound() => Write(DeathSound, Asset("Sounds/OldDeath.ogg"));

    public static bool OldAvatarEditor() => Same(AvatarEditor, "OldAvatarBackground.rbxl");

    public static void SetOldAvatarEditor(bool on)
    {
        if (on)
            Write(AvatarEditor, Asset("OldAvatarBackground.rbxl"));
        else if (OldAvatarEditor())
            Remove(AvatarEditor);
    }

    public static void Import(string file, string rel) => Write(rel, File.ReadAllBytes(file));

    public static async Task SetEmoji(string name)
    {
        string? file = Emojis.FirstOrDefault(e => e.Name == name).File;
        if (file is null)
            Remove(Emoji);
        else
        {
            byte[] font = await Api.Http.GetByteArrayAsync(EmojiUrl + file);
            if (Convert.ToHexStringLower(System.Security.Cryptography.MD5.HashData(font)) != EmojiHashes[file])
                throw new IOException("The emoji font is damaged.");
            Write(Emoji, font);
        }
    }
}
