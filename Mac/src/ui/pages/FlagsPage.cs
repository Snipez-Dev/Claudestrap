using Avalonia.Controls;
using Claudestrap.Utility;

namespace Claudestrap.Ui.Pages;

public class FlagSet
{
    public Dictionary<string, JsonElement> All { get; set; } = new(App.Settings.Flags);

    public string? Get(string flag) => All.TryGetValue(flag, out var v) ? v.ToString() : null;

    public void Put(string flag, string? value)
    {
        if (value is null)
            All.Remove(flag);
        else
            All[flag] = JsonSerializer.SerializeToElement(value);
    }

    public bool On(string flag) => string.Equals(Get(flag), "true", StringComparison.OrdinalIgnoreCase);
}

public class FlagsPage(FlagSet flags) : Page
{
    private const string Lod = "DFIntCSGLevelOfDetailSwitchingDistance";
    private static readonly (string Name, string? Value)[] Textures = { ("Default", null), ("Lowest", "0"), ("Low", "1"), ("Medium", "2"), ("High", "3") };
    private static readonly (string Name, string? Value)[] Msaa = { ("Default", null), ("1x", "1"), ("2x", "2"), ("4x", "4") };

    public override void Shown()
    {
        Body.Children.Clear();
        GraphicsProfile? current = Enum.GetValues<GraphicsProfile>().Cast<GraphicsProfile?>().FirstOrDefault(p => GraphicsProfiles.Matches(p!.Value, flags.Get));
        Card("Graphics profile", GraphicsProfiles.Describe(current), Combo(Enum.GetNames<GraphicsProfile>(), current?.ToString() ?? "Custom", v =>
        {
            if (!Enum.TryParse<GraphicsProfile>(v, out var profile))
                return;
            foreach (var (flag, value) in GraphicsProfiles.GetOverrides(profile))
                flags.Put(flag, value);
            Shown();
        }));

        Card("Texture quality", "Overrides the texture quality of Roblox.", Pick(Textures, "DFIntTextureQualityOverride", v =>
        {
            flags.Put("DFFlagTextureQualityOverrideEnabled", v is null ? null : "True");
            flags.Put("DFIntTextureQualityOverride", v);
        }));
        Card("Anti-aliasing", "Smooths edges.", Pick(Msaa, "FIntDebugForceMSAASamples", v => flags.Put("FIntDebugForceMSAASamples", v)));
        Card("Remove grass", "Hides the grass on terrain.", Toggle(flags.Get("FIntFRMMaxGrassDistance") == "0", on =>
        {
            flags.Put("FIntFRMMinGrassDistance", on ? "0" : null);
            flags.Put("FIntFRMMaxGrassDistance", on ? "0" : null);
        }));
        Card("Low poly meshes", "Shows distant objects with less detail.", Toggle(flags.Get(Lod) == "0", on =>
        {
            foreach (string end in new[] { "", "L12", "L23", "L34" })
                flags.Put(Lod + end, on ? "0" : null);
        }));
        Card("Gray sky", "Shows a plain gray sky in every game.", Toggle(flags.On("FFlagDebugSkyGray"), on => flags.Put("FFlagDebugSkyGray", on ? "True" : null)));
        Card("Disable shadows", "Can improve the frame rate.", Toggle(flags.On("DFFlagDebugPauseVoxelizer"), on => flags.Put("DFFlagDebugPauseVoxelizer", on ? "True" : null)));
        Card("Reset", "Removes all FastFlags.", Btn("Reset", () =>
        {
            flags.All.Clear();
            Shown();
        }));
    }

    private ComboBox Pick((string Name, string? Value)[] options, string flag, Action<string?> changed) =>
        Combo(options.Select(o => o.Name), options.FirstOrDefault(o => o.Value == flags.Get(flag)).Name ?? "Custom", v => changed(options.FirstOrDefault(o => o.Name == v).Value));

    public override string? Save()
    {
        App.Settings.Flags = new(flags.All);
        return null;
    }
}
